import { ApiError, deleteJson, getJson, postForm, postJson } from '../../lib/api-client';

export type KnowledgeDocumentStatus = 'pending' | 'processing' | 'ready' | 'failed';

export interface KnowledgeDocument {
  id: string;
  title: string;
  originalFileName: string;
  contentType: string;
  sizeBytes: number;
  status: KnowledgeDocumentStatus;
  failureReason: string | null;
  extractedCharacterCount: number;
  chunkCount: number;
  embeddingModel: string | null;
  sourceType: string;
  privacy: string;
  license: string;
  permissions: string;
  provenance: string;
  moderationStatus: string;
  author: string;
  createdAt: string;
  updatedAt: string;
  processedAt: string | null;
}

export interface SearchResult {
  chunkId: string;
  documentId: string;
  documentTitle: string;
  originalFileName: string;
  chunkIndex: number;
  content: string;
  score: number;
}

export interface SearchKnowledgeResponse {
  query: string;
  results: SearchResult[];
}

function isNullableString(value: unknown): value is string | null {
  return value === null || typeof value === 'string';
}

function isKnowledgeDocument(value: unknown): value is KnowledgeDocument {
  if (typeof value !== 'object' || value === null) {
    return false;
  }

  const candidate = value as Record<string, unknown>;
  return (
    typeof candidate.id === 'string' &&
    typeof candidate.title === 'string' &&
    typeof candidate.originalFileName === 'string' &&
    typeof candidate.contentType === 'string' &&
    typeof candidate.sizeBytes === 'number' &&
    typeof candidate.status === 'string' &&
    isNullableString(candidate.failureReason) &&
    typeof candidate.extractedCharacterCount === 'number' &&
    typeof candidate.chunkCount === 'number' &&
    isNullableString(candidate.embeddingModel) &&
    typeof candidate.sourceType === 'string' &&
    typeof candidate.privacy === 'string' &&
    typeof candidate.license === 'string' &&
    typeof candidate.permissions === 'string' &&
    typeof candidate.provenance === 'string' &&
    typeof candidate.moderationStatus === 'string' &&
    typeof candidate.author === 'string' &&
    typeof candidate.createdAt === 'string' &&
    typeof candidate.updatedAt === 'string' &&
    isNullableString(candidate.processedAt)
  );
}

function isSearchResult(value: unknown): value is SearchResult {
  if (typeof value !== 'object' || value === null) {
    return false;
  }

  const candidate = value as Record<string, unknown>;
  return (
    typeof candidate.chunkId === 'string' &&
    typeof candidate.documentId === 'string' &&
    typeof candidate.documentTitle === 'string' &&
    typeof candidate.originalFileName === 'string' &&
    typeof candidate.chunkIndex === 'number' &&
    typeof candidate.content === 'string' &&
    typeof candidate.score === 'number'
  );
}

function isSearchResponse(value: unknown): value is SearchKnowledgeResponse {
  if (typeof value !== 'object' || value === null) {
    return false;
  }

  const candidate = value as Record<string, unknown>;
  return (
    typeof candidate.query === 'string' &&
    Array.isArray(candidate.results) &&
    candidate.results.every(isSearchResult)
  );
}

export async function getKnowledgeDocuments(signal?: AbortSignal): Promise<KnowledgeDocument[]> {
  const payload = await getJson<unknown>('/knowledge/documents', { signal });
  if (!Array.isArray(payload) || !payload.every(isKnowledgeDocument)) {
    throw new ApiError('La API devolvió una lista de documentos con un formato inesperado.', 200);
  }

  return payload;
}

export async function uploadKnowledgeDocument(input: {
  file: File;
  title?: string;
  license?: string;
}): Promise<KnowledgeDocument> {
  const formData = new FormData();
  formData.append('file', input.file);
  if (input.title && input.title.trim().length > 0) {
    formData.append('title', input.title.trim());
  }
  if (input.license && input.license.trim().length > 0) {
    formData.append('license', input.license.trim());
  }

  const payload = await postForm<unknown>('/knowledge/documents', formData);
  if (!isKnowledgeDocument(payload)) {
    throw new ApiError('La API devolvió un documento con un formato inesperado.', 200);
  }

  return payload;
}

export async function deleteKnowledgeDocument(documentId: string): Promise<void> {
  await deleteJson<void>(`/knowledge/documents/${documentId}`);
}

export async function retryKnowledgeDocument(documentId: string): Promise<KnowledgeDocument> {
  const payload = await postJson<unknown>(`/knowledge/documents/${documentId}/retry`);
  if (!isKnowledgeDocument(payload)) {
    throw new ApiError('La API devolvió un documento con un formato inesperado.', 200);
  }

  return payload;
}

export async function searchKnowledge(input: {
  query: string;
  limit?: number;
}): Promise<SearchKnowledgeResponse> {
  const payload = await postJson<unknown>('/knowledge/search', input);
  if (!isSearchResponse(payload)) {
    throw new ApiError('La API devolvió resultados de búsqueda con un formato inesperado.', 200);
  }

  return payload;
}
