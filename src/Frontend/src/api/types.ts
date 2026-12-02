// Shared API model types. Mirrors the RFC 7807-style problem response and conventions defined in
// docs/implementation/03-solution-structure-and-conventions.md and 06-api-gateway-specification.md.
// These are DTO shapes only; the frontend never receives or infers persistence-model fields.

export interface ProblemResponse {
  type: string;
  title: string;
  status: number;
  code: string;
  detail: string;
  traceId: string;
  correlationId: string;
}

export interface PagedResult<TItem> {
  items: TItem[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface Money {
  amount: number;
  currency: string;
}

// Booking status mirrors docs/implementation/08-booking-service.md FR-15 state machine.
export type BookingStatus =
  | "Reserved"
  | "Paid"
  | "Issued"
  | "Used"
  | "Expired"
  | "Cancelled"
  | "Refunded";

export interface EventSummary {
  id: string;
  title: string;
  category: string;
  city: string;
  startsAt: string;
  endsAt: string;
}

export interface TicketTypeSummary {
  id: string;
  name: string;
  price: Money;
  availableQuantity: number | null;
}

export interface EventDetail extends EventSummary {
  description: string;
  venue: string;
  ticketTypes: TicketTypeSummary[];
}

export interface BookingSummary {
  id: string;
  eventId: string;
  status: BookingStatus;
  /** Server-authoritative reservation expiry; the client never extends it locally. */
  expiresAt: string | null;
  total: Money;
}

export interface TicketSummary {
  id: string;
  bookingId: string;
  ticketTypeId: string;
  qrCode: string;
  /** Non-QR fallback for accessible display and manual verification. */
  fallbackCode: string;
  status: "Issued" | "Used";
}
