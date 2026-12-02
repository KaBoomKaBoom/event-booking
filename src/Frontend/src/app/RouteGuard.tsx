import type { ReactNode } from "react";
import { Navigate } from "react-router-dom";
import { useSession, type ClientRole } from "../state/session";

// Client-side role gating only shapes which UI renders; it is never an authorization boundary
// (services and the gateway remain authoritative). Unauthenticated users are redirected to /login.
export function RouteGuard({ allow, children }: { allow: ClientRole[]; children: ReactNode }) {
  const { role } = useSession();

  if (role === null) {
    return <Navigate to="/login" replace />;
  }

  if (!allow.includes(role)) {
    return <Navigate to="/" replace />;
  }

  return <>{children}</>;
}
