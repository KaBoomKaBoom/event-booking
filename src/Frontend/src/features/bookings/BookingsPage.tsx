import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { apiClient, ApiError } from "../../api/client";
import type { BookingSummary } from "../../api/types";
import { Loading, EmptyState, ErrorState } from "../../components/RequestState";
import { StatusBadge } from "../../components/StatusBadge";

// FR-19: attendee's own booking list, each linking into the review/pay/confirmation steps on
// BookingDetailPage.
export function BookingsPage() {
  const [state, setState] = useState<
    { status: "loading" } | { status: "error"; message: string } | { status: "ready"; bookings: BookingSummary[] }
  >({ status: "loading" });

  function load() {
    const controller = new AbortController();
    setState({ status: "loading" });
    apiClient
      .getRetryable<BookingSummary[]>("/bookings/mine", { signal: controller.signal })
      .then((bookings) => setState({ status: "ready", bookings }))
      .catch((error) => {
        if (error instanceof ApiError) {
          setState({ status: "error", message: error.problem.detail || error.problem.title });
        } else if ((error as Error).name !== "AbortError") {
          setState({ status: "error", message: "Could not load your bookings." });
        }
      });
    return () => controller.abort();
  }

  useEffect(load, []);

  return (
    <section aria-labelledby="bookings-heading">
      <div className="page-header">
        <h1 id="bookings-heading">My bookings</h1>
      </div>
      {state.status === "loading" && <Loading label="Loading your bookings…" />}
      {state.status === "error" && <ErrorState message={state.message} onRetry={load} />}
      {state.status === "ready" && state.bookings.length === 0 && (
        <EmptyState message="You have no bookings yet. Browse events to reserve tickets." />
      )}
      {state.status === "ready" && state.bookings.length > 0 && (
        <ul className="booking-list">
          {state.bookings.map((booking) => (
            <li key={booking.bookingId} className="data-row">
              <Link to={`/bookings/${booking.bookingId}`}>{booking.eventTitle ?? `Booking ${booking.bookingId.slice(0, 8)}`}</Link>
              <span className="figure">
                <StatusBadge status={booking.status} />
                {booking.total !== null ? ` ${booking.total.toFixed(2)} ${booking.currency}` : ""}
              </span>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
