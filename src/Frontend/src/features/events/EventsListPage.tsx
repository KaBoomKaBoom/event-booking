import { Loading } from "../../components/RequestState";

// Placeholder for the public event browse/search/filter page (FR-11). Wired to
// GET /api/events in a later implementation phase; see docs/components/frontend.md.
export function EventsListPage() {
  return (
    <section aria-labelledby="events-heading">
      <h1 id="events-heading">Browse events</h1>
      <Loading label="Event catalog is not implemented yet." />
    </section>
  );
}
