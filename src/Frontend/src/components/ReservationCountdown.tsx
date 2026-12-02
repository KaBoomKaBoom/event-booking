import { useEffect, useState } from "react";

// Reservation countdown is always derived from the server-provided expiresAt; the client has no
// authority to extend it and must refetch booking state once it reaches zero
// (docs/implementation/05-frontend-specification.md "UX contract").

export function ReservationCountdown({ expiresAt, onExpired }: { expiresAt: string; onExpired: () => void }) {
  const [remainingMs, setRemainingMs] = useState(() => Date.parse(expiresAt) - Date.now());

  useEffect(() => {
    const interval = setInterval(() => {
      const next = Date.parse(expiresAt) - Date.now();
      setRemainingMs(next);
      if (next <= 0) {
        clearInterval(interval);
        onExpired();
      }
    }, 1000);

    return () => clearInterval(interval);
  }, [expiresAt, onExpired]);

  const seconds = Math.max(0, Math.floor(remainingMs / 1000));
  const minutes = Math.floor(seconds / 60);
  const displaySeconds = String(seconds % 60).padStart(2, "0");

  return (
    <span role="timer" aria-live="polite">
      {minutes}:{displaySeconds}
    </span>
  );
}
