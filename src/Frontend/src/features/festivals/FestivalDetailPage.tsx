import { useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { apiClient, ApiError } from "../../api/client";
import type { FestivalDetail } from "../../api/types";
import { EmptyState, ErrorState, Loading } from "../../components/RequestState";
import { StatusBadge } from "../../components/StatusBadge";
import { formatDateTime } from "../../utils/formatDate";

// FR-10: festival detail. Booking a festival "as one unit" is an open question not yet resolved at
// the Booking-service level (docs/implementation/16-open-questions-and-assumptions.md) - tickets are
// booked per child event below through the existing, unchanged single-event reservation flow.
export function FestivalDetailPage() {
  const { festivalId } = useParams<{ festivalId: string }>();
  const [state, setState] = useState<
    { status: "loading" } | { status: "error"; message: string } | { status: "ready"; festival: FestivalDetail }
  >({ status: "loading" });

  useEffect(() => {
    if (!festivalId) return;
    const controller = new AbortController();
    setState({ status: "loading" });
    apiClient
      .getRetryable<FestivalDetail>(`/festivals/${festivalId}`, { signal: controller.signal })
      .then((festival) => setState({ status: "ready", festival }))
      .catch((error) => {
        if (error instanceof ApiError) {
          setState({ status: "error", message: error.problem.detail || error.problem.title });
        } else if ((error as Error).name !== "AbortError") {
          setState({ status: "error", message: "Could not load this festival." });
        }
      });
    return () => controller.abort();
  }, [festivalId]);

  if (state.status === "loading") return <Loading label="Loading festival…" />;
  if (state.status === "error") return <ErrorState message={state.message} />;

  const { festival } = state;

  return (
    <section aria-labelledby="festival-detail-heading">
      <div className="page-header">
        <h1 id="festival-detail-heading">{festival.title}</h1>
        <StatusBadge status={festival.status} />
      </div>
      <p className="meta">
        {formatDateTime(festival.startsAt)} to {formatDateTime(festival.endsAt)}
        {festival.minPrice !== null && ` — from ${festival.minPrice.toFixed(2)} ${festival.currency}`}
      </p>
      <p style={{ marginTop: "var(--space-3)" }}>Tickets are booked per event below.</p>

      <h2 style={{ marginTop: "var(--space-6)", marginBottom: "var(--space-3)" }}>Events in this festival</h2>
      {festival.events.length === 0 ? (
        <EmptyState message="No events have been added to this festival yet." />
      ) : (
        <ul className="event-list">
          {festival.events.map((event) => (
            <li key={event.eventId} className="event-card">
              <div>
                <Link to={`/events/${event.eventId}`}>
                  <h3>{event.title}</h3>
                </Link>
                <p className="meta">
                  {event.venue}, {event.city} — {formatDateTime(event.startsAt)}
                </p>
              </div>
              <p className="price">
                {event.minPrice !== null ? `From ${event.minPrice.toFixed(2)} ${event.currency}` : "Pricing unavailable"}
              </p>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
