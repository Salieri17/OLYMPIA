const rawBaseUrl = import.meta.env.VITE_API_BASE_URL ?? '/api';

export const API_BASE_URL = rawBaseUrl.replace(/\/+$/, '');

export class ApiError extends Error {
  readonly status: number;

  constructor(message: string, status: number) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
  }
}

interface GetJsonOptions {
  signal?: AbortSignal;
  acceptStatuses?: readonly number[];
}

export async function getJson<T>(path: string, options: GetJsonOptions = {}): Promise<T> {
  const response = await fetch(`${API_BASE_URL}${path}`, {
    headers: { Accept: 'application/json' },
    signal: options.signal,
  });

  const isAccepted = response.ok || (options.acceptStatuses?.includes(response.status) ?? false);
  if (!isAccepted) {
    throw new ApiError(`La API respondió con estado ${response.status}.`, response.status);
  }

  try {
    return (await response.json()) as T;
  } catch {
    throw new ApiError('La API devolvió una respuesta que no es JSON válido.', response.status);
  }
}
