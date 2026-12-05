// Shared API model types, mirroring the actual JSON shapes returned by the Gateway-proxied services
// (ASP.NET Core's default camelCase System.Text.Json naming). These are DTO shapes only; the frontend
// never receives or infers persistence-model fields.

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

export type ClientRole = "Attendee" | "Organizer" | "Administrator";

export interface LoginResponse {
  userId: string;
  role: ClientRole;
}

export interface RegisterResponse {
  userId: string;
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
  eventId: string;
  title: string;
  venue: string;
  city: string;
  category: string;
  startsAt: string;
  endsAt: string;
  minPrice: number | null;
  maxPrice: number | null;
  currency: string | null;
}

export interface TicketTypeSummary {
  ticketTypeId: string;
  name: string;
  price: number;
  currency: string;
  quantity: number;
  salesStart: string;
  salesEnd: string;
}

export interface EventDetail {
  eventId: string;
  ownerId: string;
  status: string;
  title: string;
  description: string;
  venue: string;
  startsAt: string;
  endsAt: string;
  category: string;
  city: string;
  admissionMode: string;
  ticketTypes: TicketTypeSummary[];
}

export interface ReserveItem {
  ticketTypeId: string;
  quantity: number;
}

export interface ReserveRequest {
  eventId: string;
  items: ReserveItem[];
  promoCode?: string;
}

export interface ReserveResponse {
  bookingId: string;
  status: BookingStatus;
  /** Server-authoritative reservation expiry; the client never extends it locally. */
  expiresAt: string;
}

export interface PayResponse {
  bookingId: string;
  status: BookingStatus;
  failureReasonCode: string | null;
}

export interface BookingSummary {
  bookingId: string;
  eventId: string;
  eventTitle: string | null;
  status: BookingStatus;
  total: number | null;
  currency: string | null;
  /** Server-authoritative reservation expiry; the client never extends it locally. */
  expiresAt: string;
}

export interface TicketSummary {
  ticketId: string;
  ticketTypeId: string;
  /** Opaque code also used as the accessible non-QR fallback display string. */
  qrCode: string;
  status: "Issued" | "Used";
}

export interface BookingDetail {
  bookingId: string;
  eventId: string;
  status: BookingStatus;
  paymentStatus: string;
  total: number | null;
  currency: string | null;
  expiresAt: string;
  tickets: TicketSummary[];
}

export interface CancelRequest {
  reason: string;
}

export interface CancelResponse {
  bookingId: string;
  status: BookingStatus;
}

export interface ScanResponse {
  ticketId: string;
  bookingId: string;
  status: string;
}

export interface PaymentMethod {
  family: string;
  displayName: string;
}

export interface PreferencesResponse {
  userId: string;
  emailAddress: string;
  phoneNumber: string | null;
  emailEnabled: boolean;
  smsEnabled: boolean;
  pushEnabled: boolean;
}

export interface UpdatePreferencesRequest {
  smsEnabled: boolean;
  pushEnabled: boolean;
  phoneNumber?: string | null;
}

export type PromoDiscountType = "Percentage" | "FixedAmount";

export interface CreatePromoCodeRequest {
  code: string;
  discountType: PromoDiscountType;
  percentageValue?: number | null;
  fixedAmountValue?: number | null;
  fixedAmountCurrency?: string | null;
  eventId?: string | null;
  startsAt: string;
  endsAt: string;
  maxUses: number;
}

export interface PromoCodeIdResponse {
  promoCodeId: string;
}

export interface PromoCodeResponse {
  promoCodeId: string;
  code: string;
  discountType: PromoDiscountType;
  percentageValue: number | null;
  fixedAmountValue: number | null;
  fixedAmountCurrency: string | null;
  eventId: string | null;
  startsAt: string;
  endsAt: string;
  active: boolean;
  maxUses: number;
  consumedUses: number;
}

export type EventStatus = "Draft" | "Published" | "Cancelled";

export interface MyEventSummary {
  eventId: string;
  title: string;
  status: EventStatus;
  venue: string;
  city: string;
  startsAt: string;
  endsAt: string;
}

export interface TicketTypeRequest {
  name: string;
  price: number;
  currency: string;
  quantity: number;
  salesStart: string;
  salesEnd: string;
}

export interface CreateEventRequest {
  title: string;
  description: string;
  venue: string;
  startsAt: string;
  endsAt: string;
  category: string;
  city: string;
  admissionMode: "GeneralAdmission" | "NumberedSeats";
  ticketTypes: TicketTypeRequest[];
}

export interface UpdateEventRequest {
  title: string;
  description: string;
  venue: string;
  startsAt: string;
  endsAt: string;
  category: string;
  city: string;
}

export interface EventIdResponse {
  eventId: string;
}

export interface FestivalSummary {
  festivalId: string;
  title: string;
  status: EventStatus;
  startsAt: string;
  endsAt: string;
  minPrice: number | null;
  maxPrice: number | null;
  currency: string | null;
  eventCount: number;
}

export interface FestivalEventSummary {
  eventId: string;
  title: string;
  venue: string;
  city: string;
  status: EventStatus;
  startsAt: string;
  endsAt: string;
  minPrice: number | null;
  maxPrice: number | null;
  currency: string | null;
}

export interface FestivalDetail {
  festivalId: string;
  ownerId: string;
  title: string;
  status: EventStatus;
  startsAt: string;
  endsAt: string;
  minPrice: number | null;
  maxPrice: number | null;
  currency: string | null;
  events: FestivalEventSummary[];
}

export interface CreateFestivalRequest {
  title: string;
}

export interface FestivalIdResponse {
  festivalId: string;
}

export interface AddEventToFestivalRequest {
  eventId: string;
}

export interface NotificationSummary {
  notificationId: string;
  subject: string;
  body: string;
  isRead: boolean;
  deliveredAt: string;
}

export interface UnreadCountResponse {
  unreadCount: number;
}

export interface UserSearchResult {
  userId: string;
  email: string;
  displayName: string;
  role: ClientRole;
  organizerApproved: boolean;
}
