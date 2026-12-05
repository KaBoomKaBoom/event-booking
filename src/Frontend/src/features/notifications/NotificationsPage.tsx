import { useEffect, useState } from "react";
import { apiClient, ApiError } from "../../api/client";
import type { NotificationSummary, PagedResult } from "../../api/types";
import { EmptyState, ErrorState, Loading } from "../../components/RequestState";

// In-app notification inbox (derived requirement - see docs/components/notification-reporting-service.md).
// Opening this page auto-marks everything currently shown as read; read notifications stay in the list,
// dimmed, as history rather than disappearing.
export function NotificationsPage() {
  const [page, setPage] = useState(1);
  const [state, setState] = useState<
    | { status: "loading" }
    | { status: "error"; message: string }
    | { status: "ready"; notifications: NotificationSummary[]; page: number; pageSize: number; totalCount: number }
  >({ status: "loading" });

  useEffect(() => {
    const controller = new AbortController();
    setState({ status: "loading" });
    apiClient
      .getRetryable<PagedResult<NotificationSummary>>(`/notifications/mine?page=${page}`, { signal: controller.signal })
      .then((result) => {
        setState({
          status: "ready",
          notifications: result.items,
          page: result.page,
          pageSize: result.pageSize,
          totalCount: result.totalCount,
        });
        if (result.items.some((n) => !n.isRead)) {
          apiClient
            .post("/notifications/mine/mark-all-read", undefined)
            .then(() =>
              setState((prev) =>
                prev.status === "ready" ? { ...prev, notifications: prev.notifications.map((n) => ({ ...n, isRead: true })) } : prev,
              ),
            )
            .catch(() => {
              // Marking read is a convenience, not a correctness requirement - a failure here must not
              // block the user from seeing their notifications.
            });
        }
      })
      .catch((error) => {
        if (error instanceof ApiError) {
          setState({ status: "error", message: error.problem.detail || error.problem.title });
        } else if ((error as Error).name !== "AbortError") {
          setState({ status: "error", message: "Could not load your notifications." });
        }
      });
    return () => controller.abort();
  }, [page]);

  const hasNextPage = state.status === "ready" && state.page * state.pageSize < state.totalCount;
  const hasPreviousPage = state.status === "ready" && state.page > 1;

  return (
    <section aria-labelledby="notifications-heading">
      <div className="page-header">
        <h1 id="notifications-heading">Notifications</h1>
      </div>

      {state.status === "loading" && <Loading label="Loading your notifications…" />}
      {state.status === "error" && <ErrorState message={state.message} />}
      {state.status === "ready" && state.notifications.length === 0 && (
        <EmptyState message="You have no notifications yet." />
      )}
      {state.status === "ready" && state.notifications.length > 0 && (
        <>
          <ul className="data-list">
            {state.notifications.map((notification) => (
              <li key={notification.notificationId} className="data-row" style={notification.isRead ? { opacity: 0.6 } : undefined}>
                <div>
                  <h3>{notification.subject}</h3>
                  <p className="meta">{notification.body}</p>
                </div>
                <span className="figure">{new Date(notification.deliveredAt).toLocaleString()}</span>
              </li>
            ))}
          </ul>
          <div className="pager">
            <button type="button" className="btn btn-secondary" onClick={() => setPage((p) => p - 1)} disabled={!hasPreviousPage}>
              Previous
            </button>
            <span>
              Page {state.page} of {Math.max(1, Math.ceil(state.totalCount / state.pageSize))}
            </span>
            <button type="button" className="btn btn-secondary" onClick={() => setPage((p) => p + 1)} disabled={!hasNextPage}>
              Next
            </button>
          </div>
        </>
      )}
    </section>
  );
}
