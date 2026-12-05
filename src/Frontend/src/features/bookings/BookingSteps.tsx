import type { BookingStatus } from "../../api/types";

const STEPS = ["Reserved", "Paid", "Issued"] as const;

// Pure presentation: maps a booking's current status to a position in the Reserve -> Pay -> Issued
// flow. Expired/Cancelled/Refunded render no steps (they're terminal/off-path, shown via ErrorState
// instead) - redesign report finding #5, "no sense of progress".
function stepIndex(status: BookingStatus): number | null {
  switch (status) {
    case "Reserved":
      return 0;
    case "Paid":
      return 1;
    case "Issued":
    case "Used":
      return 2;
    default:
      return null;
  }
}

export function BookingSteps({ status }: { status: BookingStatus }) {
  const current = stepIndex(status);
  if (current === null) return null;

  return (
    <ol className="booking-steps" aria-label="Booking progress">
      {STEPS.map((label, index) => (
        <li key={label} className={index < current ? "done" : index === current ? "current" : undefined} aria-current={index === current ? "step" : undefined}>
          {label}
        </li>
      ))}
    </ol>
  );
}
