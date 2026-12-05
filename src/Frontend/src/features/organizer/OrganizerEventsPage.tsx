import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { apiClient, ApiError } from "../../api/client";
import type { EventIdResponse, MyEventSummary, PagedResult } from "../../api/types";
import { Loading, EmptyState, ErrorState } from "../../components/RequestState";
import { StatusBadge } from "../../components/StatusBadge";
import { RowMenu } from "../../components/RowMenu";
import { formatDateTime } from "../../utils/formatDate";

type RowAction = { kind: "cancel"; reason: string } | { kind: "clone"; newStartsAt: string; newEndsAt: string } | null;

// FR-09: the organizer's own event dashboard - create/edit/publish/cancel/clone, backed by
// GET /api/events/mine (all statuses, owner-scoped server-side).
export function OrganizerEventsPage() {
  const [state, setState] = useState<
    { status: "loading" } | { status: "error"; message: string } | { status: "ready"; events: MyEventSummary[] }
  >({ status: "loading" });
  const [rowActions, setRowActions] = useState<Record<string, RowAction>>({});
  const [busyEventId, setBusyEventId] = useState<string | null>(null);
  const [rowError, setRowError] = useState<string | null>(null);

  function load() {
    const controller = new AbortController();
    setState({ status: "loading" });
    apiClient
      .getRetryable<PagedResult<MyEventSummary>>("/events/mine", { signal: controller.signal })
      .then((result) => setState({ status: "ready", events: result.items }))
      .catch((error) => {
        if (error instanceof ApiError) {
          setState({ status: "error", message: error.problem.detail || error.problem.title });
        } else if ((error as Error).name !== "AbortError") {
          setState({ status: "error", message: "Could not load your events." });
        }
      });
    return () => controller.abort();
  }

  useEffect(load, []);

  async function handlePublish(eventId: string) {
    setRowError(null);
    setBusyEventId(eventId);
    try {
      await apiClient.post<void>(`/events/${eventId}/publish`, undefined);
      load();
    } catch (error) {
      setRowError(error instanceof ApiError ? error.problem.detail || error.problem.title : "Could not publish this event.");
    } finally {
      setBusyEventId(null);
    }
  }

  async function handleCancel(eventId: string, reason: string) {
    setRowError(null);
    setBusyEventId(eventId);
    try {
      await apiClient.post<void>(`/events/${eventId}/cancel`, { reason });
      setRowActions((prev) => ({ ...prev, [eventId]: null }));
      load();
    } catch (error) {
      setRowError(error instanceof ApiError ? error.problem.detail || error.problem.title : "Could not cancel this event.");
    } finally {
      setBusyEventId(null);
    }
  }

  async function handleClone(eventId: string, newStartsAt: string, newEndsAt: string) {
    setRowError(null);
    setBusyEventId(eventId);
    try {
      await apiClient.post<EventIdResponse>(`/events/${eventId}/clone`, {
        newStartsAt: new Date(newStartsAt).toISOString(),
        newEndsAt: new Date(newEndsAt).toISOString(),
      });
      setRowActions((prev) => ({ ...prev, [eventId]: null }));
      load();
    } catch (error) {
      setRowError(error instanceof ApiError ? error.problem.detail || error.problem.title : "Could not clone this event.");
    } finally {
      setBusyEventId(null);
    }
  }

  return (
    <section aria-labelledby="organizer-events-heading">
      <div className="page-header">
        <h1 id="organizer-events-heading">My events</h1>
        <div className="page-header-actions">
          <Link to="/organizer/events/new" className="btn btn-primary">
            Create event
          </Link>
        </div>
      </div>

      {rowError && <ErrorState message={rowError} />}
      {state.status === "loading" && <Loading label="Loading your events…" />}
      {state.status === "error" && <ErrorState message={state.message} onRetry={load} />}
      {state.status === "ready" && state.events.length === 0 && (
        <EmptyState message="You haven't created any events yet." />
      )}
      {state.status === "ready" && state.events.length > 0 && (
        <ul className="data-list">
          {state.events.map((event) => {
            const action = rowActions[event.eventId] ?? null;
            const busy = busyEventId === event.eventId;
            return (
              <li key={event.eventId} className="data-row" style={{ flexDirection: "column", alignItems: "stretch" }}>
                <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
                  <div>
                    <strong>{event.title}</strong>{" "}
                    <StatusBadge status={event.status} />
                    <p className="meta">
                      {event.venue}, {event.city} — {formatDateTime(event.startsAt)}
                    </p>
                  </div>
                  <div className="page-header-actions">
                    {event.status === "Draft" && (
                      <>
                        <Link to={`/organizer/events/${event.eventId}/edit`} className="btn btn-secondary">
                          Edit
                        </Link>
                        <button type="button" className="btn btn-primary" disabled={busy} onClick={() => handlePublish(event.eventId)}>
                          {busy ? "Publishing…" : "Publish"}
                        </button>
                      </>
                    )}
                    {event.status === "Published" && (
                      <button
                        type="button"
                        className="btn btn-danger"
                        disabled={busy}
                        onClick={() => setRowActions((prev) => ({ ...prev, [event.eventId]: { kind: "cancel", reason: "" } }))}
                      >
                        Cancel
                      </button>
                    )}
                    <RowMenu label="More">
                      <li role="none">
                        <Link to={`/organizer/events/${event.eventId}/promo-codes`} role="menuitem">
                          Promo codes
                        </Link>
                      </li>
                      <li role="none">
                        <button
                          type="button"
                          role="menuitem"
                          disabled={busy}
                          onClick={() =>
                            setRowActions((prev) => ({ ...prev, [event.eventId]: { kind: "clone", newStartsAt: "", newEndsAt: "" } }))
                          }
                        >
                          Clone
                        </button>
                      </li>
                    </RowMenu>
                  </div>
                </div>

                {action?.kind === "cancel" && (
                  <div className="row-action-panel">
                    <div className="field">
                      <label htmlFor={`cancel-reason-${event.eventId}`}>Reason for cancelling</label>
                      <input
                        id={`cancel-reason-${event.eventId}`}
                        type="text"
                        value={action.reason}
                        onChange={(e) =>
                          setRowActions((prev) => ({ ...prev, [event.eventId]: { kind: "cancel", reason: e.target.value } }))
                        }
                      />
                    </div>
                    <div className="page-header-actions">
                      <button
                        type="button"
                        className="btn btn-danger"
                        disabled={busy || action.reason.trim().length === 0}
                        onClick={() => handleCancel(event.eventId, action.reason.trim())}
                      >
                        {busy ? "Cancelling…" : "Confirm cancellation"}
                      </button>
                      <button
                        type="button"
                        className="btn btn-link"
                        onClick={() => setRowActions((prev) => ({ ...prev, [event.eventId]: null }))}
                      >
                        Back
                      </button>
                    </div>
                  </div>
                )}

                {action?.kind === "clone" && (
                  <div className="row-action-panel">
                    <div className="field-grid">
                      <div className="field">
                        <label htmlFor={`clone-start-${event.eventId}`}>New start</label>
                        <input
                          id={`clone-start-${event.eventId}`}
                          type="datetime-local"
                          value={action.newStartsAt}
                          onChange={(e) =>
                            setRowActions((prev) => ({
                              ...prev,
                              [event.eventId]: { kind: "clone", newStartsAt: e.target.value, newEndsAt: action.newEndsAt },
                            }))
                          }
                        />
                      </div>
                      <div className="field">
                        <label htmlFor={`clone-end-${event.eventId}`}>New end</label>
                        <input
                          id={`clone-end-${event.eventId}`}
                          type="datetime-local"
                          value={action.newEndsAt}
                          onChange={(e) =>
                            setRowActions((prev) => ({
                              ...prev,
                              [event.eventId]: { kind: "clone", newStartsAt: action.newStartsAt, newEndsAt: e.target.value },
                            }))
                          }
                        />
                      </div>
                    </div>
                    <div className="page-header-actions">
                      <button
                        type="button"
                        className="btn btn-primary"
                        disabled={busy || !action.newStartsAt || !action.newEndsAt}
                        onClick={() => handleClone(event.eventId, action.newStartsAt, action.newEndsAt)}
                      >
                        {busy ? "Cloning…" : "Create clone (Draft)"}
                      </button>
                      <button
                        type="button"
                        className="btn btn-link"
                        onClick={() => setRowActions((prev) => ({ ...prev, [event.eventId]: null }))}
                      >
                        Back
                      </button>
                    </div>
                  </div>
                )}
              </li>
            );
          })}
        </ul>
      )}
    </section>
  );
}
