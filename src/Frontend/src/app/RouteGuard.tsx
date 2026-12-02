import type { ReactNode } from "react";
import { Navigate } from "react-router-dom";
import { useSession } from "../state/session";
import { Loading } from "../components/RequestState";
import type { ClientRole } from "../api/types";

// Client-side role gating only shapes which UI renders; it is never an authorization boundary
// (services and the gateway remain authoritative). Unauthenticated users are redirected to /login.
export function RouteGuard({ allow, children }: { allow: ClientRole[]; children: ReactNode }) {
  const { role } = useSession();

  if (role === "loading") {
    return <Loading label="Checking session…" />;
  }

  if (role === null) {
    return <Navigate to="/login" replace />;
  }

  if (!allow.includes(role)) {
    return <Navigate to="/" replace />;
  }

  return <>{children}</>;
}
