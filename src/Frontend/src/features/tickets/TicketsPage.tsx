import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { apiClient, ApiError } from "../../api/client";
import type { BookingDetail, BookingSummary } from "../../api/types";
import { Loading, EmptyState, ErrorState } from "../../components/RequestState";
import { TicketCard } from "./TicketCard";

interface TicketGroup {
  bookingId: string;
  eventId: string;
  tickets: BookingDetail["tickets"];
}

// FR-18/FR-19: attendee ticket/QR view. There is no dedicated "my tickets" endpoint — tickets live
// inside each booking's detail, so this aggregates across every Issued/Used booking from
// GET /api/bookings/mine.
export function TicketsPage() {
  const [state, setState] = useState<
    { status: "loading" } | { status: "error"; message: string } | { status: "ready"; groups: TicketGroup[] }
  >({ status: "loading" });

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
        setState({
          status: "ready",
          groups: details
            .filter((detail) => detail.tickets.length > 0)
            .map((detail) => ({ bookingId: detail.bookingId, eventId: detail.eventId, tickets: detail.tickets })),
        });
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
              <Link to={`/bookings/${group.bookingId}`}>Booking {group.bookingId.slice(0, 8)}</Link>
            </h2>
            <ul className="ticket-list">
              {group.tickets.map((ticket) => (
                <li key={ticket.ticketId}>
                  <TicketCard ticket={ticket} />
                </li>
              ))}
            </ul>
          </div>
        ))}
    </section>
  );
}
