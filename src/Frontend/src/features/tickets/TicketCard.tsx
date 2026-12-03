import type { TicketSummary } from "../../api/types";
import { StatusBadge } from "../../components/StatusBadge";

// FR-18/FR-19 "QR displays are readable and include a non-QR fallback code"
// (05-frontend-specification.md "UX contract"). No QR-rendering library is part of this codebase yet
// (adding one is a dependency decision CLAUDE.md requires documenting/approving, not something to pull
// in silently) — this card deliberately renders only the accessible, human-read-aloud fallback code
// today; a scannable QR raster is a known gap tracked in docs/components/frontend.md.
export function TicketCard({ ticket }: { ticket: TicketSummary }) {
  return (
    <div className="ticket-card" aria-label={`Ticket ${ticket.status}`}>
      <StatusBadge status={ticket.status} />
      <hr className="ticket-stub-divider" />
      <p className="ticket-admit">Admit one — show this code at the gate</p>
      <code aria-label={`Ticket fallback code ${ticket.qrCode}`}>{ticket.qrCode}</code>
    </div>
  );
}
