import { useEffect, useState } from "react";
import { useNavigate, Link } from "react-router-dom";
import { useSession } from "../state/session";
import { apiClient } from "../api/client";
import type { UnreadCountResponse } from "../api/types";

const UNREAD_POLL_INTERVAL_MS = 30_000;

export function NavSession() {
  const { role, setSession } = useSession();
  const navigate = useNavigate();
  const [unreadCount, setUnreadCount] = useState(0);

  useEffect(() => {
    if (role === "loading" || role === null) {
      setUnreadCount(0);
      return;
    }

    let cancelled = false;
    function poll() {
      apiClient
        .get<UnreadCountResponse>("/notifications/mine/unread-count")
        .then((result) => {
          if (!cancelled) setUnreadCount(result.unreadCount);
        })
        .catch(() => {
          // Badge is a convenience; a transient failure here must not disrupt the rest of the nav.
        });
    }

    poll();
    const interval = setInterval(poll, UNREAD_POLL_INTERVAL_MS);
    return () => {
      cancelled = true;
      clearInterval(interval);
    };
  }, [role]);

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
      <Link to="/notifications" aria-label={unreadCount > 0 ? `${unreadCount} unread notifications` : "Notifications"}>
        Notifications{unreadCount > 0 && <span className="badge-count">{unreadCount}</span>}
      </Link>
      <span className="role-chip">{role}</span>
      <button type="button" className="btn btn-secondary" onClick={handleLogout}>
        Log out
      </button>
    </span>
  );
}
