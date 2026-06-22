import {
  useEffect,
  useRef,
  useState,
  type ChangeEvent,
  type ClipboardEvent,
  type KeyboardEvent,
} from 'react';

interface ProbabilityInputProps {
  id: string;
  label: string;
  value: string;
  onChange: (value: string) => void;
  /** Invoked by the clear (×) button — the parent clears this field and the result. */
  onClear: () => void;
}

/** How long the warning tooltip stays visible after an invalid keystroke. */
const WARNING_TIMEOUT_MS = 2500;

/** A probability is only ever digits and a single decimal point — no sign, no exponent. */
const PASTE_PATTERN = /^[0-9]*\.?[0-9]*$/;

/** Probabilities must be in [0, 1]; values above this are rejected as they're typed. */
const MAX_PROBABILITY = 1;
const OUT_OF_RANGE_MESSAGE = 'Probabilities must be between 0 and 1.';

/**
 * Whether a candidate input string is allowed to exist while typing. Allows empty and
 * in-progress decimals (".", "0.", "1.") whose numeric value is not yet meaningful, and
 * rejects anything that already parses above 1 (e.g. "2", "567", "1.5"). Negatives never
 * reach here — the minus key and non-numeric pastes are blocked separately.
 */
function exceedsMaximum(candidate: string): boolean {
  if (candidate === '') return false;
  const parsed = Number(candidate);
  return !Number.isNaN(parsed) && parsed > MAX_PROBABILITY;
}

/** Returns a warning message if the typed key is not allowed, otherwise null. */
function invalidKeyWarning(key: string, currentValue: string): string | null {
  if (key === '-') return 'Negative values are not allowed.';
  if (/^[0-9]$/.test(key)) return null;
  if (key === '.') {
    return currentValue.includes('.') ? 'Only one decimal point is allowed.' : null;
  }
  return 'Only digits and a single decimal point are allowed.';
}

/**
 * Numeric probability input that prevents invalid characters (negatives, letters,
 * symbols, exponents) from being entered and flashes a warning tooltip explaining why.
 */
export function ProbabilityInput({ id, label, value, onChange, onClear }: ProbabilityInputProps) {
  const [warning, setWarning] = useState<string | null>(null);
  const timer = useRef<ReturnType<typeof setTimeout> | undefined>(undefined);
  const inputRef = useRef<HTMLInputElement>(null);

  useEffect(() => () => {
    if (timer.current) clearTimeout(timer.current);
  }, []);

  function flashWarning(message: string) {
    setWarning(message);
    if (timer.current) clearTimeout(timer.current);
    timer.current = setTimeout(() => setWarning(null), WARNING_TIMEOUT_MS);
  }

  function handleClear() {
    if (timer.current) clearTimeout(timer.current);
    setWarning(null);
    onClear();
    inputRef.current?.focus();
  }

  function handleKeyDown(event: KeyboardEvent<HTMLInputElement>) {
    // Allow keyboard shortcuts (copy/paste/select-all) and control keys
    // (Backspace, Tab, Enter, arrows, …), which report multi-character key names.
    if (event.ctrlKey || event.metaKey || event.altKey || event.key.length > 1) {
      return;
    }

    const message = invalidKeyWarning(event.key, event.currentTarget.value);
    if (message) {
      event.preventDefault();
      flashWarning(message);
    } else if (warning) {
      setWarning(null);
    }
  }

  function handlePaste(event: ClipboardEvent<HTMLInputElement>) {
    const pasted = event.clipboardData.getData('text');
    if (!PASTE_PATTERN.test(pasted)) {
      event.preventDefault();
      flashWarning('Paste a number between 0 and 1 — no negatives or letters.');
    }
  }

  function handleChange(event: ChangeEvent<HTMLInputElement>) {
    const next = event.target.value;

    // Reject any change that would push the value above 1. We don't call onChange, so the
    // controlled input reverts to the previous value on re-render (triggered by the warning).
    if (exceedsMaximum(next)) {
      flashWarning(OUT_OF_RANGE_MESSAGE);
      return;
    }

    onChange(next);
  }

  return (
    <div className="field">
      <label htmlFor={id}>{label}</label>
      <div className="input-wrap">
        <input
          ref={inputRef}
          id={id}
          type="text"
          inputMode="decimal"
          autoComplete="off"
          value={value}
          onChange={handleChange}
          onKeyDown={handleKeyDown}
          onPaste={handlePaste}
          aria-invalid={warning ? true : undefined}
          aria-describedby={warning ? `${id}-warning` : undefined}
        />
        {value !== '' && (
          <button
            type="button"
            className="clear-button"
            aria-label={`Clear ${label}`}
            onClick={handleClear}
          >
            ×
          </button>
        )}
        {warning && (
          <span className="input-tooltip" id={`${id}-warning`} role="alert">
            {warning}
          </span>
        )}
      </div>
    </div>
  );
}
