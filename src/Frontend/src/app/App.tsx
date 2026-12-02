import { BrowserRouter, Link, Route, Routes } from "react-router-dom";
import { SessionProvider } from "../state/session";
import { LoginPage } from "../features/auth/LoginPage";
import { EventsListPage } from "../features/events/EventsListPage";
import { EventDetailPage } from "../features/events/EventDetailPage";
import { BookingsPage } from "../features/bookings/BookingsPage";
import { TicketsPage } from "../features/tickets/TicketsPage";
import { ReportsPage } from "../features/reports/ReportsPage";
import { AdminPage } from "../features/admin/AdminPage";
import { RouteGuard } from "./RouteGuard";

// Root bootstrap/router. Public routes browse/search events; auth routes register/login/refresh;
// attendee/organizer/administrator routes are guarded client-side for UI shaping only
// (docs/implementation/05-frontend-specification.md "Routes and workflows").
export function App() {
  return (
    <SessionProvider>
      <BrowserRouter>
        <nav aria-label="Primary">
          <Link to="/">Events</Link> | <Link to="/login">Log in</Link> |{" "}
          <Link to="/bookings">My bookings</Link> | <Link to="/tickets">My tickets</Link>
        </nav>
        <main>
          <Routes>
            <Route path="/" element={<EventsListPage />} />
            <Route path="/events/:eventId" element={<EventDetailPage />} />
            <Route path="/login" element={<LoginPage />} />
            <Route
              path="/bookings"
              element={
                <RouteGuard allow={["Attendee"]}>
                  <BookingsPage />
                </RouteGuard>
              }
            />
            <Route
              path="/tickets"
              element={
                <RouteGuard allow={["Attendee"]}>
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
