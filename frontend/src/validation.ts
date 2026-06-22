// Client-side validation mirrors the backend rule purely for fast UX feedback.
// The backend remains the source of truth and re-validates every request.
export const PROBABILITY_MIN = 0;
export const PROBABILITY_MAX = 1;

/**
 * Validates a raw text input as a probability. Returns an error message, or null if valid.
 */
export function validateProbability(raw: string, fieldLabel: string): string | null {
  const trimmed = raw.trim();
  if (trimmed === '') {
    return `${fieldLabel} is required.`;
  }

  const value = Number(trimmed);
  if (!Number.isFinite(value)) {
    return `${fieldLabel} must be a number.`;
  }

  if (value < PROBABILITY_MIN || value > PROBABILITY_MAX) {
    return `${fieldLabel} must be between ${PROBABILITY_MIN} and ${PROBABILITY_MAX}.`;
  }

  return null;
}
