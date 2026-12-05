import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { apiClient, ApiError } from "../../api/client";
import type { EventSummary, PagedResult } from "../../api/types";
import { Loading, EmptyState, ErrorState } from "../../components/RequestState";
import { formatDateTime } from "../../utils/formatDate";

// FR-06: public browse of published events. Step 0 of the booking flow (not counted toward the
// five-step reservation flow itself, which starts at event detail's ticket selection).
export function EventsListPage() {
  const [search, setSearch] = useState("");
  const [category, setCategory] = useState("");
  const [city, setCity] = useState("");
  const [page, setPage] = useState(1);
  const [state, setState] = useState<
    | { status: "loading" }
    | { status: "error"; message: string }
    | { status: "ready"; events: EventSummary[]; page: number; pageSize: number; totalCount: number }
  >({ status: "loading" });

  useEffect(() => {
    const controller = new AbortController();
    setState({ status: "loading" });
    const params = new URLSearchParams();
    if (search.trim()) params.set("search", search.trim());
    if (category.trim()) params.set("category", category.trim());
    if (city.trim()) params.set("city", city.trim());
    params.set("page", String(page));
    const query = params.toString() ? `?${params.toString()}` : "";
    apiClient
      .getRetryable<PagedResult<EventSummary>>(`/events${query}`, { signal: controller.signal })
      .then((result) =>
        setState({
          status: "ready",
          events: result.items,
          page: result.page,
          pageSize: result.pageSize,
          totalCount: result.totalCount,
        }),
      )
      .catch((error) => {
        if (error instanceof ApiError) {
          setState({ status: "error", message: error.problem.detail || error.problem.title });
        } else if ((error as Error).name !== "AbortError") {
          setState({ status: "error", message: "Could not load events." });
        }
      });
    return () => controller.abort();
  }, [search, category, city, page]);

  const hasNextPage = state.status === "ready" && state.page * state.pageSize < state.totalCount;
  const hasPreviousPage = state.status === "ready" && state.page > 1;
  // Derived/presentational filter (not an approved backend decision): hide events whose end time has
  // already passed. Pagination counts still come from the server's unfiltered result set.
  const visibleEvents = state.status === "ready" ? state.events.filter((event) => new Date(event.endsAt) >= new Date()) : [];
  const totalPages = state.status === "ready" ? Math.max(1, Math.ceil(state.totalCount / state.pageSize)) : 1;

  return (
    <section aria-labelledby="events-heading">
      <div className="page-header">
        <h1 id="events-heading">Events</h1>
      </div>
      <div className="filters">
        <div className="field">
          <label htmlFor="event-search">Search by title</label>
          <input
            id="event-search"
            type="search"
            value={search}
            onChange={(e) => {
              setPage(1);
              setSearch(e.target.value);
            }}
            placeholder="Title"
          />
        </div>
        <div className="field">
          <label htmlFor="event-category">Category</label>
          <input
            id="event-category"
            type="search"
            value={category}
            onChange={(e) => {
              setPage(1);
              setCategory(e.target.value);
            }}
            placeholder="e.g. Music"
          />
        </div>
        <div className="field">
          <label htmlFor="event-city">City</label>
          <input
            id="event-city"
            type="search"
            value={city}
            onChange={(e) => {
              setPage(1);
              setCity(e.target.value);
            }}
            placeholder="e.g. Chisinau"
          />
        </div>
      </div>
      {state.status === "loading" && <Loading label="Loading events…" />}
      {state.status === "error" && <ErrorState message={state.message} onRetry={() => setSearch((s) => s)} />}
      {state.status === "ready" && visibleEvents.length === 0 && (
        <EmptyState message="No published events match your search." />
      )}
      {state.status === "ready" && visibleEvents.length > 0 && (
        <>
          <ul className="event-list">
            {visibleEvents.map((event) => (
              <li key={event.eventId} className="event-card">
                <div>
                  <Link to={`/events/${event.eventId}`}>
                    <h2>{event.title}</h2>
                  </Link>
                  <p className="meta">
                    {event.venue}, {event.city} — {formatDateTime(event.startsAt)}
                  </p>
                </div>
                <p className="price">
                  {event.minPrice !== null
                    ? `From ${event.minPrice.toFixed(2)} ${event.currency}`
                    : "Pricing unavailable"}
                </p>
              </li>
            ))}
          </ul>
          {totalPages > 1 && (
            <div className="pager">
              <button type="button" className="btn btn-secondary" onClick={() => setPage((p) => p - 1)} disabled={!hasPreviousPage}>
                Previous
              </button>
              <span>
                Page {state.page} of {totalPages}
              </span>
              <button type="button" className="btn btn-secondary" onClick={() => setPage((p) => p + 1)} disabled={!hasNextPage}>
                Next
              </button>
            </div>
          )}
        </>
      )}
    </section>
  );
}
