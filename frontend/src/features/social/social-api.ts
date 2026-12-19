import { ApiError, deleteJson, getJson, postJson, putJson, requestJson } from '../../lib/api-client';

export interface SocialCharacterAvatar {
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
}

export interface SocialAuthor {
  id: string;
  type: 'user' | 'character' | string;
  displayName: string;
  role: string | null;
  isAi: boolean;
  avatar: SocialCharacterAvatar | null;
}

export interface SocialReactionCounts {
  like: number;
  love: number;
  curious: number;
}

export type SocialReactionType = 'like' | 'love' | 'curious';

export type SocialFeedbackSignal = 'not-interested' | 'too-easy' | 'too-hard' | 'learn-more';

export interface SocialPost {
  id: string;
  author: SocialAuthor;
  content: string;
  visibility: 'public' | 'followers' | string;
  topics: string[];
  isAiGenerated: boolean;
  sourceType: string;
  provenance: string;
  license: string;
  permissions: string;
  moderationStatus: string;
  attribution: string | null;
  createdAt: string;
  updatedAt: string;
  isAuthor: boolean;
  isFollowingAuthor: boolean;
  isSaved: boolean;
  viewerReaction: string | null;
  viewerFeedback: string | null;
  reactionCounts: SocialReactionCounts;
  reactionTotal: number;
  commentCount: number;
  feedReason: string | null;
  kind: string;
  lessonId: string | null;
  lessonNumber: number | null;
  lessonTitle: string | null;
  answerPrompt: string | null;
  viewerAnswer: string | null;
  viewerAnswerScore: number | null;
  viewerAnswerBestScore: number | null;
  viewerAnswerFeedback: string | null;
  viewerAnswerAttempts: number;
}

export interface SocialLessonProgress {
  lessonId: string | null;
  lessonNumber: number | null;
  totalLessons: number | null;
  title: string | null;
  score: number;
  completed: boolean;
  attempts: number;
  nextLessonNumber: number | null;
  nextLessonTitle: string | null;
  sourceDocumentTitle: string | null;
}

export interface SocialTopicFilter {
  query: string;
  status: 'matched' | 'locked' | 'not_found' | string;
  message: string;
  lessonNumber: number | null;
  lessonTitle: string | null;
}

export interface SocialAnswerResult {
  postId: string;
  score: number;
  bestScore: number;
  attempts: number;
  feedback: string;
  lessonId: string | null;
  lessonScore: number;
  lessonCompleted: boolean;
  nextLessonNumber: number | null;
  nextLessonTitle: string | null;
}

export interface SocialComment {
  id: string;
  postId: string;
  author: SocialAuthor;
  parentCommentId: string | null;
  content: string;
  isAiGenerated: boolean;
  attribution: string | null;
  sourceType: string;
  moderationStatus: string;
  createdAt: string;
  isAuthor: boolean;
}

export interface SocialFeedResponse {
  items: SocialPost[];
  offset: number;
  limit: number;
  total: number;
  nextOffset: number | null;
  lessonProgress: SocialLessonProgress | null;
  topicFilter: SocialTopicFilter | null;
}

export interface SocialCommentsResponse {
  items: SocialComment[];
  total: number;
}

export interface SocialDirectoryAccount {
  id: string;
  type: 'user' | 'character' | string;
  displayName: string;
  role: string | null;
  bio: string | null;
  isAi: boolean;
  isFollowing: boolean;
  followerCount: number;
  avatar: SocialCharacterAvatar | null;
}

export interface SocialDirectoryResponse {
  accounts: SocialDirectoryAccount[];
}

export interface SocialFollowState {
  targetType: string;
  targetId: string;
  following: boolean;
}

export interface CreatePostInput {
  content: string;
  visibility: 'public' | 'followers';
  topics: string[];
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null;
}

function isStringArray(value: unknown): value is string[] {
  return Array.isArray(value) && value.every((item) => typeof item === 'string');
}

function isNullableString(value: unknown): value is string | null {
  return value === null || typeof value === 'string';
}

function isAvatar(value: unknown): value is SocialCharacterAvatar {
  if (!isRecord(value)) {
    return false;
  }

  return (
    typeof value.bodyCode === 'string' &&
    typeof value.faceCode === 'string' &&
    typeof value.outfitCode === 'string' &&
    isNullableString(value.hatCode) &&
    isNullableString(value.accessoryCode) &&
    isNullableString(value.backpackCode) &&
    isNullableString(value.effectCode) &&
    typeof value.bodyColor === 'string' &&
    typeof value.outfitColor === 'string' &&
    typeof value.material === 'string' &&
    typeof value.animation === 'string'
  );
}

