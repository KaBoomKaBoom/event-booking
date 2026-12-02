import { EmptyState } from "../../components/RequestState";

// Placeholder for administrator account management and platform-wide statistics (FR-05, FR-30).
export function AdminPage() {
  return (
    <section aria-labelledby="admin-heading">
      <h1 id="admin-heading">Administration</h1>
      <EmptyState message="Administration view is not implemented yet." />
    </section>
  );
}
