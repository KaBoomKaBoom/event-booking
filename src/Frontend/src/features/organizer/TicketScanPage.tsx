import { useRef, useState } from "react";
import { apiClient, ApiError } from "../../api/client";
import type { ScanResponse } from "../../api/types";
import { ErrorState, SuccessPanel } from "../../components/RequestState";

// FR-16/FR-17: organizer/admin door-side ticket check-in. No camera - manual code entry, since a
// QR scanner integration is out of scope for this phase; the same POST /api/tickets/{code}/scan a
// camera-based scanner would call. A scan succeeds only once (CLAUDE.md "a ticket scan succeeds only
// once"), so a repeat scan of the same code returns a clear error rather than a silent no-op.
export function TicketScanPage() {
  const [code, setCode] = useState("");
  const [scanning, setScanning] = useState(false);
  const [result, setResult] = useState<ScanResponse | null>(null);
  const [error, setError] = useState<string | null>(null);
  const inputRef = useRef<HTMLInputElement>(null);

  async function handleScan() {
    const trimmed = code.trim();
    if (!trimmed) return;
    setScanning(true);
    setError(null);
    setResult(null);
    try {
      const response = await apiClient.post<ScanResponse>(`/tickets/${encodeURIComponent(trimmed)}/scan`, undefined);
      setResult(response);
    } catch (err) {
      setError(err instanceof ApiError ? err.problem.detail || err.problem.title : "Could not scan this ticket.");
    } finally {
      setScanning(false);
      setCode("");
      inputRef.current?.focus();
    }
  }

  return (
    <section aria-labelledby="scan-heading">
      <div className="page-header">
        <h1 id="scan-heading">Scan ticket</h1>
      </div>
      <form
        onSubmit={(e) => {
          e.preventDefault();
          handleScan();
        }}
      >
        <div className="field">
          <label htmlFor="ticket-code">Ticket code</label>
          <input
            id="ticket-code"
            ref={inputRef}
            type="text"
            autoFocus
            value={code}
            onChange={(e) => setCode(e.target.value)}
            placeholder="Scan or type the QR code"
          />
        </div>
        <button type="submit" className="btn btn-primary" disabled={scanning || !code.trim()}>
          {scanning ? "Scanning…" : "Scan"}
        </button>
      </form>

      {result && (
        <SuccessPanel>
          Ticket {result.ticketId.slice(0, 8)} admitted — status: {result.status}.
        </SuccessPanel>
      )}
      {error && <ErrorState message={error} />}
    </section>
  );
}
