import { useCallback, useEffect, useState } from "react";
import { useParams } from "react-router-dom";
import { apiClient, ApiError } from "../../api/client";
import type { BookingDetail, PayResponse, PaymentMethod } from "../../api/types";
import { Loading, ErrorState, SuccessPanel } from "../../components/RequestState";
import { ReservationCountdown } from "../../components/ReservationCountdown";
import { StatusBadge } from "../../components/StatusBadge";
import { TicketCard } from "../tickets/TicketCard";

// Each simulated provider's adapter validates a family-specific token prefix (never real card data,
// per CLAUDE.md "never process or store real card data"); must match
// src/Services/Payment/Infrastructure/Providers/{Card,PayPal,BankTransfer}/*PaymentValidator.cs.
const SIMULATED_TOKEN_PREFIX: Record<string, string> = {
  Card: "tok_card_",
  PayPal: "tok_paypal_",
  BankTransfer: "tok_bank_",
};

// Steps 3-5 of the five-step booking flow (05-frontend-specification.md): review the reservation
// while it holds, pay, then see confirmation/tickets. Booking is the saga orchestrator — this page
// never calls Payment directly, only Booking's own /pay endpoint (CLAUDE.md "Booking saga rules").
export function BookingDetailPage() {
  const { bookingId } = useParams<{ bookingId: string }>();
  const [state, setState] = useState<
    { status: "loading" } | { status: "error"; message: string } | { status: "ready"; booking: BookingDetail }
  >({ status: "loading" });
  const [methods, setMethods] = useState<PaymentMethod[]>([]);
  const [selectedMethod, setSelectedMethod] = useState("");
  const [paying, setPaying] = useState(false);
  const [payError, setPayError] = useState<string | null>(null);

  const loadBooking = useCallback(() => {
    if (!bookingId) return;
    setState({ status: "loading" });
    apiClient
      .get<BookingDetail>(`/bookings/${bookingId}`)
      .then((booking) => setState({ status: "ready", booking }))
      .catch((error) => {
        setState({
          status: "error",
          message: error instanceof ApiError ? error.problem.detail || error.problem.title : "Could not load this booking.",
        });
      });
  }, [bookingId]);

  useEffect(loadBooking, [loadBooking]);

  useEffect(() => {
    if (state.status === "ready" && state.booking.status === "Reserved" && methods.length === 0) {
      apiClient
        .getRetryable<PaymentMethod[]>("/payment-methods")
        .then((result) => {
          setMethods(result);
          setSelectedMethod(result[0]?.family ?? "");
        })
        .catch(() => setMethods([]));
    }
  }, [state, methods.length]);

  async function handlePay() {
    if (!bookingId || !selectedMethod) return;
    setPayError(null);
    setPaying(true);
    try {
      const tokenPrefix = SIMULATED_TOKEN_PREFIX[selectedMethod] ?? "tok_card_";
      const result = await apiClient.post<PayResponse>(`/bookings/${bookingId}/pay`, {
        providerFamily: selectedMethod,
        // Providers are simulated end-to-end (CLAUDE.md "never process or store real card data");
        // no real card data is ever collected client-side.
        providerToken: `${tokenPrefix}${crypto.randomUUID()}`,
        idempotencyKey: crypto.randomUUID(),
      });
      if (result.status === "Issued" || result.status === "Paid") {
        loadBooking();
      } else {
        setPayError(result.failureReasonCode ?? "Payment was not successful.");
        loadBooking();
      }
    } catch (error) {
      setPayError(error instanceof ApiError ? error.problem.detail || error.problem.title : "Payment failed.");
    } finally {
      setPaying(false);
    }
  }

  if (state.status === "loading") return <Loading label="Loading booking…" />;
  if (state.status === "error") return <ErrorState message={state.message} onRetry={loadBooking} />;

  const { booking } = state;

  return (
    <section aria-labelledby="booking-heading">
      <div className="page-header">
        <h1 id="booking-heading">Booking {booking.bookingId.slice(0, 8)}</h1>
        <StatusBadge status={booking.status} />
      </div>

      {booking.status === "Reserved" && (
        <div>
          <p className="num" style={{ marginBottom: "var(--space-5)" }}>
            Reservation holds for: <ReservationCountdown expiresAt={booking.expiresAt} onExpired={loadBooking} />
          </p>

          <h2 style={{ marginBottom: "var(--space-3)" }}>Pay</h2>
          {methods.length === 0 ? (
            <Loading label="Loading payment methods…" />
          ) : (
            <div className="field">
              <label htmlFor="payment-method">Payment method</label>
              <select id="payment-method" value={selectedMethod} onChange={(e) => setSelectedMethod(e.target.value)}>
                {methods.map((method) => (
                  <option key={method.family} value={method.family}>
                    {method.displayName}
                  </option>
                ))}
              </select>
            </div>
          )}
          {payError && <ErrorState message={payError} onRetry={handlePay} />}
          <button type="button" className="btn btn-primary" disabled={paying || !selectedMethod} onClick={handlePay}>
            {paying ? "Paying…" : "Pay now"}
          </button>
        </div>
      )}

      {(booking.status === "Issued" || booking.status === "Used") && (
        <div>
          <SuccessPanel>
            Payment confirmed — {booking.total?.toFixed(2)} {booking.currency}. Your tickets are ready below.
          </SuccessPanel>
          <h2>Your tickets</h2>
          <ul className="ticket-list">
            {booking.tickets.map((ticket) => (
              <li key={ticket.ticketId}>
                <TicketCard ticket={ticket} />
              </li>
            ))}
          </ul>
        </div>
      )}

      {(booking.status === "Expired" || booking.status === "Cancelled" || booking.status === "Refunded") && (
        <ErrorState message={`This booking is ${booking.status.toLowerCase()} and can no longer be paid.`} />
      )}
    </section>
  );
}
