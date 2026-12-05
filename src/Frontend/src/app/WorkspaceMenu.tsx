import { useEffect, useRef, useState } from "react";
import { NavLink } from "react-router-dom";
import { useSession } from "../state/session";

type WorkspaceLink = { to: string; label: string };

// Collapses the Organizer/Administrator-only nav links (today up to 4 extra top-level items) into one
// popover so the common 5-link nav never wraps to a second row, per the redesign report's finding #2.
export function WorkspaceMenu() {
  const { role } = useSession();
  const [open, setOpen] = useState(false);
  const containerRef = useRef<HTMLLIElement>(null);

  useEffect(() => {
    if (!open) return;
    function handlePointerDown(event: MouseEvent) {
      if (containerRef.current && !containerRef.current.contains(event.target as Node)) {
        setOpen(false);
      }
    }
    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === "Escape") setOpen(false);
    }
    document.addEventListener("mousedown", handlePointerDown);
    document.addEventListener("keydown", handleKeyDown);
    return () => {
      document.removeEventListener("mousedown", handlePointerDown);
      document.removeEventListener("keydown", handleKeyDown);
    };
  }, [open]);

  const links: WorkspaceLink[] = [];
  if (role === "Organizer") {
    links.push({ to: "/organizer/events", label: "My events" }, { to: "/organizer/festivals", label: "My festivals" });
  }
  if (role === "Organizer" || role === "Administrator") {
    links.push({ to: "/reports", label: "Reports" }, { to: "/organizer/scan", label: "Scan tickets" });
  }
  if (role === "Administrator") {
    links.push({ to: "/admin", label: "Admin" });
  }

  if (links.length === 0) return null;

  return (
    <li className="workspace-menu" ref={containerRef}>
      <button
        type="button"
        className="workspace-menu-trigger"
        aria-haspopup="true"
        aria-expanded={open}
        onClick={() => setOpen((prev) => !prev)}
      >
        Workspace
      </button>
      {open && (
        <ul className="workspace-menu-list" role="menu">
          {links.map((link) => (
            <li key={link.to} role="none">
              <NavLink to={link.to} role="menuitem" onClick={() => setOpen(false)}>
                {link.label}
              </NavLink>
            </li>
          ))}
        </ul>
      )}
    </li>
  );
}
