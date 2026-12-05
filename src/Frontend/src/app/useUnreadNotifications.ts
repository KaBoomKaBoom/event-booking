import { useEffect, useState } from "react";
import { apiClient } from "../api/client";
import type { UnreadCountResponse } from "../api/types";
import { useSession } from "../state/session";

const UNREAD_POLL_INTERVAL_MS = 30_000;

export function useUnreadNotificationCount(): number {
  const { role } = useSession();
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

  return unreadCount;
}
