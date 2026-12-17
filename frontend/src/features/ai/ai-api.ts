import { ApiError, deleteJson, getJson, postJson } from '../../lib/api-client';

export interface AiSource {
  documentId: string;
  documentTitle: string;
}

export interface ExplanationResponse {
  title: string;
  topic: string;
  level: string;
  explanation: string;
  keyPoints: string[];
  sources: AiSource[];
  isAiGenerated: boolean;
  attribution: string;
  provider: string;
  model: string;
}

export interface QuizQuestion {
  prompt: string;
  options: string[];
  correctIndex: number;
  explanation: string;
}

export interface QuizResponse {
  title: string;
  topic: string;
  difficulty: string;
  questions: QuizQuestion[];
  sources: AiSource[];
  isAiGenerated: boolean;
  attribution: string;
  provider: string;
  model: string;
}

export interface AiCharacter {
  id: string;
  code: string;
  name: string;
  role: string;
  tagline: string;
  description: string;
  personality: string;
  speakingStyle: string;
  greeting: string;
  canonicalRelations: string;
  visualShape: string;
  accentColor: string;
  secondaryColor: string;
  motif: string;
  age: number;
  bodyCode: string;
  faceCode: string;
  outfitCode: string;
  hatCode: string | null;
  accessoryCode: string | null;
  backpackCode: string | null;
  effectCode: string | null;
  bodyColor: string;
  outfitColor: string;
  material: string;
  animation: string;
  isAi: boolean;
}

export interface Relationship {
  familiarity: number;
  level: string;
  interactionCount: number;
  lastInteractionAt: string | null;
}

export interface ConversationMessage {
  id: string;
  role: 'user' | 'assistant' | string;
  content: string;
  createdAt: string;
}

export interface Conversation {
  character: AiCharacter;
  relationship: Relationship;
  messages: ConversationMessage[];
  memoryCount: number;
}

export interface ChatResponse {
  reply: string;
  character: AiCharacter;
  relationship: Relationship;
  isAiGenerated: boolean;
  attribution: string;
  provider: string;
  model: string;
}

function isStringArray(value: unknown): value is string[] {
  return Array.isArray(value) && value.every((item) => typeof item === 'string');
}

function isSource(value: unknown): value is AiSource {
  if (typeof value !== 'object' || value === null) {
    return false;
  }
  const candidate = value as Record<string, unknown>;
  return typeof candidate.documentId === 'string' && typeof candidate.documentTitle === 'string';
}

function isExplanation(value: unknown): value is ExplanationResponse {
  if (typeof value !== 'object' || value === null) {
    return false;
  }
  const candidate = value as Record<string, unknown>;
  return (
    typeof candidate.title === 'string' &&
    typeof candidate.topic === 'string' &&
    typeof candidate.level === 'string' &&
    typeof candidate.explanation === 'string' &&
    isStringArray(candidate.keyPoints) &&
    Array.isArray(candidate.sources) &&
    candidate.sources.every(isSource) &&
    typeof candidate.isAiGenerated === 'boolean' &&
    typeof candidate.attribution === 'string' &&
    typeof candidate.provider === 'string' &&
    typeof candidate.model === 'string'
  );
}

function isQuizQuestion(value: unknown): value is QuizQuestion {
  if (typeof value !== 'object' || value === null) {
    return false;
  }
  const candidate = value as Record<string, unknown>;
  return (
    typeof candidate.prompt === 'string' &&
    isStringArray(candidate.options) &&
    typeof candidate.correctIndex === 'number' &&
    typeof candidate.explanation === 'string'
  );
}

function isQuiz(value: unknown): value is QuizResponse {
  if (typeof value !== 'object' || value === null) {
    return false;
  }
  const candidate = value as Record<string, unknown>;
  return (
    typeof candidate.title === 'string' &&
    typeof candidate.topic === 'string' &&
    typeof candidate.difficulty === 'string' &&
    Array.isArray(candidate.questions) &&
    candidate.questions.every(isQuizQuestion) &&
    Array.isArray(candidate.sources) &&
    candidate.sources.every(isSource) &&
    typeof candidate.isAiGenerated === 'boolean' &&
    typeof candidate.attribution === 'string' &&
    typeof candidate.provider === 'string' &&
    typeof candidate.model === 'string'
  );
}

