import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { apiClient, ApiError } from "../../api/client";
import type {
  FestivalIdResponse,
  FestivalSummary,
  MyEventSummary,
  PagedResult,
} from "../../api/types";
import { Loading, EmptyState, ErrorState } from "../../components/RequestState";
import { StatusBadge } from "../../components/StatusBadge";

// FR-10: the organizer's own festival dashboard - create a festival, then add their own events to it.
// Backed by GET /api/festivals/mine (all statuses, owner-scoped) and GET /api/events/mine (to pick
// which event to add). A festival with no Published child stays Draft/invisible to the public list
// and detail page (see FestivalsListPage/FestivalDetailPage) until at least one child is Published.
export function OrganizerFestivalsPage() {
  const [state, setState] = useState<
    { status: "loading" } | { status: "error"; message: string } | { status: "ready"; festivals: FestivalSummary[] }
  >({ status: "loading" });
  const [myEvents, setMyEvents] = useState<MyEventSummary[]>([]);
  const [newTitle, setNewTitle] = useState("");
  const [creating, setCreating] = useState(false);
  const [createError, setCreateError] = useState<string | null>(null);
  const [addEventSelection, setAddEventSelection] = useState<Record<string, string>>({});
  const [busyFestivalId, setBusyFestivalId] = useState<string | null>(null);
  const [rowError, setRowError] = useState<string | null>(null);

  function load() {
    setState({ status: "loading" });
    apiClient
      .getRetryable<PagedResult<FestivalSummary>>("/festivals/mine")
      .then((result) => setState({ status: "ready", festivals: result.items }))
      .catch((error) => {
        setState({
          status: "error",
          message: error instanceof ApiError ? error.problem.detail || error.problem.title : "Could not load your festivals.",
        });
      });
  }

  useEffect(load, []);

  useEffect(() => {
    apiClient
      .getRetryable<PagedResult<MyEventSummary>>("/events/mine?pageSize=100")
      .then((result) => setMyEvents(result.items))
      .catch(() => setMyEvents([]));
  }, []);

  async function handleCreate() {
    setCreateError(null);
    setCreating(true);
    try {
      await apiClient.post<FestivalIdResponse>("/festivals", { title: newTitle.trim() });
      setNewTitle("");
      load();
    } catch (error) {
      setCreateError(error instanceof ApiError ? error.problem.detail || error.problem.title : "Could not create this festival.");
    } finally {
      setCreating(false);
    }
  }

  async function handleAddEvent(festivalId: string) {
    const eventId = addEventSelection[festivalId];
    if (!eventId) return;
    setRowError(null);
    setBusyFestivalId(festivalId);
    try {
      await apiClient.post<void>(`/festivals/${festivalId}/events`, { eventId });
      setAddEventSelection((prev) => ({ ...prev, [festivalId]: "" }));
      load();
    } catch (error) {
      setRowError(error instanceof ApiError ? error.problem.detail || error.problem.title : "Could not add this event.");
    } finally {
      setBusyFestivalId(null);
    }
  }

  return (
    <section aria-labelledby="organizer-festivals-heading">
      <div className="page-header">
        <h1 id="organizer-festivals-heading">My festivals</h1>
      </div>

      <h2 style={{ marginBottom: "var(--space-3)" }}>Create a festival</h2>
      <form
        onSubmit={(e) => {
          e.preventDefault();
          handleCreate();
        }}
      >
        <div className="field">
          <label htmlFor="festival-new-title">Title</label>
          <input id="festival-new-title" type="text" required value={newTitle} onChange={(e) => setNewTitle(e.target.value)} />
        </div>
        {createError && <ErrorState message={createError} onRetry={handleCreate} />}
        <button type="submit" className="btn btn-primary" disabled={creating || newTitle.trim().length === 0}>
          {creating ? "Creating…" : "Create festival"}
        </button>
      </form>

      <h2 style={{ marginTop: "var(--space-6)", marginBottom: "var(--space-3)" }}>Your festivals</h2>
      {rowError && <ErrorState message={rowError} />}
      {state.status === "loading" && <Loading label="Loading your festivals…" />}
      {state.status === "error" && <ErrorState message={state.message} onRetry={load} />}
      {state.status === "ready" && state.festivals.length === 0 && (
        <EmptyState message="You haven't created any festivals yet." />
      )}
      {state.status === "ready" && state.festivals.length > 0 && (
        <ul className="data-list">
          {state.festivals.map((festival) => {
            const busy = busyFestivalId === festival.festivalId;
            const addableEvents = myEvents.filter((e) => e.status !== "Cancelled");
            return (
              <li key={festival.festivalId} className="data-row" style={{ flexDirection: "column", alignItems: "stretch" }}>
                <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
                  <div>
                    <strong>{festival.title}</strong> <StatusBadge status={festival.status} />
                    <p className="meta">
                      {festival.eventCount} event{festival.eventCount === 1 ? "" : "s"}
                    </p>
                  </div>
                  <Link to={`/festivals/${festival.festivalId}`} className="btn btn-secondary">
                    View
                  </Link>
                </div>

                <div className="field" style={{ marginTop: "var(--space-3)" }}>
                  <label htmlFor={`add-event-${festival.festivalId}`}>Add one of your events</label>
                  <select
                    id={`add-event-${festival.festivalId}`}
                    value={addEventSelection[festival.festivalId] ?? ""}
                    onChange={(e) => setAddEventSelection((prev) => ({ ...prev, [festival.festivalId]: e.target.value }))}
                  >
                    <option value="">Select an event…</option>
                    {addableEvents.map((event) => (
                      <option key={event.eventId} value={event.eventId}>
                        {event.title} ({event.status})
                      </option>
                    ))}
                  </select>
                  <div className="page-header-actions" style={{ marginTop: "var(--space-2)" }}>
                    <button
                      type="button"
                      className="btn btn-primary"
                      disabled={busy || !addEventSelection[festival.festivalId]}
                      onClick={() => handleAddEvent(festival.festivalId)}
                    >
                      {busy ? "Adding…" : "Add event"}
                    </button>
                  </div>
                </div>
              </li>
            );
          })}
        </ul>
      )}
    </section>
  );
}
