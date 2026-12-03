import { EmptyState } from "../../components/RequestState";

// Placeholder for administrator account management and platform-wide statistics (FR-05, FR-30).
export function AdminPage() {
  return (
    <section aria-labelledby="admin-heading">
      <div className="page-header">
        <h1 id="admin-heading">Administration</h1>
      </div>
      <EmptyState message="Administration view is not implemented yet." />
    </section>
  );
}
