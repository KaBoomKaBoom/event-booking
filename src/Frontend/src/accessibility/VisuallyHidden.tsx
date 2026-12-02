import type { ReactNode } from "react";

/** Keeps content in the accessibility tree while hiding it visually (e.g. supplementary QR text). */
export function VisuallyHidden({ children }: { children: ReactNode }) {
  return <span className="visually-hidden">{children}</span>;
}
