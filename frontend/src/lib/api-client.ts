const rawBaseUrl = import.meta.env.VITE_API_BASE_URL ?? '/api';

export const API_BASE_URL = rawBaseUrl.replace(/\/+$/, '');

export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  errors?: Record<string, string[]>;
}

export class ApiError extends Error {
  readonly status: number;
  readonly problem?: ProblemDetails;

  constructor(message: string, status: number, problem?: ProblemDetails) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.problem = problem;
  }

  get fieldErrors(): Record<string, string[]> {
    return this.problem?.errors ?? {};
  }
}

interface RequestJsonOptions {
  method?: 'GET' | 'POST' | 'PUT' | 'DELETE';
  body?: unknown;
  signal?: AbortSignal;
  acceptStatuses?: readonly number[];
}

function isProblemDetails(value: unknown): value is ProblemDetails {
  return typeof value === 'object' && value !== null;
}

async function readResponse(response: Response, isAccepted: boolean): Promise<unknown> {
  const text = await response.text();
  let data: unknown;

  if (text.length > 0) {
    try {
      data = JSON.parse(text);
    } catch {
      if (isAccepted) {
        throw new ApiError('La API devolvió una respuesta que no es JSON válido.', response.status);
      }

      data = undefined;
    }
  }

  if (!isAccepted) {
    const problem = isProblemDetails(data) ? data : undefined;
    const message =
      problem?.detail ?? problem?.title ?? `La API respondió con estado ${response.status}.`;
    throw new ApiError(message, response.status, problem);
  }

  return data;
}

async function fetchOrNetworkError(input: string, init: RequestInit): Promise<Response> {
  try {
    return await fetch(input, init);
  } catch (error) {
    if (error instanceof DOMException && error.name === 'AbortError') {
      throw error;
    }

    throw new ApiError('No se pudo contactar con la API. Comprueba tu conexión.', 0);
  }
}

export async function requestJson<T>(path: string, options: RequestJsonOptions = {}): Promise<T> {
  const headers: Record<string, string> = { Accept: 'application/json' };
  const init: RequestInit = {
    method: options.method ?? 'GET',
    headers,
    credentials: 'same-origin',
    signal: options.signal,
  };

  if (options.body !== undefined) {
    headers['Content-Type'] = 'application/json';
    init.body = JSON.stringify(options.body);
  }

  const response = await fetchOrNetworkError(`${API_BASE_URL}${path}`, init);
  const isAccepted = response.ok || (options.acceptStatuses?.includes(response.status) ?? false);
  return (await readResponse(response, isAccepted)) as T;
}

export async function postForm<T>(path: string, formData: FormData, signal?: AbortSignal): Promise<T> {
  const response = await fetchOrNetworkError(`${API_BASE_URL}${path}`, {
    method: 'POST',
    headers: { Accept: 'application/json' },
    body: formData,
    credentials: 'same-origin',
    signal,
  });
  return (await readResponse(response, response.ok)) as T;
}

interface GetJsonOptions {
  signal?: AbortSignal;
  acceptStatuses?: readonly number[];
}

export function getJson<T>(path: string, options: GetJsonOptions = {}): Promise<T> {
  return requestJson<T>(path, {
    signal: options.signal,
    acceptStatuses: options.acceptStatuses,
  });
}

export function postJson<T>(path: string, body?: unknown, signal?: AbortSignal): Promise<T> {
  return requestJson<T>(path, { method: 'POST', body, signal });
}

export function putJson<T>(path: string, body: unknown, signal?: AbortSignal): Promise<T> {
  return requestJson<T>(path, { method: 'PUT', body, signal });
}

export function deleteJson<T>(path: string, signal?: AbortSignal): Promise<T> {
  return requestJson<T>(path, { method: 'DELETE', signal });
}
