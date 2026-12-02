import { EmptyState } from "../../components/RequestState";

// Placeholder for the attendee ticket/QR view with accessible non-QR fallback (FR-18, FR-19).
export function TicketsPage() {
  return (
    <section aria-labelledby="tickets-heading">
      <h1 id="tickets-heading">My tickets</h1>
      <EmptyState message="Ticket/QR view is not implemented yet." />
    </section>
  );
}
