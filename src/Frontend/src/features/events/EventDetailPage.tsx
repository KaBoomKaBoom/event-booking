import { useEffect, useMemo, useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { apiClient, ApiError } from "../../api/client";
import type { EventDetail, ReserveRequest, ReserveResponse } from "../../api/types";
import { Loading, EmptyState, ErrorState } from "../../components/RequestState";
import { useSession } from "../../state/session";
import { formatDateTime } from "../../utils/formatDate";

// FR-12 (event detail) plus the first two steps of the five-step booking flow
// (05-frontend-specification.md "select tickets, review/quote"): quantities are chosen here and the
// reservation is created directly from this page; Booking's own quote/pay happen once the booking
// exists (there is no pre-reservation price-quote endpoint exposed to the frontend — only an estimate
// computed client-side from each ticket type's listed price, clearly labeled as such).
export function EventDetailPage() {
  const { eventId } = useParams<{ eventId: string }>();
  const navigate = useNavigate();
  const { role } = useSession();
  const [state, setState] = useState<
    { status: "loading" } | { status: "error"; message: string } | { status: "ready"; event: EventDetail }
  >({ status: "loading" });
  const [quantities, setQuantities] = useState<Record<string, number>>({});
  const [promoCode, setPromoCode] = useState("");
  const [reserving, setReserving] = useState(false);
  const [reserveError, setReserveError] = useState<string | null>(null);

  useEffect(() => {
    if (!eventId) return;
    const controller = new AbortController();
    setState({ status: "loading" });
    apiClient
      .getRetryable<EventDetail>(`/events/${eventId}`, { signal: controller.signal })
      .then((event) => setState({ status: "ready", event }))
      .catch((error) => {
        if (error instanceof ApiError) {
          setState({ status: "error", message: error.problem.detail || error.problem.title });
        } else if ((error as Error).name !== "AbortError") {
          setState({ status: "error", message: "Could not load this event." });
        }
      });
    return () => controller.abort();
  }, [eventId]);

  const items = useMemo(
    () => Object.entries(quantities).filter(([, quantity]) => quantity > 0),
    [quantities],
  );

  const estimatedTotal = useMemo(() => {
    if (state.status !== "ready") return null;
    const byId = new Map(state.event.ticketTypes.map((t) => [t.ticketTypeId, t]));
    return items.reduce((sum, [ticketTypeId, quantity]) => sum + (byId.get(ticketTypeId)?.price ?? 0) * quantity, 0);
  }, [items, state]);

  async function handleReserve() {
    if (state.status !== "ready" || items.length === 0) return;
    if (role === "loading" || role === null) {
      navigate("/login", { state: { from: `/events/${eventId}` } });
      return;
    }

    setReserveError(null);
    setReserving(true);
    try {
      const body: ReserveRequest = {
        eventId: state.event.eventId,
        items: items.map(([ticketTypeId, quantity]) => ({ ticketTypeId, quantity })),
        promoCode: promoCode.trim() || undefined,
      };
      const result = await apiClient.post<ReserveResponse>("/bookings", body);
      navigate(`/bookings/${result.bookingId}`);
    } catch (error) {
      setReserveError(
        error instanceof ApiError ? error.problem.detail || error.problem.title : "Could not reserve tickets.",
      );
    } finally {
      setReserving(false);
    }
  }

  if (state.status === "loading") return <Loading label="Loading event…" />;
  if (state.status === "error") return <ErrorState message={state.message} />;

  const { event } = state;
  const currency = event.ticketTypes[0]?.currency;

  return (
    <section aria-labelledby="event-detail-heading">
      <div className="page-header">
        <h1 id="event-detail-heading">{event.title}</h1>
      </div>
      <p className="meta">
        {event.venue}, {event.city} — {formatDateTime(event.startsAt)} to{" "}
        {formatDateTime(event.endsAt)}
      </p>
      <p style={{ marginTop: "var(--space-3)" }}>{event.description}</p>

      <h2 style={{ marginTop: "var(--space-6)" }}>Select tickets</h2>
      {event.ticketTypes.length === 0 ? (
        <EmptyState message="No ticket types are available for this event yet." />
      ) : (
        <ul className="ticket-type-list">
          {event.ticketTypes.map((ticketType) => (
            <li key={ticketType.ticketTypeId}>
              <div className="field">
                <label htmlFor={`qty-${ticketType.ticketTypeId}`}>
                  {ticketType.name} — {ticketType.price.toFixed(2)} {ticketType.currency}
                </label>
                <input
                  id={`qty-${ticketType.ticketTypeId}`}
                  type="number"
                  inputMode="numeric"
                  min={0}
                  max={6}
                  value={quantities[ticketType.ticketTypeId] ?? 0}
                  onChange={(e) =>
                    setQuantities((prev) => ({
                      ...prev,
                      [ticketType.ticketTypeId]: Math.max(0, Math.min(6, Number(e.target.value) || 0)),
                    }))
                  }
                />
              </div>
            </li>
          ))}
        </ul>
      )}

      {items.length > 0 && (
        <>
          <p aria-live="polite" className="num" style={{ marginBottom: "var(--space-4)" }}>
            Estimated total: {estimatedTotal?.toFixed(2)} {currency} (final price confirmed at payment)
          </p>
          <div className="field">
            <label htmlFor="promo-code">Promo code (optional)</label>
            <input
              id="promo-code"
              type="text"
              value={promoCode}
              onChange={(e) => setPromoCode(e.target.value)}
              placeholder="e.g. SAVE10"
            />
          </div>
        </>
      )}

      {reserveError && <ErrorState message={reserveError} onRetry={handleReserve} />}

      <button type="button" className="btn btn-primary" disabled={items.length === 0 || reserving} onClick={handleReserve}>
        {reserving ? "Reserving…" : "Reserve tickets"}
      </button>
    </section>
  );
}
