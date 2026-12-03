import { useState } from "react";
import { useNavigate, Link } from "react-router-dom";
import { apiClient, ApiError } from "../../api/client";
import type { RegisterResponse } from "../../api/types";
import { requireEmail, requireNonEmpty, requirePasswordStrength } from "../../validation/fieldRules";
import { ErrorState, SuccessPanel } from "../../components/RequestState";

// FR-01: registration. Does not log the user in automatically — the server issues no cookies on
// register (only on login/refresh), so this redirects to /login after success.
export function RegisterPage() {
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [displayName, setDisplayName] = useState("");
  const [fieldError, setFieldError] = useState<string | null>(null);
  const [serverError, setServerError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [registered, setRegistered] = useState(false);
  const navigate = useNavigate();

  async function handleSubmit(formEvent: React.FormEvent) {
    formEvent.preventDefault();
    const validationError =
      requireEmail(email) ?? requirePasswordStrength(password) ?? requireNonEmpty(displayName, "Display name");
    setFieldError(validationError);
    if (validationError) return;

    setServerError(null);
    setSubmitting(true);
    try {
      await apiClient.post<RegisterResponse>("/auth/register", { email, password, displayName });
      setRegistered(true);
      setTimeout(() => navigate("/login", { replace: true }), 1500);
    } catch (error) {
      setServerError(
        error instanceof ApiError ? error.problem.detail || error.problem.title : "Registration failed. Try again.",
      );
    } finally {
      setSubmitting(false);
    }
  }

  if (registered) {
    return (
      <section aria-labelledby="register-heading">
        <h1 id="register-heading">Register</h1>
        <SuccessPanel>Account created. Redirecting to login…</SuccessPanel>
      </section>
    );
  }

  return (
    <section aria-labelledby="register-heading">
      <h1 id="register-heading">Register</h1>
      <form onSubmit={handleSubmit}>
        <div className="field">
          <label htmlFor="displayName">Display name</label>
          <input
            id="displayName"
            type="text"
            autoComplete="name"
            value={displayName}
            onChange={(e) => setDisplayName(e.target.value)}
          />
        </div>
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
            autoComplete="new-password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
          />
          <p id="password-hint" className="hint">
            At least 10 characters, including an uppercase letter and a digit.
          </p>
        </div>
        {fieldError && (
          <p role="alert" className="field">
            {fieldError}
          </p>
        )}
        {serverError && <ErrorState message={serverError} />}
        <button type="submit" className="btn btn-primary" disabled={submitting}>
          {submitting ? "Creating account…" : "Register"}
        </button>
      </form>
      <p>
        Already have an account? <Link to="/login">Log in</Link>
      </p>
    </section>
  );
}