function isCharacter(value: unknown): value is AiCharacter {
  if (typeof value !== 'object' || value === null) {
    return false;
  }
  const candidate = value as Record<string, unknown>;
  return (
    typeof candidate.id === 'string' &&
    typeof candidate.code === 'string' &&
    typeof candidate.name === 'string' &&
    typeof candidate.role === 'string' &&
    typeof candidate.tagline === 'string' &&
    typeof candidate.description === 'string' &&
    typeof candidate.personality === 'string' &&
    typeof candidate.speakingStyle === 'string' &&
    typeof candidate.greeting === 'string' &&
    typeof candidate.canonicalRelations === 'string' &&
    typeof candidate.visualShape === 'string' &&
    typeof candidate.accentColor === 'string' &&
    typeof candidate.secondaryColor === 'string' &&
    typeof candidate.motif === 'string' &&
    typeof candidate.age === 'number' &&
    typeof candidate.bodyCode === 'string' &&
    typeof candidate.faceCode === 'string' &&
    typeof candidate.outfitCode === 'string' &&
    (candidate.hatCode === null || typeof candidate.hatCode === 'string') &&
    (candidate.accessoryCode === null || typeof candidate.accessoryCode === 'string') &&
    (candidate.backpackCode === null || typeof candidate.backpackCode === 'string') &&
    (candidate.effectCode === null || typeof candidate.effectCode === 'string') &&
    typeof candidate.bodyColor === 'string' &&
    typeof candidate.outfitColor === 'string' &&
    typeof candidate.material === 'string' &&
    typeof candidate.animation === 'string' &&
    typeof candidate.isAi === 'boolean'
  );
}

function isRelationship(value: unknown): value is Relationship {
  if (typeof value !== 'object' || value === null) {
    return false;
  }
  const candidate = value as Record<string, unknown>;
  return (
    typeof candidate.familiarity === 'number' &&
    typeof candidate.level === 'string' &&
    typeof candidate.interactionCount === 'number' &&
    (candidate.lastInteractionAt === null || typeof candidate.lastInteractionAt === 'string')
  );
}

function isMessage(value: unknown): value is ConversationMessage {
  if (typeof value !== 'object' || value === null) {
    return false;
  }
  const candidate = value as Record<string, unknown>;
  return (
    typeof candidate.id === 'string' &&
    typeof candidate.role === 'string' &&
    typeof candidate.content === 'string' &&
    typeof candidate.createdAt === 'string'
  );
}

function isConversation(value: unknown): value is Conversation {
  if (typeof value !== 'object' || value === null) {
    return false;
  }
  const candidate = value as Record<string, unknown>;
  return (
    isCharacter(candidate.character) &&
    isRelationship(candidate.relationship) &&
    Array.isArray(candidate.messages) &&
    candidate.messages.every(isMessage) &&
    typeof candidate.memoryCount === 'number'
  );
}

function isChatResponse(value: unknown): value is ChatResponse {
  if (typeof value !== 'object' || value === null) {
    return false;
  }
  const candidate = value as Record<string, unknown>;
  return (
    typeof candidate.reply === 'string' &&
    isCharacter(candidate.character) &&
    isRelationship(candidate.relationship) &&
    typeof candidate.isAiGenerated === 'boolean' &&
    typeof candidate.attribution === 'string' &&
    typeof candidate.provider === 'string' &&
    typeof candidate.model === 'string'
  );
}

export async function generateExplanation(input: {
  topic: string;
  documentId: string | null;
  level: string;
}): Promise<ExplanationResponse> {
  const payload = await postJson<unknown>('/ai/explanations', input);
  if (!isExplanation(payload)) {
    throw new ApiError('La API devolvió una explicación con un formato inesperado.', 200);
  }
  return payload;
}

export async function generateQuiz(input: {
  topic: string;
  documentId: string | null;
  level: string;
  questionCount: number;
}): Promise<QuizResponse> {
  const payload = await postJson<unknown>('/ai/quizzes', input);
  if (!isQuiz(payload)) {
    throw new ApiError('La API devolvió un quiz con un formato inesperado.', 200);
  }
  return payload;
}

export async function getAiCharacters(signal?: AbortSignal): Promise<AiCharacter[]> {
  const payload = await getJson<unknown>('/ai/characters', { signal });
  if (!Array.isArray(payload) || !payload.every(isCharacter)) {
    throw new ApiError('La API devolvió personajes con un formato inesperado.', 200);
  }
  return payload;
}

export async function getConversation(characterId: string, signal?: AbortSignal): Promise<Conversation> {
  const payload = await getJson<unknown>(`/ai/characters/${characterId}/conversation`, { signal });
  if (!isConversation(payload)) {
    throw new ApiError('La API devolvió una conversación con un formato inesperado.', 200);
  }
  return payload;
}

export async function chatWithCharacter(characterId: string, message: string): Promise<ChatResponse> {
  const payload = await postJson<unknown>(`/ai/characters/${characterId}/chat`, { message });
  if (!isChatResponse(payload)) {
    throw new ApiError('La API devolvió una respuesta de personaje con un formato inesperado.', 200);
  }
  return payload;
}

export async function clearConversation(characterId: string): Promise<void> {
  await deleteJson<void>(`/ai/characters/${characterId}/conversation`);
}