function isAuthor(value: unknown): value is SocialAuthor {
  if (!isRecord(value)) {
    return false;
  }

  return (
    typeof value.id === 'string' &&
    typeof value.type === 'string' &&
    typeof value.displayName === 'string' &&
    isNullableString(value.role) &&
    typeof value.isAi === 'boolean' &&
    (value.avatar === null || isAvatar(value.avatar))
  );
}

function isReactionCounts(value: unknown): value is SocialReactionCounts {
  if (!isRecord(value)) {
    return false;
  }

  return (
    typeof value.like === 'number' &&
    typeof value.love === 'number' &&
    typeof value.curious === 'number'
  );
}

function isPost(value: unknown): value is SocialPost {
  if (!isRecord(value)) {
    return false;
  }

  return (
    typeof value.id === 'string' &&
    isAuthor(value.author) &&
    typeof value.content === 'string' &&
    typeof value.visibility === 'string' &&
    isStringArray(value.topics) &&
    typeof value.isAiGenerated === 'boolean' &&
    typeof value.sourceType === 'string' &&
    typeof value.provenance === 'string' &&
    typeof value.license === 'string' &&
    typeof value.permissions === 'string' &&
    typeof value.moderationStatus === 'string' &&
    isNullableString(value.attribution) &&
    typeof value.createdAt === 'string' &&
    typeof value.updatedAt === 'string' &&
    typeof value.isAuthor === 'boolean' &&
    typeof value.isFollowingAuthor === 'boolean' &&
    typeof value.isSaved === 'boolean' &&
    isNullableString(value.viewerReaction) &&
    isNullableString(value.viewerFeedback) &&
    isReactionCounts(value.reactionCounts) &&
    typeof value.reactionTotal === 'number' &&
    typeof value.commentCount === 'number' &&
    isNullableString(value.feedReason) &&
    typeof value.kind === 'string' &&
    isNullableString(value.lessonId) &&
    (value.lessonNumber === null || typeof value.lessonNumber === 'number') &&
    isNullableString(value.lessonTitle) &&
    isNullableString(value.answerPrompt) &&
    isNullableString(value.viewerAnswer) &&
    (value.viewerAnswerScore === null || typeof value.viewerAnswerScore === 'number') &&
    (value.viewerAnswerBestScore === null || typeof value.viewerAnswerBestScore === 'number') &&
    isNullableString(value.viewerAnswerFeedback) &&
    typeof value.viewerAnswerAttempts === 'number'
  );
}

function isLessonProgress(value: unknown): value is SocialLessonProgress {
  if (!isRecord(value)) {
    return false;
  }

  return (
    isNullableString(value.lessonId) &&
    (value.lessonNumber === null || typeof value.lessonNumber === 'number') &&
    (value.totalLessons === null || typeof value.totalLessons === 'number') &&
    isNullableString(value.title) &&
    typeof value.score === 'number' &&
    typeof value.completed === 'boolean' &&
    typeof value.attempts === 'number' &&
    (value.nextLessonNumber === null || typeof value.nextLessonNumber === 'number') &&
    isNullableString(value.nextLessonTitle) &&
    isNullableString(value.sourceDocumentTitle)
  );
}

function isTopicFilter(value: unknown): value is SocialTopicFilter {
  if (!isRecord(value)) {
    return false;
  }

  return (
    typeof value.query === 'string' &&
    typeof value.status === 'string' &&
    typeof value.message === 'string' &&
    (value.lessonNumber === null || typeof value.lessonNumber === 'number') &&
    isNullableString(value.lessonTitle)
  );
}

function isComment(value: unknown): value is SocialComment {
  if (!isRecord(value)) {
    return false;
  }

  return (
    typeof value.id === 'string' &&
    typeof value.postId === 'string' &&
    isAuthor(value.author) &&
    isNullableString(value.parentCommentId) &&
    typeof value.content === 'string' &&
    typeof value.isAiGenerated === 'boolean' &&
    isNullableString(value.attribution) &&
    typeof value.sourceType === 'string' &&
    typeof value.moderationStatus === 'string' &&
    typeof value.createdAt === 'string' &&
    typeof value.isAuthor === 'boolean'
  );
}

