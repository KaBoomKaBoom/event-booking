import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { apiClient, ApiError } from "../../api/client";
import type { FestivalSummary, PagedResult } from "../../api/types";
import { EmptyState, ErrorState, Loading } from "../../components/RequestState";
import { formatDate } from "../../utils/formatDate";

// FR-10: public browse of festivals that have at least one Published child event.
export function FestivalsListPage() {
  const [page, setPage] = useState(1);
  const [state, setState] = useState<
    | { status: "loading" }
    | { status: "error"; message: string }
    | { status: "ready"; festivals: FestivalSummary[]; page: number; pageSize: number; totalCount: number }
  >({ status: "loading" });

  useEffect(() => {
    const controller = new AbortController();
    setState({ status: "loading" });
    apiClient
      .getRetryable<PagedResult<FestivalSummary>>(`/festivals?page=${page}`, { signal: controller.signal })
      .then((result) =>
        setState({
          status: "ready",
          festivals: result.items,
          page: result.page,
          pageSize: result.pageSize,
          totalCount: result.totalCount,
        }),
      )
      .catch((error) => {
        if (error instanceof ApiError) {
          setState({ status: "error", message: error.problem.detail || error.problem.title });
        } else if ((error as Error).name !== "AbortError") {
          setState({ status: "error", message: "Could not load festivals." });
        }
      });
    return () => controller.abort();
  }, [page]);

  const hasNextPage = state.status === "ready" && state.page * state.pageSize < state.totalCount;
  const hasPreviousPage = state.status === "ready" && state.page > 1;
  const totalPages = state.status === "ready" ? Math.max(1, Math.ceil(state.totalCount / state.pageSize)) : 1;

  return (
    <section aria-labelledby="festivals-heading">
      <div className="page-header">
        <h1 id="festivals-heading">Festivals</h1>
      </div>

      {state.status === "loading" && <Loading label="Loading festivals…" />}
      {state.status === "error" && <ErrorState message={state.message} />}
      {state.status === "ready" && state.festivals.length === 0 && (
        <EmptyState message="No festivals are published yet." />
      )}
      {state.status === "ready" && state.festivals.length > 0 && (
        <>
          <ul className="event-list">
            {state.festivals.map((festival) => (
              <li key={festival.festivalId} className="event-card">
                <div>
                  <Link to={`/festivals/${festival.festivalId}`}>
                    <h2>{festival.title}</h2>
                  </Link>
                  <p className="meta">
                    {festival.eventCount} event{festival.eventCount === 1 ? "" : "s"} —{" "}
                    {formatDate(festival.startsAt)} to {formatDate(festival.endsAt)}
                  </p>
                </div>
                <p className="price">
                  {festival.minPrice !== null ? `From ${festival.minPrice.toFixed(2)} ${festival.currency}` : "Pricing unavailable"}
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
