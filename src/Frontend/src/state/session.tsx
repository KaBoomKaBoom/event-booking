import { createContext, useContext, useMemo, useState, type ReactNode } from "react";

// Client-side role is presentation only: it shapes which UI renders, never an authorization decision.
// The gateway and each service re-check role/ownership/state server-side
// (docs/implementation/05-frontend-specification.md, CLAUDE.md "Security rules").
export type ClientRole = "Attendee" | "Organizer" | "Administrator" | null;

interface SessionState {
  role: ClientRole;
  setRole: (role: ClientRole) => void;
}

const SessionContext = createContext<SessionState | null>(null);

export function SessionProvider({ children }: { children: ReactNode }) {
  // Populated by a future call to GET /api/auth/session once login/refresh (roadmap phase 4/9) exists.
  const [role, setRole] = useState<ClientRole>(null);
  const value = useMemo(() => ({ role, setRole }), [role]);
  return <SessionContext.Provider value={value}>{children}</SessionContext.Provider>;
}

export function useSession(): SessionState {
  const context = useContext(SessionContext);
  if (!context) throw new Error("useSession must be used within a SessionProvider");
  return context;
}