function isFeed(value: unknown): value is SocialFeedResponse {
  if (!isRecord(value)) {
    return false;
  }

  return (
    Array.isArray(value.items) &&
    value.items.every(isPost) &&
    typeof value.offset === 'number' &&
    typeof value.limit === 'number' &&
    typeof value.total === 'number' &&
    (value.nextOffset === null || typeof value.nextOffset === 'number') &&
    (value.lessonProgress === null || isLessonProgress(value.lessonProgress)) &&
    (value.topicFilter === null || isTopicFilter(value.topicFilter))
  );
}

function isComments(value: unknown): value is SocialCommentsResponse {
  if (!isRecord(value)) {
    return false;
  }

  return Array.isArray(value.items) && value.items.every(isComment) && typeof value.total === 'number';
}

function isDirectoryAccount(value: unknown): value is SocialDirectoryAccount {
  if (!isRecord(value)) {
    return false;
  }

  return (
    typeof value.id === 'string' &&
    typeof value.type === 'string' &&
    typeof value.displayName === 'string' &&
    isNullableString(value.role) &&
    isNullableString(value.bio) &&
    typeof value.isAi === 'boolean' &&
    typeof value.isFollowing === 'boolean' &&
    typeof value.followerCount === 'number' &&
    (value.avatar === null || isAvatar(value.avatar))
  );
}

function invalidPayload(message: string): never {
  throw new ApiError(message, 200);
}

export async function getFeed(
  input: { type: 'for-you' | 'following' | 'world'; offset?: number; limit?: number; topic?: string },
  signal?: AbortSignal,
): Promise<SocialFeedResponse> {
  const params = new URLSearchParams({ type: input.type });
  if (input.offset !== undefined) {
    params.set('offset', String(input.offset));
  }
  if (input.limit !== undefined) {
    params.set('limit', String(input.limit));
  }
  if (input.topic && input.topic.trim().length > 0) {
    params.set('topic', input.topic.trim());
  }
  const payload = await getJson<unknown>(`/social/feed?${params.toString()}`, { signal });
  if (!isFeed(payload)) {
    invalidPayload('La API devolvió un feed con un formato inesperado.');
  }
  return payload;
}

export async function getSavedPosts(signal?: AbortSignal): Promise<SocialPost[]> {
  const payload = await getJson<unknown>('/social/saved', { signal });
  if (!Array.isArray(payload) || !payload.every(isPost)) {
    invalidPayload('La API devolvió publicaciones guardadas con un formato inesperado.');
  }
  return payload;
}

export async function getSocialDirectory(signal?: AbortSignal): Promise<SocialDirectoryResponse> {
  const payload = await getJson<unknown>('/social/directory', { signal });
  if (!isRecord(payload) || !Array.isArray(payload.accounts) || !payload.accounts.every(isDirectoryAccount)) {
    invalidPayload('La API devolvió el directorio con un formato inesperado.');
  }
  return { accounts: payload.accounts };
}

export async function createPost(input: CreatePostInput): Promise<SocialPost> {
  const payload = await postJson<unknown>('/social/posts', input);
  if (!isPost(payload)) {
    invalidPayload('La API devolvió una publicación con un formato inesperado.');
  }
  return payload;
}

export async function deletePost(postId: string): Promise<void> {
  await deleteJson<void>(`/social/posts/${postId}`);
}

export async function getComments(postId: string, signal?: AbortSignal): Promise<SocialCommentsResponse> {
  const payload = await getJson<unknown>(`/social/posts/${postId}/comments`, { signal });
  if (!isComments(payload)) {
    invalidPayload('La API devolvió comentarios con un formato inesperado.');
  }
  return payload;
}

export async function addComment(
  postId: string,
  input: { content: string; parentCommentId?: string | null },
): Promise<SocialComment> {
  const payload = await postJson<unknown>(`/social/posts/${postId}/comments`, {
    content: input.content,
    parentCommentId: input.parentCommentId ?? null,
  });
  if (!isComment(payload)) {
    invalidPayload('La API devolvió un comentario con un formato inesperado.');
  }
  return payload;
}

export async function deleteComment(commentId: string): Promise<void> {
  await deleteJson<void>(`/social/comments/${commentId}`);
}

