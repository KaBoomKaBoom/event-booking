import QRCode from "react-qr-code";
import type { TicketSummary } from "../../api/types";
import { StatusBadge } from "../../components/StatusBadge";

// FR-18/FR-19 "QR displays are readable and include a non-QR fallback code"
// (05-frontend-specification.md "UX contract"). react-qr-code (user-approved addition, see
// docs/components/frontend.md) renders a real scannable code from ticket.qrCode; the monospace
// fallback text stays alongside it for screen readers, a failed scan, or a support call.
export function TicketCard({ ticket, ticketTypeName }: { ticket: TicketSummary; ticketTypeName?: string }) {
  return (
    <div className="ticket-card" aria-label={`Ticket ${ticket.status}`}>
      <StatusBadge status={ticket.status} />
      {ticketTypeName && <h3>{ticketTypeName}</h3>}
      <hr className="ticket-stub-divider" />
      <p className="ticket-admit">Admit one. Show this at the gate.</p>
      {ticket.qrCode && (
        <div className="ticket-qr" role="img" aria-label={`QR code for ticket ${ticket.qrCode}`}>
          <QRCode value={ticket.qrCode} size={128} />
        </div>
      )}
      <code aria-label={`Ticket fallback code ${ticket.qrCode}`}>{ticket.qrCode}</code>
    </div>
  );
}
