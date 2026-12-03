import { createContext, useContext, useEffect, useMemo, useState, type ReactNode } from "react";
import type { ClientRole, LoginResponse } from "../api/types";
import { withCsrfHeader } from "../api/client";

const GATEWAY_BASE_URL = import.meta.env.VITE_GATEWAY_BASE_URL ?? "/api";

// Client-side role is presentation only: it shapes which UI renders, never an authorization decision.
// The gateway and each service re-check role/ownership/state server-side
// (docs/implementation/05-frontend-specification.md, CLAUDE.md "Security rules").
export type { ClientRole };

interface SessionState {
  /** "loading" only during the initial session-recovery attempt on first mount. */
  role: ClientRole | null | "loading";
  userId: string | null;
  setSession: (session: LoginResponse | null) => void;
}

const SessionContext = createContext<SessionState | null>(null);

export function SessionProvider({ children }: { children: ReactNode }) {
  const [role, setRole] = useState<ClientRole | null | "loading">("loading");
  const [userId, setUserId] = useState<string | null>(null);

  // No GET /api/auth/session endpoint exists; recovering a session after a page reload calls the
  // refresh endpoint directly (bypassing apiClient's own 401-retry-once wrapper, which would otherwise
  // retry this same refresh call a second time on an expected 401 for a logged-out visitor).
  useEffect(() => {
    let cancelled = false;
    fetch(`${GATEWAY_BASE_URL}/auth/refresh`, {
      method: "POST",
      credentials: "include",
      headers: withCsrfHeader("POST", { "X-Correlation-Id": crypto.randomUUID() }),
    })
      .then(async (response) => {
        if (cancelled) return;
        if (!response.ok) {
          setRole(null);
          setUserId(null);
          return;
        }
        const result = (await response.json()) as LoginResponse;
        setRole(result.role);
        setUserId(result.userId);
      })
      .catch(() => {
        if (!cancelled) {
          setRole(null);
          setUserId(null);
        }
      });
    return () => {
      cancelled = true;
    };
  }, []);

  const value = useMemo<SessionState>(
    () => ({
      role,
      userId,
      setSession: (session) => {
        setRole(session?.role ?? null);
        setUserId(session?.userId ?? null);
      },
    }),
    [role, userId],
  );

  return <SessionContext.Provider value={value}>{children}</SessionContext.Provider>;
}

export function useSession(): SessionState {
  const context = useContext(SessionContext);
  if (!context) throw new Error("useSession must be used within a SessionProvider");
  return context;
}
