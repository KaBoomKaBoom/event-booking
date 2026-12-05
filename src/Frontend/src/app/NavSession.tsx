import { useNavigate, Link } from "react-router-dom";
import { useSession } from "../state/session";
import { apiClient } from "../api/client";

// Session-area only (role chip, log in/out). The Notifications link lives in the main nav-links list
// (see WorkspaceMenu.tsx's sibling NotificationsNavLink in App.tsx) so it gets the same current-page
// and hover treatment as every other nav item, instead of a stray unscoped `a` link.
export function NavSession() {
  const { role, setSession } = useSession();
  const navigate = useNavigate();

  if (role === "loading") {
    return <span className="session-area">Checking session…</span>;
  }

  if (role === null) {
    return (
      <span className="session-area">
        <Link to="/login">Log in</Link>
        <Link to="/register" className="btn btn-primary">
          Register
        </Link>
      </span>
    );
  }

  async function handleLogout() {
    try {
      await apiClient.post("/auth/logout", undefined);
    } finally {
      setSession(null);
      navigate("/");
    }
  }

  return (
    <span className="session-area">
      <span className="role-chip">{role}</span>
      <button type="button" className="btn btn-secondary" onClick={handleLogout}>
        Log out
      </button>
    </span>
  );
}