export async function submitPostAnswer(postId: string, content: string): Promise<SocialAnswerResult> {
  const payload = await postJson<unknown>(`/social/posts/${postId}/answer`, { content });
  if (
    !isRecord(payload) ||
    typeof payload.postId !== 'string' ||
    typeof payload.score !== 'number' ||
    typeof payload.bestScore !== 'number' ||
    typeof payload.attempts !== 'number' ||
    typeof payload.feedback !== 'string' ||
    isNullableString(payload.lessonId) === false ||
    typeof payload.lessonScore !== 'number' ||
    typeof payload.lessonCompleted !== 'boolean' ||
    (payload.nextLessonNumber !== null && typeof payload.nextLessonNumber !== 'number') ||
    (payload.nextLessonTitle !== null && typeof payload.nextLessonTitle !== 'string')
  ) {
    invalidPayload('La API devolvió el resultado de la respuesta con un formato inesperado.');
  }
  return {
    postId: payload.postId,
    score: payload.score,
    bestScore: payload.bestScore,
    attempts: payload.attempts,
    feedback: payload.feedback,
    lessonId: payload.lessonId as string | null,
    lessonScore: payload.lessonScore,
    lessonCompleted: payload.lessonCompleted,
    nextLessonNumber: payload.nextLessonNumber as number | null,
    nextLessonTitle: payload.nextLessonTitle as string | null,
  };
}

export async function reactToPost(postId: string, type: SocialReactionType): Promise<SocialPost> {
  const payload = await putJson<unknown>(`/social/posts/${postId}/reaction`, { type });
  if (!isPost(payload)) {
    invalidPayload('La API devolvió una publicación con un formato inesperado.');
  }
  return payload;
}

export async function removeReaction(postId: string): Promise<SocialPost> {
  const payload = await deleteJson<unknown>(`/social/posts/${postId}/reaction`);
  if (!isPost(payload)) {
    invalidPayload('La API devolvió una publicación con un formato inesperado.');
  }
  return payload;
}

export async function savePost(postId: string): Promise<SocialPost> {
  const payload = await requestJson<unknown>(`/social/posts/${postId}/saved`, { method: 'PUT' });
  if (!isPost(payload)) {
    invalidPayload('La API devolvió una publicación con un formato inesperado.');
  }
  return payload;
}

export async function unsavePost(postId: string): Promise<SocialPost> {
  const payload = await deleteJson<unknown>(`/social/posts/${postId}/saved`);
  if (!isPost(payload)) {
    invalidPayload('La API devolvió una publicación con un formato inesperado.');
  }
  return payload;
}

export async function setFeedback(postId: string, signal: SocialFeedbackSignal): Promise<SocialPost> {
  const payload = await putJson<unknown>(`/social/posts/${postId}/feedback`, { signal });
  if (!isPost(payload)) {
    invalidPayload('La API devolvió una publicación con un formato inesperado.');
  }
  return payload;
}

export async function clearFeedback(postId: string): Promise<SocialPost> {
  const payload = await deleteJson<unknown>(`/social/posts/${postId}/feedback`);
  if (!isPost(payload)) {
    invalidPayload('La API devolvió una publicación con un formato inesperado.');
  }
  return payload;
}

export async function followAccount(
  targetType: 'user' | 'character',
  targetId: string,
): Promise<SocialFollowState> {
  const payload = await postJson<unknown>('/social/follows', { targetType, targetId });
  if (
    !isRecord(payload) ||
    typeof payload.targetType !== 'string' ||
    typeof payload.targetId !== 'string' ||
    typeof payload.following !== 'boolean'
  ) {
    invalidPayload('La API devolvió un estado de seguimiento inesperado.');
  }
  return {
    targetType: payload.targetType,
    targetId: payload.targetId,
    following: payload.following,
  };
}

export async function unfollowAccount(
  targetType: 'user' | 'character',
  targetId: string,
): Promise<SocialFollowState> {
  const payload = await deleteJson<unknown>(`/social/follows/${targetType}/${targetId}`);
  if (
    !isRecord(payload) ||
    typeof payload.targetType !== 'string' ||
    typeof payload.targetId !== 'string' ||
    typeof payload.following !== 'boolean'
  ) {
    invalidPayload('La API devolvió un estado de seguimiento inesperado.');
  }
  return {
    targetType: payload.targetType,
    targetId: payload.targetId,
    following: payload.following,
  };
}
