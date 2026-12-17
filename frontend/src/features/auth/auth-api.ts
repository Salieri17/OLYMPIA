import { ApiError, postJson, requestJson } from '../../lib/api-client';

export interface AuthUser {
  id: string;
  email: string;
  displayName: string;
  roles: string[];
  permissions: string[];
}

export interface RegisterInput {
  email: string;
  password: string;
  displayName: string;
}

export interface LoginInput {
  email: string;
  password: string;
}

function isStringArray(value: unknown): value is string[] {
  return Array.isArray(value) && value.every((item) => typeof item === 'string');
}

function isAuthUser(value: unknown): value is AuthUser {
  if (typeof value !== 'object' || value === null) {
    return false;
  }

  const candidate = value as Record<string, unknown>;
  return (
    typeof candidate.id === 'string' &&
    typeof candidate.email === 'string' &&
    typeof candidate.displayName === 'string' &&
    isStringArray(candidate.roles) &&
    isStringArray(candidate.permissions)
  );
}

function ensureAuthUser(value: unknown): AuthUser {
  if (!isAuthUser(value)) {
    throw new ApiError('La API devolvió un usuario con un formato inesperado.', 200);
  }

  return value;
}

export async function getCurrentUser(signal?: AbortSignal): Promise<AuthUser | null> {
  try {
    const payload = await requestJson<unknown>('/auth/me', { signal });
    return ensureAuthUser(payload);
  } catch (error) {
    if (error instanceof ApiError && error.status === 401) {
      return null;
    }

    throw error;
  }
}

export async function register(input: RegisterInput): Promise<AuthUser> {
  const payload = await postJson<unknown>('/auth/register', input);
  return ensureAuthUser(payload);
}

export async function login(input: LoginInput): Promise<AuthUser> {
  const payload = await postJson<unknown>('/auth/login', input);
  return ensureAuthUser(payload);
}

export async function logout(): Promise<void> {
  await postJson<void>('/auth/logout');
}
