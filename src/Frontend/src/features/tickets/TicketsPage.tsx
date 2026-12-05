import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { apiClient, ApiError } from "../../api/client";
import type { BookingDetail, BookingSummary, EventDetail } from "../../api/types";
import { Loading, EmptyState, ErrorState } from "../../components/RequestState";
import { TicketCard } from "./TicketCard";

interface TicketGroup {
  bookingId: string;
  eventId: string;
  eventTitle: string | null;
  tickets: BookingDetail["tickets"];
}

// FR-18/FR-19: attendee ticket/QR view. There is no dedicated "my tickets" endpoint — tickets live
// inside each booking's detail, so this aggregates across every Issued/Used booking from
// GET /api/bookings/mine.
export function TicketsPage() {
  const [state, setState] = useState<
    { status: "loading" } | { status: "error"; message: string } | { status: "ready"; groups: TicketGroup[] }
  >({ status: "loading" });
  const [ticketTypeNames, setTicketTypeNames] = useState<Record<string, string>>({});

  function load() {
    const controller = new AbortController();
    setState({ status: "loading" });
    apiClient
      .getRetryable<BookingSummary[]>("/bookings/mine", { signal: controller.signal })
      .then(async (bookings) => {
        const ticketed = bookings.filter((b) => b.status === "Issued" || b.status === "Used");
        const details = await Promise.all(
          ticketed.map((b) => apiClient.getRetryable<BookingDetail>(`/bookings/${b.bookingId}`, { signal: controller.signal })),
        );
        const eventTitleByBookingId = new Map(ticketed.map((b) => [b.bookingId, b.eventTitle]));
        setState({
          status: "ready",
          groups: details
            .filter((detail) => detail.tickets.length > 0)
            .map((detail) => ({
              bookingId: detail.bookingId,
              eventId: detail.eventId,
              eventTitle: eventTitleByBookingId.get(detail.bookingId) ?? null,
              tickets: detail.tickets,
            })),
        });

        // GET /events/{id} is already public (same endpoint EventDetailPage uses) - fetched once per
        // distinct event to resolve ticketTypeId -> name without any backend change.
        const distinctEventIds = [...new Set(details.map((d) => d.eventId))];
        const events = await Promise.all(
          distinctEventIds.map((id) =>
            apiClient.getRetryable<EventDetail>(`/events/${id}`, { signal: controller.signal }).catch(() => null),
          ),
        );
        const names: Record<string, string> = {};
        for (const event of events) {
          if (!event) continue;
          for (const ticketType of event.ticketTypes) names[ticketType.ticketTypeId] = ticketType.name;
        }
        setTicketTypeNames(names);
      })
      .catch((error) => {
        if (error instanceof ApiError) {
          setState({ status: "error", message: error.problem.detail || error.problem.title });
        } else if ((error as Error).name !== "AbortError") {
          setState({ status: "error", message: "Could not load your tickets." });
        }
      });
    return () => controller.abort();
  }

  useEffect(load, []);

  return (
    <section aria-labelledby="tickets-heading">
      <div className="page-header">
        <h1 id="tickets-heading">My tickets</h1>
      </div>
      {state.status === "loading" && <Loading label="Loading your tickets…" />}
      {state.status === "error" && <ErrorState message={state.message} onRetry={load} />}
      {state.status === "ready" && state.groups.length === 0 && (
        <EmptyState message="No issued tickets yet. Tickets appear here once a booking is paid." />
      )}
      {state.status === "ready" &&
        state.groups.map((group) => (
          <div key={group.bookingId}>
            <h2>
              <Link to={`/bookings/${group.bookingId}`}>{group.eventTitle ?? `Booking ${group.bookingId.slice(0, 8)}`}</Link>
            </h2>
            <ul className="ticket-list">
              {group.tickets.map((ticket) => (
                <li key={ticket.ticketId}>
                  <TicketCard ticket={ticket} ticketTypeName={ticketTypeNames[ticket.ticketTypeId]} />
                </li>
              ))}
            </ul>
          </div>
        ))}
    </section>
  );
}
