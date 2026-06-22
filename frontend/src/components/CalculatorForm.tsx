import { useEffect, useState, type FormEvent } from 'react';
import { ApiError, calculate, type Operation } from '../api/calculatorApi';
import { validateProbability } from '../validation';
import { ProbabilityInput } from './ProbabilityInput';

interface CalculatorFormProps {
  /** Operations to choose from (loaded from the API by the parent). */
  operations: Operation[];
  /** Whether the backend is currently reachable. */
  online: boolean;
  /** True when the backend is known to be unreachable (drives the tooltip). */
  unreachable: boolean;
}

const OFFLINE_TOOLTIP = 'Backend server is unreachable';

export function CalculatorForm({ operations, online, unreachable }: CalculatorFormProps) {
  const [operation, setOperation] = useState('');
  const [a, setA] = useState('0.5');
  const [b, setB] = useState('0.5');
  const [result, setResult] = useState<number | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);

  // Default the selected operation once the list arrives (and keep a valid selection).
  useEffect(() => {
    setOperation((current) =>
      current && operations.some((op) => op.key === current)
        ? current
        : operations[0]?.key ?? '',
    );
  }, [operations]);

  function clearField(setField: (value: string) => void) {
    setField('');
    setResult(null);
    setError(null);
  }

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    setError(null);
    setResult(null);

    const aError = validateProbability(a, 'Probability A');
    const bError = validateProbability(b, 'Probability B');
    if (aError || bError) {
      setError(aError ?? bError);
      return;
    }

    setLoading(true);
    try {
      const response = await calculate({ operation, a: Number(a), b: Number(b) });
      setResult(response.result);
    } catch (err) {
      if (err instanceof ApiError) {
        const fieldMessage = Object.values(err.fieldErrors)[0]?.[0];
        setError(fieldMessage ?? err.message);
      } else {
        // A network-level failure here means the backend just became unreachable;
        // the connection banner (driven by the health poll) will communicate it.
        setError(null);
      }
    } finally {
      setLoading(false);
    }
  }

  const controlsDisabled = !online;
  const tooltip = unreachable ? OFFLINE_TOOLTIP : undefined;

  return (
    <form onSubmit={handleSubmit} className="calculator" noValidate>
      <h1>Probability Calculator</h1>

      <ProbabilityInput
        id="a"
        label="Probability A"
        value={a}
        onChange={setA}
        onClear={() => clearField(setA)}
      />
      <ProbabilityInput
        id="b"
        label="Probability B"
        value={b}
        onChange={setB}
        onClear={() => clearField(setB)}
      />

      <div className="field">
        <label htmlFor="operation">Operation</label>
        <select
          id="operation"
          value={operation}
          onChange={(e) => setOperation(e.target.value)}
          disabled={controlsDisabled}
          title={tooltip}
        >
          {operations.map((op) => (
            <option key={op.key} value={op.key}>
              {op.displayName}
            </option>
          ))}
        </select>
      </div>

      <button
        type="submit"
        disabled={loading || controlsDisabled || operation === ''}
        title={tooltip}
      >
        {loading ? 'Calculating…' : 'Calculate'}
      </button>

      {error && (
        <p className="error" role="alert">
          {error}
        </p>
      )}

      {result !== null && !error && (
        <p className="result">
          Result: <strong>{result}</strong>
        </p>
      )}
    </form>
  );
}
