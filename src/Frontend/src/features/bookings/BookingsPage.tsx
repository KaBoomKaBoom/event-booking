import { EmptyState } from "../../components/RequestState";

// Placeholder for the attendee "my bookings" list/detail view (FR-19) and the five-step reservation
// flow (select tickets, review/quote, pay, confirmation/tickets). Wired in a later implementation phase.
export function BookingsPage() {
  return (
    <section aria-labelledby="bookings-heading">
      <h1 id="bookings-heading">My bookings</h1>
      <EmptyState message="Booking flow is not implemented yet." />
    </section>
  );
}
