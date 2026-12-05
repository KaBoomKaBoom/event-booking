import { useEffect, useState } from "react";
import { useParams } from "react-router-dom";
import { apiClient, ApiError } from "../../api/client";
import type { CreatePromoCodeRequest, EventDetail, PromoCodeResponse, PromoDiscountType } from "../../api/types";
import { EmptyState, ErrorState, Loading } from "../../components/RequestState";
import { useSession } from "../../state/session";
import { formatDate } from "../../utils/formatDate";

// FR-14: organizer promo-code authoring, scoped to one event (POST/GET /api/promo-codes already
// recheck ownership server-side against Catalog - CLAUDE.md "service-level authorization"). The
// frontend also checks ownership before rendering the form (docs/full-functional-test.md minor issue
// #5), instead of letting a non-owner fill out a usable-looking form that only fails on submit.
export function PromoCodesPage() {
  const { eventId } = useParams<{ eventId: string }>();
  const { userId } = useSession();
  const [event, setEvent] = useState<EventDetail | null>(null);
  const [forbidden, setForbidden] = useState(false);
  const [state, setState] = useState<
    { status: "loading" } | { status: "error"; message: string } | { status: "ready"; codes: PromoCodeResponse[] }
  >({ status: "loading" });

  const [code, setCode] = useState("");
  const [discountType, setDiscountType] = useState<PromoDiscountType>("Percentage");
  const [percentageValue, setPercentageValue] = useState("10");
  const [fixedAmountValue, setFixedAmountValue] = useState("5");
  const [fixedAmountCurrency, setFixedAmountCurrency] = useState("EUR");
  const [startsAt, setStartsAt] = useState("");
  const [endsAt, setEndsAt] = useState("");
  const [maxUses, setMaxUses] = useState("100");
  const [creating, setCreating] = useState(false);
  const [createError, setCreateError] = useState<string | null>(null);

  function load() {
    if (!eventId) return;
    setState({ status: "loading" });
    apiClient
      .getRetryable<PromoCodeResponse[]>(`/promo-codes?eventId=${encodeURIComponent(eventId)}`)
      .then((codes) => setState({ status: "ready", codes }))
      .catch((error) => {
        setState({
          status: "error",
          message: error instanceof ApiError ? error.problem.detail || error.problem.title : "Could not load promo codes.",
        });
      });
  }

  useEffect(load, [eventId]);

  useEffect(() => {
    if (!eventId) return;
    apiClient
      .getRetryable<EventDetail>(`/events/${eventId}`)
      .then((detail) => {
        if (detail.ownerId !== userId) {
          setForbidden(true);
          return;
        }
        setEvent(detail);
        if (detail.ticketTypes[0]) setFixedAmountCurrency(detail.ticketTypes[0].currency);
      })
      .catch(() => setEvent(null));
  }, [eventId, userId]);

  async function handleCreate() {
    if (!eventId) return;
    setCreateError(null);
    setCreating(true);
    try {
      const body: CreatePromoCodeRequest = {
        code: code.trim().toUpperCase(),
        discountType,
        percentageValue: discountType === "Percentage" ? Number(percentageValue) : undefined,
        fixedAmountValue: discountType === "FixedAmount" ? Number(fixedAmountValue) : undefined,
        fixedAmountCurrency: discountType === "FixedAmount" ? fixedAmountCurrency : undefined,
        eventId,
        startsAt: new Date(startsAt).toISOString(),
        endsAt: new Date(endsAt).toISOString(),
        maxUses: Number(maxUses),
      };
      await apiClient.post("/promo-codes", body);
      setCode("");
      load();
    } catch (error) {
      setCreateError(error instanceof ApiError ? error.problem.detail || error.problem.title : "Could not create this promo code.");
    } finally {
      setCreating(false);
    }
  }

  if (forbidden) return <ErrorState message="You do not own this event." />;

  return (
    <section aria-labelledby="promo-codes-heading">
      <div className="page-header">
        <h1 id="promo-codes-heading">Promo codes{event ? ` — ${event.title}` : ""}</h1>
      </div>

      <h2 style={{ marginBottom: "var(--space-3)" }}>Create a code</h2>
      <form
        onSubmit={(e) => {
          e.preventDefault();
          handleCreate();
        }}
      >
        <div className="field">
          <label htmlFor="promo-new-code">Code</label>
          <input id="promo-new-code" type="text" required value={code} onChange={(e) => setCode(e.target.value)} placeholder="e.g. SAVE10" />
        </div>
        <div className="field">
          <label htmlFor="promo-discount-type">Discount type</label>
          <select id="promo-discount-type" value={discountType} onChange={(e) => setDiscountType(e.target.value as PromoDiscountType)}>
            <option value="Percentage">Percentage</option>
            <option value="FixedAmount">Fixed amount</option>
          </select>
        </div>
        {discountType === "Percentage" ? (
          <div className="field">
            <label htmlFor="promo-percentage">Percentage off (0-100)</label>
            <input
              id="promo-percentage"
              type="number"
              min={0}
              max={100}
              required
              value={percentageValue}
              onChange={(e) => setPercentageValue(e.target.value)}
            />
          </div>
        ) : (
          <>
            <div className="field">
              <label htmlFor="promo-fixed-amount">Fixed amount off</label>
              <input
                id="promo-fixed-amount"
                type="number"
                min={0}
                step="0.01"
                required
                value={fixedAmountValue}
                onChange={(e) => setFixedAmountValue(e.target.value)}
              />
            </div>
            <div className="field">
              <label htmlFor="promo-fixed-currency">Currency</label>
              <input
                id="promo-fixed-currency"
                type="text"
                required
                value={fixedAmountCurrency}
                onChange={(e) => setFixedAmountCurrency(e.target.value.toUpperCase())}
              />
            </div>
          </>
        )}
        <div className="field">
          <label htmlFor="promo-starts-at">Valid from</label>
          <input id="promo-starts-at" type="datetime-local" required value={startsAt} onChange={(e) => setStartsAt(e.target.value)} />
        </div>
        <div className="field">
          <label htmlFor="promo-ends-at">Valid until</label>
          <input id="promo-ends-at" type="datetime-local" required value={endsAt} onChange={(e) => setEndsAt(e.target.value)} />
        </div>
        <div className="field">
          <label htmlFor="promo-max-uses">Max uses</label>
          <input id="promo-max-uses" type="number" min={1} required value={maxUses} onChange={(e) => setMaxUses(e.target.value)} />
        </div>
        {createError && <ErrorState message={createError} onRetry={handleCreate} />}
        <button type="submit" className="btn btn-primary" disabled={creating}>
          {creating ? "Creating…" : "Create promo code"}
        </button>
      </form>

      <h2 style={{ marginTop: "var(--space-6)", marginBottom: "var(--space-3)" }}>Existing codes</h2>
      {state.status === "loading" && <Loading label="Loading promo codes…" />}
      {state.status === "error" && <ErrorState message={state.message} onRetry={load} />}
      {state.status === "ready" && state.codes.length === 0 && <EmptyState message="No promo codes yet for this event." />}
      {state.status === "ready" && state.codes.length > 0 && (
        <ul className="data-list">
          {state.codes.map((promoCode) => (
            <li key={promoCode.promoCodeId} className="data-row">
              <div>
                <h3>
                  <code>{promoCode.code}</code>
                </h3>
                <p className="meta">
                  {promoCode.discountType === "Percentage"
                    ? `${promoCode.percentageValue}% off`
                    : `${promoCode.fixedAmountValue?.toFixed(2)} ${promoCode.fixedAmountCurrency} off`}
                  {" — "}
                  {formatDate(promoCode.startsAt)} to {formatDate(promoCode.endsAt)}
                  {!promoCode.active && " (inactive)"}
                </p>
              </div>
              <p className="figure">
                {promoCode.consumedUses} / {promoCode.maxUses} used
              </p>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
