// Client-side validation gives fast feedback; the server remains authoritative for every rule here
// (docs/implementation/05-frontend-specification.md, docs/implementation/11-security-specification.md).

export type FieldError = string | null;

export function requireNonEmpty(value: string, fieldLabel: string): FieldError {
  return value.trim().length === 0 ? `${fieldLabel} is required.` : null;
}

export function requireEmail(value: string): FieldError {
  const pattern = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
  return pattern.test(value) ? null : "Enter a valid email address.";
}

/** Mirrors the minimum-strength policy enforced server-side by Catalog & Identity (FR-01). */
export function requirePasswordStrength(value: string): FieldError {
  if (value.length < 10) return "Password must be at least 10 characters.";
  if (!/[A-Z]/.test(value) || !/[0-9]/.test(value)) {
    return "Password must include an uppercase letter and a digit.";
  }
  return null;
}
