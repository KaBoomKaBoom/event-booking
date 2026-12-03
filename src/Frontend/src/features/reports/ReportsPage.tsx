import { useEffect, useState } from "react";
import { apiClient, ApiError } from "../../api/client";
import type { EventSummary, MyEventSummary, PagedResult } from "../../api/types";
import { EmptyState, ErrorState, Loading } from "../../components/RequestState";
import { useSession } from "../../state/session";

const GATEWAY_BASE_URL = import.meta.env.VITE_GATEWAY_BASE_URL ?? "/api";

type ReportableEvent = { eventId: string; title: string; status?: string };

// FR-28/FR-29: organizer sales/attendance reports. GET /api/reports/{sales,attendance} already sets
// Content-Disposition: attachment, so a plain same-origin navigation downloads the file with the
// session cookie attached - no blob/fetch plumbing needed.
//
// An Organizer picks from their own events (/events/mine); an Administrator owns no events, so they
// pick from the public published-events list instead (/events) - the backend report handlers already
// bypass the ownership check for Administrator callers, they just needed a way to choose an eventId.
// Known limitation: the public list only includes Published events, so an Administrator can't report
// on a Draft/Cancelled event through this picker (see docs/components/frontend.md).
export function ReportsPage() {
  const { role } = useSession();
  const [state, setState] = useState<
    { status: "loading" } | { status: "error"; message: string } | { status: "ready"; events: ReportableEvent[] }
  >({ status: "loading" });
  const [eventId, setEventId] = useState("");
  const [format, setFormat] = useState<"csv" | "pdf">("csv");

  useEffect(() => {
    const controller = new AbortController();
    const request =
      role === "Administrator"
        ? apiClient.getRetryable<PagedResult<EventSummary>>("/events", { signal: controller.signal })
        : apiClient.getRetryable<PagedResult<MyEventSummary>>("/events/mine", { signal: controller.signal });
    request
      .then((result) => {
        setState({ status: "ready", events: result.items });
        if (result.items.length > 0) setEventId(result.items[0].eventId);
      })
      .catch((error) => {
        if (error instanceof ApiError) {
          setState({ status: "error", message: error.problem.detail || error.problem.title });
        } else if ((error as Error).name !== "AbortError") {
          setState({ status: "error", message: "Could not load events." });
        }
      });
    return () => controller.abort();
  }, [role]);

  function downloadUrl(kind: "sales" | "attendance"): string {
    return `${GATEWAY_BASE_URL}/reports/${kind}?eventId=${encodeURIComponent(eventId)}&format=${format}`;
  }

  return (
    <section aria-labelledby="reports-heading">
      <div className="page-header">
        <h1 id="reports-heading">Reports</h1>
      </div>

      {state.status === "loading" && <Loading label="Loading your events…" />}
      {state.status === "error" && <ErrorState message={state.message} />}
      {state.status === "ready" && state.events.length === 0 && (
        <EmptyState
          message={
            role === "Administrator"
              ? "No published events exist yet."
              : "Create and publish an event first to generate reports for it."
          }
        />
      )}
      {state.status === "ready" && state.events.length > 0 && (
        <>
          <div className="field">
            <label htmlFor="report-event">Event</label>
            <select id="report-event" value={eventId} onChange={(e) => setEventId(e.target.value)}>
              {state.events.map((event) => (
                <option key={event.eventId} value={event.eventId}>
                  {event.status ? `${event.title} (${event.status})` : event.title}
                </option>
              ))}
            </select>
          </div>
          <div className="field">
            <label htmlFor="report-format">Format</label>
            <select id="report-format" value={format} onChange={(e) => setFormat(e.target.value as "csv" | "pdf")}>
              <option value="csv">CSV</option>
              <option value="pdf">PDF</option>
            </select>
          </div>
          <div className="page-header-actions">
            <a className="btn btn-primary" href={downloadUrl("sales")}>
              Download sales report
            </a>
            <a className="btn btn-secondary" href={downloadUrl("attendance")}>
              Download attendance report
            </a>
          </div>
        </>
      )}
    </section>
  );
}
