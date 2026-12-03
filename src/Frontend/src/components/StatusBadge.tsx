// Shared status-to-color mapping so "green means issued/published/approved", "amber means pending",
// and "red means cancelled" stay consistent everywhere a booking/ticket/event/user status appears.
const BADGE_TONE: Record<string, "success" | "pending" | "danger" | "neutral"> = {
  Reserved: "pending",
  Paid: "pending",
  Issued: "success",
  Used: "success",
  Published: "success",
  Approved: "success",
  Draft: "neutral",
  Expired: "neutral",
  Refunded: "neutral",
  Pending: "pending",
  Cancelled: "danger",
  Failed: "danger",
};

export function StatusBadge({ status }: { status: string }) {
  const tone = BADGE_TONE[status] ?? "neutral";
  return <span className={`badge badge-${tone}`}>{status}</span>;
}
