import { BrowserRouter, Link, Route, Routes } from "react-router-dom";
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
import { NotFoundPage } from "./NotFoundPage";
import { useSession } from "../state/session";

// Role-conditional nav links. Presentation only - RouteGuard and the services remain the real
// authorization boundary; this just avoids showing a link to a page the role can't use.
function RoleNavLinks() {
  const { role } = useSession();

  return (
    <>
      {role === "Organizer" && (
        <>
          <li>
            <Link to="/organizer/events">My events</Link>
          </li>
          <li>
            <Link to="/organizer/festivals">My festivals</Link>
          </li>
        </>
      )}
      {(role === "Organizer" || role === "Administrator") && (
        <>
          <li>
            <Link to="/reports">Reports</Link>
          </li>
          <li>
            <Link to="/organizer/scan">Scan tickets</Link>
          </li>
        </>
      )}
      {role === "Administrator" && (
        <li>
          <Link to="/admin">Admin</Link>
        </li>
      )}
    </>
  );
}

// Root bootstrap/router. Public routes browse/search events; auth routes register/login/refresh;
// attendee/organizer/administrator routes are guarded client-side for UI shaping only
// (docs/implementation/05-frontend-specification.md "Routes and workflows").
export function App() {
  return (
    <SessionProvider>
      <BrowserRouter>
        <header className="app-header">
          <nav className="app-nav" aria-label="Primary">
            <Link to="/" className="brand">
              Box Office
            </Link>
            <ul className="nav-links">
              <li>
                <Link to="/">Events</Link>
              </li>
              <li>
                <Link to="/festivals">Festivals</Link>
              </li>
              <li>
                <Link to="/bookings">My bookings</Link>
              </li>
              <li>
                <Link to="/tickets">My tickets</Link>
              </li>
              <li>
                <Link to="/settings">Settings</Link>
              </li>
              <RoleNavLinks />
            </ul>
            <NavSession />
          </nav>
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
