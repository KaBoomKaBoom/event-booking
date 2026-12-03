import { useState } from "react";
import { apiClient, ApiError } from "../../api/client";
import type { UserSearchResult } from "../../api/types";
import { EmptyState, ErrorState, Loading } from "../../components/RequestState";
import { StatusBadge } from "../../components/StatusBadge";

const MIN_SEARCH_LENGTH = 2;

// FR-05: admin discovers who to approve as an Organizer by email search - there is no self-service
// "request organizer status" flow (explicit scope decision; see catalog-identity-service.md).
export function AdminPage() {
  const [search, setSearch] = useState("");
  const [state, setState] = useState<
    { status: "idle" } | { status: "loading" } | { status: "error"; message: string } | { status: "ready"; results: UserSearchResult[] }
  >({ status: "idle" });
  const [approvingUserId, setApprovingUserId] = useState<string | null>(null);

  async function handleSearch(formEvent: React.FormEvent) {
    formEvent.preventDefault();
    const trimmed = search.trim();
    if (trimmed.length < MIN_SEARCH_LENGTH) {
      setState({ status: "error", message: `Search text must be at least ${MIN_SEARCH_LENGTH} characters.` });
      return;
    }

    setState({ status: "loading" });
    try {
      const results = await apiClient.get<UserSearchResult[]>(`/admin/users?search=${encodeURIComponent(trimmed)}`);
      setState({ status: "ready", results });
    } catch (error) {
      setState({ status: "error", message: error instanceof ApiError ? error.problem.detail || error.problem.title : "Search failed." });
    }
  }

  async function handleApprove(userId: string) {
    setApprovingUserId(userId);
    try {
      await apiClient.post<void>(`/admin/users/${userId}/approve-organizer`, undefined);
      setState((prev) =>
        prev.status === "ready"
          ? { status: "ready", results: prev.results.map((u) => (u.userId === userId ? { ...u, role: "Organizer", organizerApproved: true } : u)) }
          : prev,
      );
    } catch (error) {
      setState({ status: "error", message: error instanceof ApiError ? error.problem.detail || error.problem.title : "Could not approve this user." });
    } finally {
      setApprovingUserId(null);
    }
  }

  return (
    <section aria-labelledby="admin-heading">
      <div className="page-header">
        <h1 id="admin-heading">Administration</h1>
      </div>

      <form onSubmit={handleSearch}>
        <div className="field">
          <label htmlFor="admin-search">Find a user by email</label>
          <input
            id="admin-search"
            type="search"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="name@example.com"
          />
        </div>
        <button type="submit" className="btn btn-primary">
          Search
        </button>
      </form>

      {state.status === "loading" && <Loading label="Searching…" />}
      {state.status === "error" && <ErrorState message={state.message} />}
      {state.status === "ready" && state.results.length === 0 && <EmptyState message="No users match that search." />}
      {state.status === "ready" && state.results.length > 0 && (
        <ul className="data-list">
          {state.results.map((user) => (
            <li key={user.userId} className="data-row">
              <div>
                <strong>{user.email}</strong>
                <p className="meta">
                  {user.displayName} — <StatusBadge status={user.role} />
                </p>
              </div>
              {user.organizerApproved ? (
                <span className="badge badge-success">Approved organizer</span>
              ) : (
                <button
                  type="button"
                  className="btn btn-primary"
                  disabled={approvingUserId === user.userId}
                  onClick={() => handleApprove(user.userId)}
                >
                  {approvingUserId === user.userId ? "Approving…" : "Approve as organizer"}
                </button>
              )}
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
