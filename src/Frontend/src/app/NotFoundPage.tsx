import { Link } from "react-router-dom";
import { EmptyState } from "../components/RequestState";

// Catch-all for unknown routes - previously missing entirely, so an unknown URL rendered just the
// header/nav with a blank <main> (browser-verification follow-up).
export function NotFoundPage() {
  return (
    <section aria-labelledby="not-found-heading">
      <div className="page-header">
        <h1 id="not-found-heading">Page not found</h1>
      </div>
      <EmptyState message="There's nothing here." />
      <p>
        <Link to="/">Back to events</Link>
      </p>
    </section>
  );
}
