import { useEffect, useState } from "react";
import { apiClient, ApiError } from "../../api/client";
import type { MyEventSummary, PagedResult } from "../../api/types";
import { EmptyState, ErrorState, Loading } from "../../components/RequestState";

const GATEWAY_BASE_URL = import.meta.env.VITE_GATEWAY_BASE_URL ?? "/api";

// FR-28/FR-29: organizer sales/attendance reports. GET /api/reports/{sales,attendance} already sets
// Content-Disposition: attachment, so a plain same-origin navigation downloads the file with the
// session cookie attached - no blob/fetch plumbing needed.
export function ReportsPage() {
  const [state, setState] = useState<
    { status: "loading" } | { status: "error"; message: string } | { status: "ready"; events: MyEventSummary[] }
  >({ status: "loading" });
  const [eventId, setEventId] = useState("");
  const [format, setFormat] = useState<"csv" | "pdf">("csv");

  useEffect(() => {
    const controller = new AbortController();
    apiClient
      .getRetryable<PagedResult<MyEventSummary>>("/events/mine", { signal: controller.signal })
      .then((result) => {
        setState({ status: "ready", events: result.items });
        if (result.items.length > 0) setEventId(result.items[0].eventId);
      })
      .catch((error) => {
        if (error instanceof ApiError) {
          setState({ status: "error", message: error.problem.detail || error.problem.title });
        } else if ((error as Error).name !== "AbortError") {
          setState({ status: "error", message: "Could not load your events." });
        }
      });
    return () => controller.abort();
  }, []);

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
        <EmptyState message="Create and publish an event first to generate reports for it." />
      )}
      {state.status === "ready" && state.events.length > 0 && (
        <>
          <div className="field">
            <label htmlFor="report-event">Event</label>
            <select id="report-event" value={eventId} onChange={(e) => setEventId(e.target.value)}>
              {state.events.map((event) => (
                <option key={event.eventId} value={event.eventId}>
                  {event.title} ({event.status})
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
