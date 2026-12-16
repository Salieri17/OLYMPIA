import { getJson } from '../../lib/api-client';

export type HealthStatus = 'healthy' | 'degraded' | 'unhealthy';

export interface HealthResponse {
  status: HealthStatus;
  checks: Record<string, HealthStatus>;
  timestamp: string;
}

const healthStatuses = new Set<HealthStatus>(['healthy', 'degraded', 'unhealthy']);

function isHealthStatus(value: unknown): value is HealthStatus {
  return typeof value === 'string' && healthStatuses.has(value as HealthStatus);
}

function isHealthResponse(value: unknown): value is HealthResponse {
  if (typeof value !== 'object' || value === null) {
    return false;
  }

  const candidate = value as Record<string, unknown>;
  if (
    !isHealthStatus(candidate.status) ||
    typeof candidate.timestamp !== 'string' ||
    typeof candidate.checks !== 'object' ||
    candidate.checks === null
  ) {
    return false;
  }

  return Object.values(candidate.checks as Record<string, unknown>).every(isHealthStatus);
}

/**
 * Consulta la readiness de la API. Un 503 sigue siendo una respuesta válida:
 * significa que la API está viva pero una dependencia no está disponible.
 */
export async function getReadiness(signal?: AbortSignal): Promise<HealthResponse> {
  const payload = await getJson<unknown>('/health/ready', {
    signal,
    acceptStatuses: [503],
  });

  if (!isHealthResponse(payload)) {
    throw new Error('La API devolvió un estado de salud con un formato inesperado.');
  }

  return payload;
}
