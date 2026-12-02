import { Loading } from "../../components/RequestState";

// Placeholder for the event detail page (FR-12): ticket types, price and eventual availability.
export function EventDetailPage() {
  return (
    <section aria-labelledby="event-detail-heading">
      <h1 id="event-detail-heading">Event details</h1>
      <Loading label="Event detail view is not implemented yet." />
    </section>
  );
}
