import { BrowserRouter, Link, Route, Routes } from "react-router-dom";
import { SessionProvider } from "../state/session";
import { LoginPage } from "../features/auth/LoginPage";
import { RegisterPage } from "../features/auth/RegisterPage";
import { EventsListPage } from "../features/events/EventsListPage";
import { EventDetailPage } from "../features/events/EventDetailPage";
import { BookingsPage } from "../features/bookings/BookingsPage";
import { BookingDetailPage } from "../features/bookings/BookingDetailPage";
import { TicketsPage } from "../features/tickets/TicketsPage";
import { ReportsPage } from "../features/reports/ReportsPage";
import { AdminPage } from "../features/admin/AdminPage";
import { RouteGuard } from "./RouteGuard";
import { NavSession } from "./NavSession";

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
                <Link to="/bookings">My bookings</Link>
              </li>
              <li>
                <Link to="/tickets">My tickets</Link>
              </li>
            </ul>
            <NavSession />
          </nav>
        </header>
        <main>
          <Routes>
            <Route path="/" element={<EventsListPage />} />
            <Route path="/events/:eventId" element={<EventDetailPage />} />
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
          </Routes>
        </main>
      </BrowserRouter>
    </SessionProvider>
  );
}
