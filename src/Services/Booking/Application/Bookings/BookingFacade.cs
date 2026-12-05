using EventBooking.BuildingBlocks.Contracts;
using EventBooking.Booking.Application.Abstractions;
using EventBooking.Booking.Application.Bookings.Saga;
using EventBooking.Booking.Application.Common;
using EventBooking.Booking.Domain.Bookings;
using EventBooking.Booking.Domain.Bookings.Validation;
using EventBooking.Booking.Domain.Common;
using EventBooking.Booking.Domain.Inventory;

namespace EventBooking.Booking.Application.Bookings;

/// <summary>
/// Facade (17-design-patterns.md #11): the single entry point the Api controllers call. Hides the
/// Chain of Responsibility validation, the Payment quote port, inventory locking, the booking State
/// machine, the saga Command invoker, and the notification outbox — callers only see
/// Reserve/ConfirmPayment/Cancel/Scan.
/// </summary>
public sealed class BookingFacade(
    IBookingRepository bookingRepository,
    IInventoryRepository inventoryRepository,
    ICatalogEventClient catalogEventClient,
    ICatalogUserClient catalogUserClient,
    IPaymentClient paymentClient,
    INotificationOutboxWriter outboxWriter,
    IQrCodeGenerator qrCodeGenerator,
    IUnitOfWork unitOfWork,
    IClock clock,
    IReservationConfiguration reservationConfig)
{
    // 3 attempts with no backoff was measured (H6, 2026-12-03) to let most of a 200-way concurrent burst
    // against one InventoryBucket row exhaust its retries and surface as a false 409, even with capacity
    // still available (zero oversell held, but far short of "200 parallel requests -> exactly 50
    // successes"). Raised to 20 attempts with jittered backoff so a retry is unlikely to re-collide with
    // the same wave of writers that caused the previous attempt's conflict.
    private const int MaxConcurrencyRetries = 20;

    public async Task<ReserveResult> ReserveAsync(ReserveCommand command, CancellationToken cancellationToken)
    {
        if (command.Items.Count == 0)
        {
            throw new ValidationFailedException("A reservation requires at least one item.");
        }

        for (var attempt = 1; attempt <= MaxConcurrencyRetries; attempt++)
        {
            try
            {
                return await TryReserveAsync(command, cancellationToken);
            }
            catch (ConcurrencyConflictException) when (attempt < MaxConcurrencyRetries)
            {
                // Bounded retry on optimistic-concurrency loss (CLAUDE.md "Booking saga rules": bounded retries, never a distributed lock).
                // Without this, EF's identity resolution would hand the next attempt the same now-stale
                // tracked entities instead of a fresh read of the current row/version.
                unitOfWork.ClearTracking();
                await Task.Delay(Random.Shared.Next(5, 30), cancellationToken);
            }
        }

        throw new ConflictException("Reservation could not be completed due to concurrent demand; please retry.");
    }

    private async Task<ReserveResult> TryReserveAsync(ReserveCommand command, CancellationToken cancellationToken)
    {
        var @event = await catalogEventClient.GetEventAsync(command.EventId, cancellationToken)
            ?? throw new ResourceNotFoundException("Event not found.");

        var user = await catalogUserClient.GetUserAsync(command.UserId, cancellationToken)
            ?? throw new ResourceNotFoundException("User not found.");

        var catalogTicketTypes = @event.TicketTypes.ToDictionary(t => t.TicketTypeId);
        foreach (var item in command.Items)
        {
            if (!catalogTicketTypes.ContainsKey(item.TicketTypeId))
            {
                throw new ValidationFailedException($"Ticket type '{item.TicketTypeId}' does not belong to this event.");
            }
        }

        var buckets = await GetOrSeedBucketsAsync(command.EventId, command.Items, catalogTicketTypes, cancellationToken);
        var existingCount = await bookingRepository.CountActiveTicketsForUserAsync(command.UserId, command.EventId, cancellationToken);

        // Defect fix (docs/full-functional-test.md #3): confirm a supplied promo code with Payment up
        // front, so a nonexistent or exhausted code is rejected here instead of producing a Reserved
        // booking that can never be paid.
        var promoCodeIsValid = string.IsNullOrEmpty(command.PromoCode)
            || await paymentClient.ValidatePromoCodeAsync(command.PromoCode, command.EventId, cancellationToken);

        var context = new ReservationContext(
            EventIsPublished: @event.IsPublished,
            UserIsActive: user.Status == "Active",
            ExistingUserTicketCountForEvent: existingCount,
            RequestedQuantityTotal: command.Items.Sum(i => i.Quantity),
            MaxTicketsPerUser: reservationConfig.MaxTicketsPerUserPerEvent,
            AvailableQuantityByTicketType: buckets.ToDictionary(b => b.Key, b => b.Value.AvailableQuantity),
            RequestedQuantityByTicketType: command.Items.ToDictionary(i => i.TicketTypeId, i => i.Quantity),
            PromoCode: command.PromoCode,
            PromoCodeIsValid: promoCodeIsValid,
            TicketTypeNamesById: catalogTicketTypes.ToDictionary(t => t.Key, t => t.Value.Name));

        var chain = BuildReservationChain();
        var failure = chain.Handle(context);
        if (failure is not null)
        {
            throw failure.Code switch
            {
                "insufficient_availability" or "per_user_limit_exceeded" => new ConflictException(failure.Message),
                _ => new ValidationFailedException(failure.Message),
            };
        }

        foreach (var item in command.Items)
        {
            buckets[item.TicketTypeId].Hold(item.Quantity);
        }

        var now = clock.UtcNow;
        var items = command.Items
            .Select(i => BookingItem.Create(Guid.Empty, i.TicketTypeId, i.Quantity, new Money(catalogTicketTypes[i.TicketTypeId].Price, catalogTicketTypes[i.TicketTypeId].Currency)))
            .ToList();

        var booking = BookingOrder.CreateReserved(command.UserId, command.EventId, items, now, reservationConfig.HoldDuration, command.PromoCode);
        await bookingRepository.AddAsync(booking, cancellationToken);

        await SaveChangesTranslatingConcurrencyAsync(cancellationToken);

        return new ReserveResult(booking.Id, booking.Status.ToString(), booking.ExpiresAt);
    }

    public async Task<ConfirmPaymentResult> ConfirmPaymentAsync(ConfirmPaymentCommand command, CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= MaxConcurrencyRetries; attempt++)
        {
            try
            {
                return await TryConfirmPaymentAsync(command, cancellationToken);
            }
            catch (ConcurrencyConflictException) when (attempt < MaxConcurrencyRetries)
            {
                // Bounded retry on optimistic-concurrency loss against the shared inventory bucket
                // (CLAUDE.md "Booking saga rules"). Safe to re-run: the Payment-side charge is keyed by
                // command.IdempotencyKey, so a retried quote+charge never double-charges.
                unitOfWork.ClearTracking();
                await Task.Delay(Random.Shared.Next(5, 30), cancellationToken);
            }
        }

        throw new ConflictException("Payment could not be completed due to concurrent demand; please retry.");
    }

    private async Task<ConfirmPaymentResult> TryConfirmPaymentAsync(ConfirmPaymentCommand command, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetByIdAsync(command.BookingId, cancellationToken)
            ?? throw new ResourceNotFoundException("Booking not found.");

        if (booking.UserId != command.CallerUserId)
        {
            throw new ForbiddenException("This booking does not belong to the caller.");
        }

        if (booking.Status == BookingStatus.Issued)
        {
            return new ConfirmPaymentResult(booking.Id, booking.Status.ToString(), null);
        }

        if (booking.Status == BookingStatus.Cancelled && booking.PaymentStatus == BookingPaymentStatus.Failed)
        {
            return new ConfirmPaymentResult(booking.Id, booking.Status.ToString(), "payment_previously_failed");
        }

        if (booking.Status != BookingStatus.Reserved)
        {
            throw new ConflictException($"Booking is '{booking.Status}' and cannot be paid.");
        }

        var now = clock.UtcNow;
        if (booking.IsExpired(now))
        {
            await ExpireAsync(booking, cancellationToken);
            throw new ConflictException("The reservation has expired.");
        }

        // Defect fix (docs/full-functional-test.md #1): the event may have been cancelled by its
        // organizer after this booking was reserved. Re-check with Catalog before ever calling Payment,
        // rather than trusting the booking's own stored state - it has no way to know the event changed.
        var @event = await catalogEventClient.GetEventAsync(booking.EventId, cancellationToken);
        if (@event is null || !@event.IsPublished)
        {
            var cancelledBuckets = await GetBucketsForBookingAsync(booking, cancellationToken);
            var releaseInvoker = new BookingCommandInvoker();
            var releaseCommand = new ReleaseInventoryCommand(booking, null, "event_cancelled", cancelledBuckets, outboxWriter, clock, command.CorrelationId);
            await releaseInvoker.RunAsync(releaseCommand, cancellationToken);
            await SaveChangesTranslatingConcurrencyAsync(cancellationToken);
            throw new ConflictException("This event has been cancelled; payment cannot proceed.");
        }

        var invoker = new BookingCommandInvoker();
        var quoteCommand = new QuoteCommand(booking, paymentClient, isEarlyBird: false, promoCode: booking.PromoCode);
        await invoker.RunAsync(quoteCommand, cancellationToken);
        var quote = quoteCommand.Result!;
        booking.AttachQuote(quote.QuoteId, new Money(quote.Total, quote.Currency));

        var chargeCommand = new ChargeCommand(booking, paymentClient, quote.QuoteId, command.ProviderFamily, command.ProviderToken, command.IdempotencyKey);
        await invoker.RunAsync(chargeCommand, cancellationToken);
        var charge = chargeCommand.Result!;

        var buckets = await GetBucketsForBookingAsync(booking, cancellationToken);

        if (charge.Success)
        {
            var issueCommand = new IssueTicketsCommand(booking, charge.PaymentId, buckets, qrCodeGenerator, outboxWriter, clock, command.CorrelationId);
            await invoker.RunAsync(issueCommand, cancellationToken);
        }
        else
        {
            var releaseCommand = new ReleaseInventoryCommand(booking, charge.PaymentId, charge.FailureReasonCode ?? "payment_declined", buckets, outboxWriter, clock, command.CorrelationId);
            await invoker.RunAsync(releaseCommand, cancellationToken);
        }

        await SaveChangesTranslatingConcurrencyAsync(cancellationToken);

        return new ConfirmPaymentResult(booking.Id, booking.Status.ToString(), charge.Success ? null : charge.FailureReasonCode);
    }

    public async Task<CancelBookingResult> CancelAsync(CancelBookingCommand command, bool callerIsAdmin, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetByIdAsync(command.BookingId, cancellationToken)
            ?? throw new ResourceNotFoundException("Booking not found.");

        if (booking.UserId != command.CallerUserId && !callerIsAdmin)
        {
            throw new ForbiddenException("This booking does not belong to the caller.");
        }

        if (booking.Status is not (BookingStatus.Reserved or BookingStatus.Issued))
        {
            throw new ConflictException($"Booking is '{booking.Status}' and cannot be cancelled.");
        }

        await CancelAndRefundAsync(booking, command.Reason, policyOverride: null, command.CorrelationId, cancellationToken);
        await SaveChangesTranslatingConcurrencyAsync(cancellationToken);

        return new CancelBookingResult(booking.Id, booking.Status.ToString());
    }

    /// <summary>
    /// Defect fix (docs/full-functional-test.md #2): cascades an organizer's event cancellation into
    /// every still-active booking for that event - releasing/refunding inventory and voiding tickets
    /// the same way a self-service cancellation already does (<see cref="BookingOrder.Cancel"/> already
    /// cascades to <see cref="Ticket.Cancel"/>, which is what makes a separate scan-time check
    /// unnecessary: <see cref="Ticket.Scan"/> already rejects anything that isn't Issued). Called by
    /// Notification &amp; Reporting's internal REST call on the Catalog-originated EventCancelled message
    /// - Catalog itself never calls Booking directly.
    /// </summary>
    public async Task CancelAllForEventAsync(Guid eventId, string reason, Guid correlationId, CancellationToken cancellationToken)
    {
        var bookings = await bookingRepository.GetActiveByEventIdAsync(eventId, cancellationToken);
        foreach (var booking in bookings)
        {
            // Organizer-cancelled, not the customer's choice - always a full refund, unlike the
            // time-based policy ResolveRefundPolicyAsync applies to a self-service cancellation.
            await CancelAndRefundAsync(booking, reason, policyOverride: "Full", correlationId, cancellationToken);
        }

        await SaveChangesTranslatingConcurrencyAsync(cancellationToken);
    }

    private async Task CancelAndRefundAsync(BookingOrder booking, string reason, string? policyOverride, Guid correlationId, CancellationToken cancellationToken)
    {
        var buckets = await GetBucketsForBookingAsync(booking, cancellationToken);
        var wasIssued = booking.Status == BookingStatus.Issued;
        var paymentId = booking.PaymentId;

        if (wasIssued)
        {
            foreach (var item in booking.Items)
            {
                buckets[item.TicketTypeId].ReleaseSold(item.Quantity);
            }
        }
        else
        {
            foreach (var item in booking.Items)
            {
                buckets[item.TicketTypeId].ReleaseHeld(item.Quantity);
            }
        }

        booking.Cancel();

        var lineItems = booking.Items.Select(i => new TicketLineItem(i.TicketTypeId, i.Quantity)).ToList();

        outboxWriter.Enqueue(
            NotificationMessageTypes.BookingCancelled,
            1,
            new BookingCancelledPayload(booking.Id, booking.EventId, reason, RefundRequired: wasIssued, lineItems),
            correlationId,
            idempotencyKey: $"booking-cancelled:{booking.Id}");

        if (wasIssued && paymentId is not null)
        {
            var policy = policyOverride ?? await ResolveRefundPolicyAsync(booking.EventId, cancellationToken);
            var refund = await paymentClient.RefundAsync(paymentId.Value, policy, $"refund:{booking.Id}", cancellationToken);

            outboxWriter.Enqueue(
                NotificationMessageTypes.RefundCompleted,
                1,
                new RefundCompletedPayload(booking.Id, paymentId.Value, refund.Amount, refund.Currency, clock.UtcNow),
                correlationId,
                idempotencyKey: $"refund-completed:{refund.RefundId}");

            if (refund.Success)
            {
                booking.MarkRefunded();
            }
        }
    }

    public async Task<ScanTicketResult> ScanTicketAsync(ScanTicketCommand command, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetByTicketQrCodeAsync(command.QrCode, cancellationToken)
            ?? throw new ResourceNotFoundException("Ticket not found.");

        var ticket = booking.ScanTicket(command.QrCode, clock.UtcNow);

        outboxWriter.Enqueue(
            NotificationMessageTypes.TicketScanned,
            1,
            new TicketScannedPayload(booking.Id, booking.EventId, ticket.Id, ticket.TicketTypeId, clock.UtcNow),
            command.CorrelationId,
            idempotencyKey: $"ticket-scanned:{ticket.Id}");

        await SaveChangesTranslatingConcurrencyAsync(cancellationToken);

        return new ScanTicketResult(ticket.Id, booking.Id, ticket.Status.ToString());
    }

    /// <summary>Read-only; not part of the saga, so not listed alongside Reserve/Cancel/Scan/ConfirmPayment in the spec, but kept here to avoid a second entry point for the same aggregate.</summary>
    public async Task<BookingDetailDto> GetDetailAsync(Guid bookingId, Guid callerUserId, bool callerIsAdmin, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetByIdAsync(bookingId, cancellationToken)
            ?? throw new ResourceNotFoundException("Booking not found.");

        if (booking.UserId != callerUserId && !callerIsAdmin)
        {
            throw new ForbiddenException("This booking does not belong to the caller.");
        }

        return ToDetailDto(booking);
    }

    public async Task<IReadOnlyList<BookingSummaryDto>> GetMineAsync(Guid callerUserId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var bookings = await bookingRepository.GetByUserIdAsync(callerUserId, page, pageSize, cancellationToken);

        // Defect fix (docs/full-functional-test.md minor issue #4): resolve each distinct event's title
        // once per page, not once per booking, to avoid an N+1 burst of internal REST calls.
        var titlesByEventId = new Dictionary<Guid, string?>();
        foreach (var eventId in bookings.Select(b => b.EventId).Distinct())
        {
            var @event = await catalogEventClient.GetEventAsync(eventId, cancellationToken);
            titlesByEventId[eventId] = @event?.Title;
        }

        return bookings
            .Select(b => new BookingSummaryDto(b.Id, b.EventId, titlesByEventId.GetValueOrDefault(b.EventId), b.Status.ToString(), b.Total?.Amount, b.Total?.Currency, b.ExpiresAt))
            .ToList();
    }

    private static BookingDetailDto ToDetailDto(BookingOrder booking) => new(
        booking.Id, booking.UserId, booking.EventId, booking.Status.ToString(), booking.PaymentStatus.ToString(),
        booking.Total?.Amount, booking.Total?.Currency, booking.ExpiresAt,
        booking.Tickets.Select(t => new TicketDto(t.Id, t.TicketTypeId, t.QrCode, t.Status.ToString())).ToList());

    private async Task ExpireAsync(BookingOrder booking, CancellationToken cancellationToken)
    {
        var buckets = await GetBucketsForBookingAsync(booking, cancellationToken);
        foreach (var item in booking.Items)
        {
            buckets[item.TicketTypeId].ReleaseHeld(item.Quantity);
        }

        booking.MarkExpired();
        await SaveChangesTranslatingConcurrencyAsync(cancellationToken);
    }

    private async Task<Dictionary<Guid, InventoryBucket>> GetBucketsForBookingAsync(BookingOrder booking, CancellationToken cancellationToken)
    {
        var ticketTypeIds = booking.Items.Select(i => i.TicketTypeId).Distinct().ToList();
        var buckets = await inventoryRepository.GetByTicketTypesAsync(booking.EventId, ticketTypeIds, cancellationToken);
        return buckets.ToDictionary(b => b.TicketTypeId);
    }

    private async Task<Dictionary<Guid, InventoryBucket>> GetOrSeedBucketsAsync(
        Guid eventId, IReadOnlyList<ReserveItemInput> items, Dictionary<Guid, CatalogTicketTypeDto> catalogTicketTypes, CancellationToken cancellationToken)
    {
        var result = new Dictionary<Guid, InventoryBucket>();
        foreach (var item in items)
        {
            var bucket = await inventoryRepository.GetByTicketTypeAsync(eventId, item.TicketTypeId, cancellationToken);
            if (bucket is null)
            {
                // Lazily seeded from Catalog's TicketType.Quantity: there is no event-driven channel for
                // ticket-type creation (RabbitMQ is notification-only), so the first reservation attempt
                // for a ticket type creates its authoritative inventory row. Documented in
                // docs/components/booking-service.md as a derived decision, not a source requirement.
                bucket = InventoryBucket.Create(eventId, item.TicketTypeId, catalogTicketTypes[item.TicketTypeId].Quantity);
                await inventoryRepository.AddAsync(bucket, cancellationToken);
            }

            result[item.TicketTypeId] = bucket;
        }

        return result;
    }

    private async Task<string> ResolveRefundPolicyAsync(Guid eventId, CancellationToken cancellationToken)
    {
        var @event = await catalogEventClient.GetEventAsync(eventId, cancellationToken);
        if (@event is null)
        {
            return "None";
        }

        var timeUntilEvent = @event.StartsAt - clock.UtcNow;
        return timeUntilEvent switch
        {
            var t when t >= TimeSpan.FromDays(7) => "Full",
            var t when t >= TimeSpan.FromDays(1) => "Partial",
            _ => "None",
        };
    }

    private static ReservationValidationHandler BuildReservationChain()
    {
        var publishedEvent = new PublishedEventHandler();
        var availability = new AvailabilityHandler();
        var userStatus = new UserStatusHandler();
        var perUserLimit = new PerUserLimitHandler();
        var promoCode = new PromoCodeHandler();

        publishedEvent.SetNext(availability).SetNext(userStatus).SetNext(perUserLimit).SetNext(promoCode);
        return publishedEvent;
    }

    private async Task SaveChangesTranslatingConcurrencyAsync(CancellationToken cancellationToken) =>
        await unitOfWork.SaveChangesAsync(cancellationToken);
}
