import type { ReactNode } from "react";

// Shared request-state primitives. Every data-driven view in this app composes these so loading,
// empty, success and actionable-error states are consistent (docs/implementation/05-frontend-specification.md
// "UX contract").

export function Loading({ label = "Loading…" }: { label?: string }) {
  return (
    <div role="status" aria-live="polite" className="state state-loading">
      {label}
    </div>
  );
}

export function EmptyState({ message }: { message: string }) {
  return (
    <div role="status" className="state state-empty">
      {message}
    </div>
  );
}

export function ErrorState({ message, onRetry }: { message: string; onRetry?: () => void }) {
  return (
    <div role="alert" className="state state-error">
      <p>{message}</p>
      {onRetry && (
        <button type="button" onClick={onRetry}>
          Try again
        </button>
      )}
    </div>
  );
}

export function SuccessPanel({ children }: { children: ReactNode }) {
  return (
    <div role="status" aria-live="polite" className="state state-success">
      {children}
    </div>
  );
}
