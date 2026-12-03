import { useState } from "react";
import { useNavigate, Link, useLocation } from "react-router-dom";
import { apiClient, ApiError } from "../../api/client";
import type { LoginResponse } from "../../api/types";
import { requireEmail, requireNonEmpty } from "../../validation/fieldRules";
import { useSession } from "../../state/session";
import { ErrorState } from "../../components/RequestState";

// FR-01/FR-02: cookie-only login. The session/refresh cookies are set by the server and are never
// read by this component; only the (non-secret) userId/role in the response body is kept client-side,
// and purely for UI shaping (docs/implementation/05-frontend-specification.md "Session and security").
export function LoginPage() {
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [fieldError, setFieldError] = useState<string | null>(null);
  const [serverError, setServerError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const { setSession } = useSession();
  const navigate = useNavigate();
  const location = useLocation();

  async function handleSubmit(formEvent: React.FormEvent) {
    formEvent.preventDefault();
    const validationError = requireEmail(email) ?? requireNonEmpty(password, "Password");
    setFieldError(validationError);
    if (validationError) return;

    setServerError(null);
    setSubmitting(true);
    try {
      const result = await apiClient.post<LoginResponse>("/auth/login", { email, password });
      setSession(result);
      const redirectTo = (location.state as { from?: string } | null)?.from ?? "/";
      navigate(redirectTo, { replace: true });
    } catch (error) {
      setServerError(
        error instanceof ApiError ? error.problem.detail || error.problem.title : "Login failed. Try again.",
      );
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <section aria-labelledby="login-heading">
      <h1 id="login-heading">Log in</h1>
      <form onSubmit={handleSubmit}>
        <div className="field">
          <label htmlFor="email">Email</label>
          <input
            id="email"
            type="email"
            autoComplete="email"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
          />
        </div>
        <div className="field">
          <label htmlFor="password">Password</label>
          <input
            id="password"
            type="password"
            autoComplete="current-password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
          />
        </div>
        {fieldError && (
          <p role="alert" className="field">
            {fieldError}
          </p>
        )}
        {serverError && <ErrorState message={serverError} />}
        <button type="submit" className="btn btn-primary" disabled={submitting}>
          {submitting ? "Logging in…" : "Log in"}
        </button>
      </form>
      <p>
        No account? <Link to="/register">Register</Link>
      </p>
    </section>
  );
}
