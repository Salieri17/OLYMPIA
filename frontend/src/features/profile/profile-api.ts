import { ApiError, getJson, putJson } from '../../lib/api-client';

export interface Profile {
  userId: string;
  displayName: string;
  bio: string | null;
  createdAt: string;
  updatedAt: string;
}

export interface UpdateProfileInput {
  displayName: string;
  bio: string | null;
}

function isProfile(value: unknown): value is Profile {
  if (typeof value !== 'object' || value === null) {
    return false;
  }

  const candidate = value as Record<string, unknown>;
  return (
    typeof candidate.userId === 'string' &&
    typeof candidate.displayName === 'string' &&
    (candidate.bio === null || typeof candidate.bio === 'string') &&
    typeof candidate.createdAt === 'string' &&
    typeof candidate.updatedAt === 'string'
  );
}

function ensureProfile(value: unknown): Profile {
  if (!isProfile(value)) {
    throw new ApiError('La API devolvió un perfil con un formato inesperado.', 200);
  }

  return value;
}

export async function getMyProfile(signal?: AbortSignal): Promise<Profile> {
  const payload = await getJson<unknown>('/profiles/me', { signal });
  return ensureProfile(payload);
}

export async function updateMyProfile(input: UpdateProfileInput): Promise<Profile> {
  const payload = await putJson<unknown>('/profiles/me', input);
  return ensureProfile(payload);
}
