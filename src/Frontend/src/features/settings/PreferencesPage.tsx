import { useEffect, useState } from "react";
import { apiClient, ApiError } from "../../api/client";
import type { PreferencesResponse, UpdatePreferencesRequest } from "../../api/types";
import { ErrorState, Loading, SuccessPanel } from "../../components/RequestState";

// FR-19/FR-20: notification channel preferences, any authenticated user. Email is mandatory
// (CLAUDE.md "Email is mandatory; SMS and push are simulated optional channels") - EmailAddress and
// EmailEnabled are read-only here since UpdatePreferencesRequest has no fields for them.
export function PreferencesPage() {
  const [state, setState] = useState<
    { status: "loading" } | { status: "error"; message: string } | { status: "ready"; preferences: PreferencesResponse }
  >({ status: "loading" });
  const [smsEnabled, setSmsEnabled] = useState(false);
  const [pushEnabled, setPushEnabled] = useState(false);
  const [phoneNumber, setPhoneNumber] = useState("");
  const [saving, setSaving] = useState(false);
  const [saveError, setSaveError] = useState<string | null>(null);
  const [saved, setSaved] = useState(false);

  function load() {
    setState({ status: "loading" });
    apiClient
      .get<PreferencesResponse>("/notifications/preferences")
      .then((preferences) => {
        setState({ status: "ready", preferences });
        setSmsEnabled(preferences.smsEnabled);
        setPushEnabled(preferences.pushEnabled);
        setPhoneNumber(preferences.phoneNumber ?? "");
      })
      .catch((error) => {
        setState({
          status: "error",
          message: error instanceof ApiError ? error.problem.detail || error.problem.title : "Could not load your preferences.",
        });
      });
  }

  useEffect(load, []);

  async function handleSave() {
    setSaveError(null);
    setSaved(false);
    if (smsEnabled && phoneNumber.trim().length === 0) {
      setSaveError("A phone number is required to enable SMS notifications.");
      return;
    }
    setSaving(true);
    try {
      const body: UpdatePreferencesRequest = { smsEnabled, pushEnabled, phoneNumber: phoneNumber.trim() || undefined };
      const preferences = await apiClient.put<PreferencesResponse>("/notifications/preferences", body);
      setState({ status: "ready", preferences });
      setSaved(true);
    } catch (error) {
      setSaveError(error instanceof ApiError ? error.problem.detail || error.problem.title : "Could not save your preferences.");
    } finally {
      setSaving(false);
    }
  }

  if (state.status === "loading") return <Loading label="Loading your preferences…" />;
  if (state.status === "error") return <ErrorState message={state.message} onRetry={load} />;

  return (
    <section aria-labelledby="preferences-heading">
      <div className="page-header">
        <h1 id="preferences-heading">Notification preferences</h1>
      </div>

      <div className="field">
        <label htmlFor="pref-email">Email</label>
        <input id="pref-email" type="email" value={state.preferences.emailAddress} disabled />
        <p className="hint">Email notifications are always on and can't be changed here.</p>
      </div>

      <div className="field">
        <label htmlFor="pref-sms">
          <input
            id="pref-sms"
            type="checkbox"
            checked={smsEnabled}
            onChange={(e) => setSmsEnabled(e.target.checked)}
            style={{ width: "auto", marginRight: "var(--space-2)" }}
          />
          SMS notifications (simulated)
        </label>
      </div>

      <div className="field">
        <label htmlFor="pref-phone">Phone number</label>
        <input
          id="pref-phone"
          type="tel"
          value={phoneNumber}
          onChange={(e) => setPhoneNumber(e.target.value)}
          placeholder="Required if SMS is enabled"
        />
      </div>

      <div className="field">
        <label htmlFor="pref-push">
          <input
            id="pref-push"
            type="checkbox"
            checked={pushEnabled}
            onChange={(e) => setPushEnabled(e.target.checked)}
            style={{ width: "auto", marginRight: "var(--space-2)" }}
          />
          Push notifications (simulated)
        </label>
      </div>

      {saveError && <ErrorState message={saveError} onRetry={handleSave} />}
      {saved && <SuccessPanel>Preferences saved.</SuccessPanel>}

      <button type="button" className="btn btn-primary" disabled={saving} onClick={handleSave}>
        {saving ? "Saving…" : "Save preferences"}
      </button>
    </section>
  );
}
