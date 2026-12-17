import { ApiError, getJson, putJson } from '../../lib/api-client';

export type AvatarSlot = 'body' | 'face' | 'outfit' | 'hat' | 'accessory' | 'backpack' | 'effect';

export interface AvatarItem {
  id: string;
  code: string;
  name: string;
  description: string;
  slot: AvatarSlot;
  isStarter: boolean;
}

export interface AvatarCatalog {
  items: AvatarItem[];
  palette: string[];
  materials: string[];
  animations: string[];
}

export interface AvatarAppearance {
  userId: string;
  bodyItemId: string;
  faceItemId: string;
  outfitItemId: string;
  hatItemId: string | null;
  accessoryItemId: string | null;
  backpackItemId: string | null;
  effectItemId: string | null;
  bodyColor: string;
  outfitColor: string;
  material: string;
  animation: string;
  updatedAt: string;
}

export interface AvatarState {
  avatar: AvatarAppearance;
  inventoryItemIds: string[];
}

export interface UpdateAvatarInput {
  bodyItemId: string | null;
  faceItemId: string | null;
  outfitItemId: string | null;
  hatItemId: string | null;
  accessoryItemId: string | null;
  backpackItemId: string | null;
  effectItemId: string | null;
  bodyColor: string;
  outfitColor: string;
  material: string;
  animation: string;
}

function isStringArray(value: unknown): value is string[] {
  return Array.isArray(value) && value.every((item) => typeof item === 'string');
}

function isAvatarItem(value: unknown): value is AvatarItem {
  if (typeof value !== 'object' || value === null) {
    return false;
  }

  const candidate = value as Record<string, unknown>;
  return (
    typeof candidate.id === 'string' &&
    typeof candidate.code === 'string' &&
    typeof candidate.name === 'string' &&
    typeof candidate.description === 'string' &&
    typeof candidate.slot === 'string' &&
    typeof candidate.isStarter === 'boolean'
  );
}

function isAvatarCatalog(value: unknown): value is AvatarCatalog {
  if (typeof value !== 'object' || value === null) {
    return false;
  }

  const candidate = value as Record<string, unknown>;
  return (
    Array.isArray(candidate.items) &&
    candidate.items.every(isAvatarItem) &&
    isStringArray(candidate.palette) &&
    isStringArray(candidate.materials) &&
    isStringArray(candidate.animations)
  );
}

function isNullableString(value: unknown): value is string | null {
  return value === null || typeof value === 'string';
}

function isAvatarAppearance(value: unknown): value is AvatarAppearance {
  if (typeof value !== 'object' || value === null) {
    return false;
  }

  const candidate = value as Record<string, unknown>;
  return (
    typeof candidate.userId === 'string' &&
    typeof candidate.bodyItemId === 'string' &&
    typeof candidate.faceItemId === 'string' &&
    typeof candidate.outfitItemId === 'string' &&
    isNullableString(candidate.hatItemId) &&
    isNullableString(candidate.accessoryItemId) &&
    isNullableString(candidate.backpackItemId) &&
    isNullableString(candidate.effectItemId) &&
    typeof candidate.bodyColor === 'string' &&
    typeof candidate.outfitColor === 'string' &&
    typeof candidate.material === 'string' &&
    typeof candidate.animation === 'string' &&
    typeof candidate.updatedAt === 'string'
  );
}

function isAvatarState(value: unknown): value is AvatarState {
  if (typeof value !== 'object' || value === null) {
    return false;
  }

  const candidate = value as Record<string, unknown>;
  return isAvatarAppearance(candidate.avatar) && isStringArray(candidate.inventoryItemIds);
}

export async function getAvatarCatalog(signal?: AbortSignal): Promise<AvatarCatalog> {
  const payload = await getJson<unknown>('/avatar/catalog', { signal });
  if (!isAvatarCatalog(payload)) {
    throw new ApiError('La API devolvió un catálogo de avatar con un formato inesperado.', 200);
  }

  return payload;
}

export async function getMyAvatarState(signal?: AbortSignal): Promise<AvatarState> {
  const payload = await getJson<unknown>('/avatar/me', { signal });
  if (!isAvatarState(payload)) {
    throw new ApiError('La API devolvió un avatar con un formato inesperado.', 200);
  }

  return payload;
}

export async function updateMyAvatar(input: UpdateAvatarInput): Promise<AvatarAppearance> {
  const payload = await putJson<unknown>('/avatar/me', input);
  if (!isAvatarAppearance(payload)) {
    throw new ApiError('La API devolvió un avatar actualizado con un formato inesperado.', 200);
  }

  return payload;
}
