import type { ProblemResponse } from "./types";

// Typed client calling only the API Gateway. Authentication lives entirely in HttpOnly session/refresh
// cookies (SameSite=Lax session, SameSite=Strict refresh) set by the server; this client never reads,
// stores, or forwards an authentication value itself. See docs/implementation/05-frontend-specification.md.

const GATEWAY_BASE_URL = import.meta.env.VITE_GATEWAY_BASE_URL ?? "/api";
const CORRELATION_HEADER = "X-Correlation-Id";
const IDEMPOTENCY_HEADER = "Idempotency-Key";

export class ApiError extends Error {
  readonly problem: ProblemResponse;
  readonly status: number;

  constructor(problem: ProblemResponse, status: number) {
    super(problem.detail || problem.title);
    this.problem = problem;
    this.status = status;
  }
}

function newCorrelationId(): string {
  return crypto.randomUUID();
}

export interface RequestOptions {
  signal?: AbortSignal;
  /** Required for POST/PUT commands that are not safely retryable without one (reservations, payments). */
  idempotencyKey?: string;
}

let refreshInFlight: Promise<boolean> | null = null;

/** Performs exactly one serialized refresh attempt per concurrent batch of 401s; never retries commands. */
async function refreshSessionOnce(): Promise<boolean> {
  refreshInFlight ??= fetch(`${GATEWAY_BASE_URL}/auth/refresh`, {
    method: "POST",
    credentials: "include",
    headers: { [CORRELATION_HEADER]: newCorrelationId() },
  })
    .then((response) => response.ok)
    .finally(() => {
      refreshInFlight = null;
    });

  return refreshInFlight;
}

async function parseProblem(response: Response, correlationId: string): Promise<ProblemResponse> {
  try {
    return (await response.json()) as ProblemResponse;
  } catch {
    return {
      type: "about:blank",
      title: response.statusText,
      status: response.status,
      code: "unknown_error",
      detail: "The server did not return a problem response.",
      traceId: "",
      correlationId,
    };
  }
}

async function request<TResponse>(
  method: "GET" | "POST" | "PUT",
  path: string,
  body: unknown,
  options: RequestOptions,
  allowRefreshRetry: boolean,
): Promise<TResponse> {
  const correlationId = newCorrelationId();
  const headers: Record<string, string> = { [CORRELATION_HEADER]: correlationId };
  if (body !== undefined) headers["Content-Type"] = "application/json";
  if (options.idempotencyKey) headers[IDEMPOTENCY_HEADER] = options.idempotencyKey;

  const response = await fetch(`${GATEWAY_BASE_URL}${path}`, {
    method,
    credentials: "include",
    headers,
    body: body === undefined ? undefined : JSON.stringify(body),
    signal: options.signal,
  });

  if (response.status === 401 && allowRefreshRetry) {
    const refreshed = await refreshSessionOnce();
    if (refreshed) {
      return request<TResponse>(method, path, body, options, false);
    }
  }

  if (!response.ok) {
    throw new ApiError(await parseProblem(response, correlationId), response.status);
  }

  if (response.status === 204) {
    return undefined as TResponse;
  }

  return (await response.json()) as TResponse;
}

export const apiClient = {
  get: <TResponse>(path: string, options: RequestOptions = {}) =>
    request<TResponse>("GET", path, undefined, options, true),

  /** Safe transient GET retry helper for stale/aborted reads; never used for commands. */
  getRetryable: async <TResponse>(path: string, options: RequestOptions = {}): Promise<TResponse> => {
    try {
      return await apiClient.get<TResponse>(path, options);
    } catch (error) {
      if (error instanceof ApiError && error.status >= 500) {
        return apiClient.get<TResponse>(path, options);
      }
      throw error;
    }
  },

  post: <TResponse>(path: string, body: unknown, options: RequestOptions = {}) =>
    request<TResponse>("POST", path, body, options, true),

  put: <TResponse>(path: string, body: unknown, options: RequestOptions = {}) =>
    request<TResponse>("PUT", path, body, options, true),
};
