import { useEffect, useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { apiClient, ApiError } from "../../api/client";
import type { CreateEventRequest, EventDetail, EventIdResponse, TicketTypeRequest } from "../../api/types";
import { ErrorState, Loading } from "../../components/RequestState";
import { useSession } from "../../state/session";

const emptyTicketType: TicketTypeRequest = {
  name: "",
  price: 0,
  currency: "USD",
  quantity: 1,
  salesStart: "",
  salesEnd: "",
};

// FR-09: one form for both creating and editing an organizer's own event. Ticket types can only be
// set at creation - UpdateEventRequest (the real PUT contract) has no ticketTypes field, so the edit
// path shows the existing ticket types read-only rather than implying they can be changed here.
export function EventFormPage() {
  const { eventId } = useParams<{ eventId: string }>();
  const isEdit = Boolean(eventId);
  const navigate = useNavigate();
  const { userId } = useSession();

  const [loading, setLoading] = useState(isEdit);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [forbidden, setForbidden] = useState(false);
  const [existingTicketTypes, setExistingTicketTypes] = useState<EventDetail["ticketTypes"]>([]);

  const [title, setTitle] = useState("");
  const [description, setDescription] = useState("");
  const [venue, setVenue] = useState("");
  const [startsAt, setStartsAt] = useState("");
  const [endsAt, setEndsAt] = useState("");
  const [category, setCategory] = useState("");
  const [city, setCity] = useState("");
  // Numbered-seat admission is not offered in this form - see the comment near the removed selector
  // below. The backend still requires the field, so it's always sent as GeneralAdmission.
  const admissionMode: CreateEventRequest["admissionMode"] = "GeneralAdmission";
  const [ticketTypes, setTicketTypes] = useState<TicketTypeRequest[]>([{ ...emptyTicketType }]);

  const [submitting, setSubmitting] = useState(false);
  const [submitError, setSubmitError] = useState<string | null>(null);

  useEffect(() => {
    if (!isEdit || !eventId) return;
    apiClient
      .get<EventDetail>(`/events/${eventId}`)
      .then((event) => {
        // docs/full-functional-test.md minor issue #5: check ownership before rendering an editable
        // form - the server still re-checks on submit, but a non-owner should see a forbidden state
        // immediately instead of a usable-looking form that only fails at the end.
        if (event.ownerId !== userId) {
          setForbidden(true);
          return;
        }
        setTitle(event.title);
        setDescription(event.description);
        setVenue(event.venue);
        setStartsAt(toLocalInput(event.startsAt));
        setEndsAt(toLocalInput(event.endsAt));
        setCategory(event.category);
        setCity(event.city);
        setExistingTicketTypes(event.ticketTypes);
      })
      .catch((error) => setLoadError(error instanceof ApiError ? error.problem.detail || error.problem.title : "Could not load this event."))
      .finally(() => setLoading(false));
  }, [isEdit, eventId]);

  function updateTicketType(index: number, patch: Partial<TicketTypeRequest>) {
    setTicketTypes((prev) => prev.map((t, i) => (i === index ? { ...t, ...patch } : t)));
  }

  async function handleSubmit(formEvent: React.FormEvent) {
    formEvent.preventDefault();
    setSubmitError(null);
    setSubmitting(true);
    try {
      if (isEdit && eventId) {
        await apiClient.put<void>(`/events/${eventId}`, {
          title,
          description,
          venue,
          startsAt: new Date(startsAt).toISOString(),
          endsAt: new Date(endsAt).toISOString(),
          category,
          city,
        });
      } else {
        const result = await apiClient.post<EventIdResponse>("/events", {
          title,
          description,
          venue,
          startsAt: new Date(startsAt).toISOString(),
          endsAt: new Date(endsAt).toISOString(),
          category,
          city,
          admissionMode,
          ticketTypes: ticketTypes.map((t) => ({
            ...t,
            salesStart: new Date(t.salesStart).toISOString(),
            salesEnd: new Date(t.salesEnd).toISOString(),
          })),
        } satisfies CreateEventRequest);
        navigate(`/organizer/events/${result.eventId}/edit`, { replace: true });
        return;
      }
      navigate("/organizer/events");
    } catch (error) {
      setSubmitError(error instanceof ApiError ? error.problem.detail || error.problem.title : "Could not save this event.");
    } finally {
      setSubmitting(false);
    }
  }

  if (loading) return <Loading label="Loading event…" />;
  if (loadError) return <ErrorState message={loadError} />;
  if (forbidden) return <ErrorState message="You do not own this event." />;

  return (
    <section aria-labelledby="event-form-heading">
      <div className="page-header">
        <h1 id="event-form-heading">{isEdit ? "Edit event" : "Create event"}</h1>
      </div>
      <form onSubmit={handleSubmit}>
        <div className="field">
          <label htmlFor="title">Title</label>
          <input id="title" type="text" value={title} onChange={(e) => setTitle(e.target.value)} required />
        </div>
        <div className="field">
          <label htmlFor="description">Description</label>
          <input id="description" type="text" value={description} onChange={(e) => setDescription(e.target.value)} required />
        </div>
        <div className="field">
          <label htmlFor="venue">Venue</label>
          <input id="venue" type="text" value={venue} onChange={(e) => setVenue(e.target.value)} required />
        </div>
        <div className="field-grid">
          <div className="field">
            <label htmlFor="city">City</label>
            <input id="city" type="text" value={city} onChange={(e) => setCity(e.target.value)} required />
          </div>
          <div className="field">
            <label htmlFor="category">Category</label>
            <input id="category" type="text" value={category} onChange={(e) => setCategory(e.target.value)} required />
          </div>
          <div className="field">
            <label htmlFor="startsAt">Starts at</label>
            <input id="startsAt" type="datetime-local" value={startsAt} onChange={(e) => setStartsAt(e.target.value)} required />
          </div>
          <div className="field">
            <label htmlFor="endsAt">Ends at</label>
            <input id="endsAt" type="datetime-local" value={endsAt} onChange={(e) => setEndsAt(e.target.value)} required />
          </div>
        </div>

        {!isEdit && (
          <>
            {/*
              Numbered-seat admission is not offered: Booking (the authoritative inventory owner)
              only implements general-admission quantities, and the backend now rejects
              NumberedSeats at creation (CreateEventHandler) rather than silently accepting a mode
              it can't actually enforce. admissionMode stays fixed at "GeneralAdmission".
            */}
            <h2>Ticket types</h2>
            {ticketTypes.map((ticketType, index) => (
              <fieldset key={index} className="field" style={{ border: "1px solid var(--stub)", borderRadius: "var(--radius-sm)", padding: "var(--space-3)" }}>
                <legend>Ticket type {index + 1}</legend>
                <div className="field">
                  <label htmlFor={`tt-name-${index}`}>Name</label>
                  <input id={`tt-name-${index}`} type="text" value={ticketType.name} onChange={(e) => updateTicketType(index, { name: e.target.value })} required />
                </div>
                <div className="field-grid">
                  <div className="field">
                    <label htmlFor={`tt-price-${index}`}>Price</label>
                    <input
                      id={`tt-price-${index}`}
                      type="number"
                      min={0}
                      step="0.01"
                      value={ticketType.price}
                      onChange={(e) => updateTicketType(index, { price: Number(e.target.value) })}
                      required
                    />
                  </div>
                  <div className="field">
                    <label htmlFor={`tt-quantity-${index}`}>Quantity</label>
                    <input
                      id={`tt-quantity-${index}`}
                      type="number"
                      min={1}
                      value={ticketType.quantity}
                      onChange={(e) => updateTicketType(index, { quantity: Number(e.target.value) })}
                      required
                    />
                  </div>
                  <div className="field">
                    <label htmlFor={`tt-sales-start-${index}`}>Sales start</label>
                    <input
                      id={`tt-sales-start-${index}`}
                      type="datetime-local"
                      value={ticketType.salesStart}
                      onChange={(e) => updateTicketType(index, { salesStart: e.target.value })}
                      required
                    />
                  </div>
                  <div className="field">
                    <label htmlFor={`tt-sales-end-${index}`}>Sales end</label>
                    <input
                      id={`tt-sales-end-${index}`}
                      type="datetime-local"
                      value={ticketType.salesEnd}
                      onChange={(e) => updateTicketType(index, { salesEnd: e.target.value })}
                      required
                    />
                  </div>
                </div>
                {ticketTypes.length > 1 && (
                  <button type="button" className="btn btn-link" onClick={() => setTicketTypes((prev) => prev.filter((_, i) => i !== index))}>
                    Remove this ticket type
                  </button>
                )}
              </fieldset>
            ))}
            <button type="button" className="btn btn-secondary" onClick={() => setTicketTypes((prev) => [...prev, { ...emptyTicketType }])}>
              Add another ticket type
            </button>
          </>
        )}

        {isEdit && existingTicketTypes.length > 0 && (
          <>
            <h2>Ticket types (fixed at creation)</h2>
            <ul className="data-list">
              {existingTicketTypes.map((t) => (
                <li key={t.ticketTypeId} className="data-row">
                  <span>{t.name}</span>
                  <span className="figure">
                    {t.quantity} at {t.price.toFixed(2)} {t.currency}
                  </span>
                </li>
              ))}
            </ul>
          </>
        )}

        {submitError && <ErrorState message={submitError} />}

        <div className="page-header-actions" style={{ marginTop: "var(--space-5)" }}>
          <button type="submit" className="btn btn-primary" disabled={submitting}>
            {submitting ? "Saving…" : isEdit ? "Save changes" : "Create event"}
          </button>
        </div>
      </form>
    </section>
  );
}

function toLocalInput(iso: string): string {
  const date = new Date(iso);
  const pad = (n: number) => String(n).padStart(2, "0");
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
}
