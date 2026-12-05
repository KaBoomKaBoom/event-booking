import { useEffect, useRef, useState, type ReactNode } from "react";

// Generic per-row overflow menu (same popover pattern as app/WorkspaceMenu.tsx, but accepting
// arbitrary children instead of just nav links) - used to collapse secondary row actions
// (redesign report finding #10: "up to four actions of mixed styles").
export function RowMenu({ label, children }: { label: string; children: ReactNode }) {
  const [open, setOpen] = useState(false);
  const containerRef = useRef<HTMLDivElement>(null);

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

  return (
    <div className="workspace-menu" ref={containerRef}>
      <button type="button" className="btn btn-secondary" aria-haspopup="true" aria-expanded={open} onClick={() => setOpen((prev) => !prev)}>
        {label}
      </button>
      {open && (
        <ul className="workspace-menu-list" role="menu" onClick={() => setOpen(false)}>
          {children}
        </ul>
      )}
    </div>
  );
}
