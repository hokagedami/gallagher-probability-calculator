// Typed client for the Probability Calculator API. The base URL is supplied at build time
// via Vite env (API_BASE_URL), so the same bundle can target dev/stage/prod origins.
const API_BASE_URL = import.meta.env.API_BASE_URL ?? 'http://localhost:5284';

export interface Operation {
  key: string;
  displayName: string;
}

export interface CalculationRequest {
  operation: string;
  a: number;
  b: number;
}

export interface CalculationResponse {
  operation: string;
  a: number;
  b: number;
  result: number;
}

/** The uniform envelope every endpoint returns: { success, data, error }. */
interface ApiEnvelope<T> {
  success: boolean;
  data: T | null;
  error: { message: string; fields?: Record<string, string[]> } | null;
}

/** Thrown for unsuccessful responses; carries field-level messages from the envelope's error. */
export class ApiError extends Error {
  readonly fieldErrors: Record<string, string[]>;

  constructor(message: string, fieldErrors: Record<string, string[]> = {}) {
    super(message);
    this.name = 'ApiError';
    this.fieldErrors = fieldErrors;
  }
}

/** Parses the uniform envelope, returning `data` on success or throwing an ApiError. */
async function unwrap<T>(response: Response, fallbackMessage: string): Promise<T> {
  const envelope = (await response.json().catch(() => null)) as ApiEnvelope<T> | null;

  if (!response.ok || !envelope?.success || envelope.data == null) {
    throw new ApiError(
      envelope?.error?.message ?? `${fallbackMessage} (${response.status}).`,
      envelope?.error?.fields ?? {},
    );
  }

  return envelope.data;
}

export async function getOperations(signal?: AbortSignal): Promise<Operation[]> {
  const response = await fetch(`${API_BASE_URL}/api/v1/operations`, { signal });
  return unwrap<Operation[]>(response, 'Failed to load operations');
}

export async function calculate(
  request: CalculationRequest,
  signal?: AbortSignal,
): Promise<CalculationResponse> {
  const response = await fetch(`${API_BASE_URL}/api/v1/calculations`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(request),
    signal,
  });
  return unwrap<CalculationResponse>(response, 'Calculation failed');
}
