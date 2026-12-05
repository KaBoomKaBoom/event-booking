import { useState } from "react";
import { BrowserRouter, Link, NavLink, Route, Routes } from "react-router-dom";
import { SessionProvider } from "../state/session";
import { LoginPage } from "../features/auth/LoginPage";
import { RegisterPage } from "../features/auth/RegisterPage";
import { EventsListPage } from "../features/events/EventsListPage";
import { EventDetailPage } from "../features/events/EventDetailPage";
import { FestivalsListPage } from "../features/festivals/FestivalsListPage";
import { FestivalDetailPage } from "../features/festivals/FestivalDetailPage";
import { BookingsPage } from "../features/bookings/BookingsPage";
import { BookingDetailPage } from "../features/bookings/BookingDetailPage";
import { TicketsPage } from "../features/tickets/TicketsPage";
import { ReportsPage } from "../features/reports/ReportsPage";
import { AdminPage } from "../features/admin/AdminPage";
import { OrganizerEventsPage } from "../features/organizer/OrganizerEventsPage";
import { OrganizerFestivalsPage } from "../features/organizer/OrganizerFestivalsPage";
import { EventFormPage } from "../features/organizer/EventFormPage";
import { TicketScanPage } from "../features/organizer/TicketScanPage";
import { PromoCodesPage } from "../features/organizer/PromoCodesPage";
import { PreferencesPage } from "../features/settings/PreferencesPage";
import { NotificationsPage } from "../features/notifications/NotificationsPage";
import { RouteGuard } from "./RouteGuard";
import { NavSession } from "./NavSession";
import { WorkspaceMenu } from "./WorkspaceMenu";
import { useUnreadNotificationCount } from "./useUnreadNotifications";
import { NotFoundPage } from "./NotFoundPage";
import { useSession } from "../state/session";

function navLinkClassName({ isActive }: { isActive: boolean }) {
  return isActive ? "active" : undefined;
}

// Lives in the common nav-links list (not the session area) so it gets the same current-page/hover
// treatment as Events/Festivals/etc, instead of a stray unscoped `a` link - and is only shown once a
// session exists, since there is nothing to read out while logged out.
function NotificationsNavLink() {
  const { role } = useSession();
  const unreadCount = useUnreadNotificationCount();
  if (role === "loading" || role === null) return null;
  return (
    <li>
      <NavLink to="/notifications" className={navLinkClassName} aria-label={unreadCount > 0 ? `${unreadCount} unread notifications` : "Notifications"}>
        Notifications{unreadCount > 0 && <span className="badge-count">{unreadCount}</span>}
      </NavLink>
    </li>
  );
}

// Root bootstrap/router. Public routes browse/search events; auth routes register/login/refresh;
// attendee/organizer/administrator routes are guarded client-side for UI shaping only
// (docs/implementation/05-frontend-specification.md "Routes and workflows").
function AppNav() {
  const [menuOpen, setMenuOpen] = useState(false);

  return (
    <nav className="app-nav" aria-label="Primary">
      <Link to="/" className="brand">
        Box Office
      </Link>
      <button
        type="button"
        className="nav-toggle"
        aria-expanded={menuOpen}
        aria-controls="primary-nav-links"
        onClick={() => setMenuOpen((prev) => !prev)}
      >
        Menu
      </button>
      <ul id="primary-nav-links" className={`nav-links${menuOpen ? " open" : ""}`}>
        <li>
          <NavLink to="/" end className={navLinkClassName} onClick={() => setMenuOpen(false)}>
            Events
          </NavLink>
        </li>
        <li>
          <NavLink to="/festivals" className={navLinkClassName} onClick={() => setMenuOpen(false)}>
            Festivals
          </NavLink>
        </li>
        <li>
          <NavLink to="/bookings" className={navLinkClassName} onClick={() => setMenuOpen(false)}>
            My bookings
          </NavLink>
        </li>
        <li>
          <NavLink to="/tickets" className={navLinkClassName} onClick={() => setMenuOpen(false)}>
            My tickets
          </NavLink>
        </li>
        <li>
          <NavLink to="/settings" className={navLinkClassName} onClick={() => setMenuOpen(false)}>
            Settings
          </NavLink>
        </li>
        <NotificationsNavLink />
        <WorkspaceMenu />
      </ul>
      <NavSession />
    </nav>
  );
}

export function App() {
  return (
    <SessionProvider>
      <BrowserRouter>
        <header className="app-header">
          <AppNav />
        </header>
        <main>
          <Routes>
            <Route path="/" element={<EventsListPage />} />
            <Route path="/events/:eventId" element={<EventDetailPage />} />
            <Route path="/festivals" element={<FestivalsListPage />} />
            <Route path="/festivals/:festivalId" element={<FestivalDetailPage />} />
            <Route path="/login" element={<LoginPage />} />
            <Route path="/register" element={<RegisterPage />} />
            <Route
              path="/bookings"
              element={
                <RouteGuard allow={["Attendee", "Organizer", "Administrator"]}>
                  <BookingsPage />
                </RouteGuard>
              }
            />
            <Route
              path="/bookings/:bookingId"
              element={
                <RouteGuard allow={["Attendee", "Organizer", "Administrator"]}>
                  <BookingDetailPage />
                </RouteGuard>
              }
            />
            <Route
              path="/tickets"
              element={
                <RouteGuard allow={["Attendee", "Organizer", "Administrator"]}>
                  <TicketsPage />
                </RouteGuard>
              }
            />
            <Route
              path="/organizer/events"
              element={
                <RouteGuard allow={["Organizer"]}>
                  <OrganizerEventsPage />
                </RouteGuard>
              }
            />
            <Route
              path="/organizer/events/new"
              element={
                <RouteGuard allow={["Organizer"]}>
                  <EventFormPage />
                </RouteGuard>
              }
            />
            <Route
              path="/organizer/events/:eventId/edit"
              element={
                <RouteGuard allow={["Organizer"]}>
                  <EventFormPage />
                </RouteGuard>
              }
            />
            <Route
              path="/organizer/festivals"
              element={
                <RouteGuard allow={["Organizer"]}>
                  <OrganizerFestivalsPage />
                </RouteGuard>
              }
            />
            <Route
              path="/settings"
              element={
                <RouteGuard allow={["Attendee", "Organizer", "Administrator"]}>
                  <PreferencesPage />
                </RouteGuard>
              }
            />
            <Route
              path="/notifications"
              element={
                <RouteGuard allow={["Attendee", "Organizer", "Administrator"]}>
                  <NotificationsPage />
                </RouteGuard>
              }
            />
            <Route
              path="/organizer/scan"
              element={
                <RouteGuard allow={["Organizer", "Administrator"]}>
                  <TicketScanPage />
                </RouteGuard>
              }
            />
            <Route
              path="/organizer/events/:eventId/promo-codes"
              element={
                <RouteGuard allow={["Organizer", "Administrator"]}>
                  <PromoCodesPage />
                </RouteGuard>
              }
            />
            <Route
              path="/reports"
              element={
                <RouteGuard allow={["Organizer", "Administrator"]}>
                  <ReportsPage />
                </RouteGuard>
              }
            />
            <Route
              path="/admin"
              element={
                <RouteGuard allow={["Administrator"]}>
                  <AdminPage />
                </RouteGuard>
              }
            />
            <Route path="*" element={<NotFoundPage />} />
          </Routes>
        </main>
      </BrowserRouter>
    </SessionProvider>
  );
}
