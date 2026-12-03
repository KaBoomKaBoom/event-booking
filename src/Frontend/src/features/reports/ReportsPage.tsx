import { EmptyState } from "../../components/RequestState";

// Placeholder for organizer sales/attendance reports with CSV/PDF export (FR-28, FR-29).
export function ReportsPage() {
  return (
    <section aria-labelledby="reports-heading">
      <div className="page-header">
        <h1 id="reports-heading">Reports</h1>
      </div>
      <EmptyState message="Organizer reports are not implemented yet." />
    </section>
  );
}
