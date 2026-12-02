import { useState } from "react";
import { requireEmail, requireNonEmpty } from "../../validation/fieldRules";

// Placeholder login page. Submits to POST /api/auth/login in a later implementation phase; the
// session/refresh cookies are set by the server and are never read by this component.
export function LoginPage() {
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);

  function handleSubmit(formEvent: React.FormEvent) {
    formEvent.preventDefault();
    setError(requireEmail(email) ?? requireNonEmpty(password, "Password"));
  }

  return (
    <section aria-labelledby="login-heading">
      <h1 id="login-heading">Log in</h1>
      <form onSubmit={handleSubmit}>
        <label htmlFor="email">Email</label>
        <input id="email" type="email" value={email} onChange={(e) => setEmail(e.target.value)} />
        <label htmlFor="password">Password</label>
        <input
          id="password"
          type="password"
          value={password}
          onChange={(e) => setPassword(e.target.value)}
        />
        {error && <p role="alert">{error}</p>}
        <button type="submit" disabled>
          Log in (not implemented yet)
        </button>
      </form>
    </section>
  );
}
