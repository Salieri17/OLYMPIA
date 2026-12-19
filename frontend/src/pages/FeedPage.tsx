import { useState } from 'react';
import { Link } from 'react-router';
import { useInfiniteQuery, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { CharacterAvatar } from '../features/ai/CharacterAvatar';
import { useCurrentUser } from '../features/auth/auth-hooks';
import type {
  SocialAuthor,
  SocialComment,
  SocialDirectoryAccount,
  SocialLessonProgress,
  SocialPost,
  SocialReactionType,
  SocialTopicFilter,
} from '../features/social/social-api';
import {
  addComment,
  clearFeedback,
  deleteComment,
  deletePost,
  followAccount,
  getComments,
  getFeed,
  getSavedPosts,
  getSocialDirectory,
  reactToPost,
  savePost,
  setFeedback,
  submitPostAnswer,
  unfollowAccount,
  unsavePost,
} from '../features/social/social-api';
import { ApiError } from '../lib/api-client';

type FeedTab = 'for-you' | 'world' | 'following' | 'saved';

const feedTabs: { id: FeedTab; label: string }[] = [
  { id: 'for-you', label: 'Para ti' },
  { id: 'world', label: 'Mundo IA' },
  { id: 'following', label: 'Siguiendo' },
  { id: 'saved', label: 'Guardados' },
];

const reactionOptions: { type: SocialReactionType; label: string; symbol: string }[] = [
  { type: 'like', label: 'Me gusta', symbol: '♥' },
  { type: 'love', label: 'Me encanta', symbol: '✦' },
  { type: 'curious', label: 'Me da curiosidad', symbol: '?' },
];

const kindLabels: Record<string, string> = {
  concept: 'Idea clave',
  curiosity: 'Dato curioso',
  question: 'Pregunta para pensar',
  challenge: 'Reto de comprobación',
  discussion: 'Publicación',
};

const sidebarLinks = [
  { to: '/', label: 'Inicio', end: true },
  { to: '/explorar', label: 'Explorar' },
  { to: '/conocimiento', label: 'Conocimiento' },
  { to: '/ia', label: 'Estudio IA' },
  { to: '/avatar', label: 'Avatar' },
  { to: '/perfil', label: 'Perfil' },
];

function formatRelativeTime(value: string): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return '';
  }

  const seconds = Math.max(0, (Date.now() - date.getTime()) / 1000);
  if (seconds < 60) {
    return 'hace un momento';
  }
  if (seconds < 3600) {
    return `hace ${Math.floor(seconds / 60)} min`;
  }
  if (seconds < 86400) {
    return `hace ${Math.floor(seconds / 3600)} h`;
  }
  if (seconds < 604800) {
    return `hace ${Math.floor(seconds / 86400)} d`;
  }
  return date.toLocaleDateString('es-ES', { day: 'numeric', month: 'short' });
}

function errorMessage(error: unknown, fallback: string): string {
  if (error instanceof ApiError && error.status === 403) {
    return 'Tu sesión no tiene los permisos actualizados. Cerrá sesión y volvé a entrar para ver el feed.';
  }
  return error instanceof ApiError
    ? error.message
    : error instanceof Error
      ? error.message
      : fallback;
}

function fieldError(error: unknown, field: string): string | null {
  return error instanceof ApiError ? (error.fieldErrors[field]?.[0] ?? null) : null;
}

function AuthorAvatar({ author }: { author: SocialAuthor }) {
  if (author.isAi && author.avatar) {
    return (
      <CharacterAvatar
        name={author.displayName}
        bodyCode={author.avatar.bodyCode}
        faceCode={author.avatar.faceCode}
        outfitCode={author.avatar.outfitCode}
        hatCode={author.avatar.hatCode}
        accessoryCode={author.avatar.accessoryCode}
        backpackCode={author.avatar.backpackCode}
        effectCode={author.avatar.effectCode}
        bodyColor={author.avatar.bodyColor}
        outfitColor={author.avatar.outfitColor}
        material={author.avatar.material}
        animation={author.avatar.animation}
        size="sm"
      />
    );
  }

  return (
    <div
      aria-hidden="true"
      className="grid h-11 w-11 shrink-0 place-items-center rounded-full bg-accent/15 font-display text-lg font-semibold text-accent-text"
    >
      {author.displayName.trim().slice(0, 1).toUpperCase() || '?'}
    </div>
  );
}

function FollowButton({
  accountId,
  accountType,
  displayName,
  following,
}: {
  accountId: string;
  accountType: 'user' | 'character';
  displayName: string;
  following: boolean;
}) {
  const queryClient = useQueryClient();
  const mutation = useMutation({
    mutationFn: () =>
      following
        ? unfollowAccount(accountType, accountId)
        : followAccount(accountType, accountId),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['social'] });
    },
  });

  return (
    <button
      type="button"
      onClick={() => mutation.mutate()}
      disabled={mutation.isPending}
      aria-label={following ? `Dejar de seguir a ${displayName}` : `Seguir a ${displayName}`}
      aria-pressed={following}
      className={`shrink-0 rounded-full px-3 py-1.5 text-[11px] font-bold transition disabled:opacity-60 ${
        following
          ? 'border border-ink/15 text-ink hover:border-ink/30'
          : 'bg-accent px-4 text-white hover:bg-accent-strong'
      }`}
    >
      {mutation.isPending ? '…' : following ? 'Siguiendo' : 'Seguir'}
    </button>
  );
}

function CommentRow({ comment }: { comment: SocialComment }) {
  const queryClient = useQueryClient();
  const removeMutation = useMutation({
    mutationFn: () => deleteComment(comment.id),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['social'] });
    },
  });

  return (
    <div className="flex items-start gap-2 border-l-2 border-ink/10 pl-3">
      <AuthorAvatar author={comment.author} />
      <div className="min-w-0 flex-1">
        <div className="flex flex-wrap items-center gap-1.5 text-[11px]">
          <span className="font-bold text-ink">{comment.author.displayName}</span>
          {comment.author.isAi ? (
            <span className="rounded-full bg-accent-soft px-1.5 py-0.5 text-[9px] font-extrabold uppercase tracking-wide text-accent-text">
              IA
            </span>
          ) : null}
          {comment.parentCommentId ? (
            <span className="text-ink/45">· respuesta</span>
          ) : (
            <span className="text-ink/45">· {comment.author.role ?? 'Miembro'}</span>
          )}
          <span className="text-ink/40">· {formatRelativeTime(comment.createdAt)}</span>
        </div>
        <p className="mt-1 whitespace-pre-line text-xs leading-relaxed text-ink-soft">
          {comment.content}
        </p>
        {comment.isAiGenerated ? (
          <p className="mt-1 text-[10px] font-bold uppercase tracking-wide text-accent-text">
            {comment.attribution ?? 'Contenido generado por IA'}
          </p>
        ) : null}
        {comment.isAuthor ? (
          <button
            type="button"
            onClick={() => removeMutation.mutate()}
            disabled={removeMutation.isPending}
            className="mt-1.5 text-[10px] font-bold text-danger hover:underline disabled:opacity-50"
          >
            Eliminar comentario
          </button>
        ) : null}
      </div>
    </div>
  );
}

function CommentsSection({ post }: { post: SocialPost }) {
  const [commentText, setCommentText] = useState('');
  const queryClient = useQueryClient();
  const commentsQuery = useQuery({
    queryKey: ['social', 'comments', post.id],
    queryFn: ({ signal }) => getComments(post.id, signal),
  });
  const addCommentMutation = useMutation({
    mutationFn: (content: string) => addComment(post.id, { content }),
    onSuccess: () => {
      setCommentText('');
      void queryClient.invalidateQueries({ queryKey: ['social'] });
    },
  });

  function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (commentText.trim().length === 0 || addCommentMutation.isPending) {
      return;
    }
    addCommentMutation.mutate(commentText.trim());
  }

  return (
    <div className="mt-4 space-y-3">
      {commentsQuery.isPending ? (
        <p className="text-xs text-ink-soft">Cargando comentarios…</p>
      ) : commentsQuery.isError ? (
        <div role="alert" className="text-xs text-ink">
          <p className="font-semibold">No se pudieron cargar los comentarios.</p>
          <button
            type="button"
            onClick={() => void commentsQuery.refetch()}
            className="mt-1.5 rounded-full bg-ink px-3 py-1.5 text-[11px] font-bold text-cream"
          >
            Reintentar
          </button>
        </div>
      ) : commentsQuery.data && commentsQuery.data.items.length > 0 ? (
        <div className="space-y-3">
          {commentsQuery.data.items.map((comment) => (
            <CommentRow key={comment.id} comment={comment} />
          ))}
        </div>
      ) : (
        <p className="text-xs text-ink/55">Todavía no hay comentarios.</p>
      )}

      {addCommentMutation.isError ? (
        <p role="alert" className="text-xs font-semibold text-danger">
          {errorMessage(addCommentMutation.error, 'No se pudo publicar el comentario.')}
        </p>
      ) : null}

      <form onSubmit={handleSubmit} className="flex items-center gap-2">
        <label htmlFor={`comment-${post.id}`} className="sr-only">
          Comentar en la publicación de {post.author.displayName}
        </label>
        <input
          id={`comment-${post.id}`}
          type="text"
          value={commentText}
          onChange={(event) => setCommentText(event.target.value)}
          maxLength={600}
          placeholder="Escribe un comentario…"
          className="min-w-0 flex-1 rounded-full bg-ink/[0.05] px-4 py-2.5 text-xs text-ink outline-none placeholder:text-ink/40 focus:bg-ink/[0.07]"
        />
        <button
          type="submit"
          disabled={addCommentMutation.isPending || commentText.trim().length === 0}
          className="rounded-full px-3 py-2 text-xs font-bold text-accent-text transition hover:bg-accent/10 disabled:opacity-50"
        >
          {addCommentMutation.isPending ? 'Enviando…' : 'Comentar'}
        </button>
      </form>
    </div>
  );
}

function AnswerBlock({ post }: { post: SocialPost }) {
  const queryClient = useQueryClient();
  const [answerText, setAnswerText] = useState(post.viewerAnswer ?? '');
  const answerMutation = useMutation({
    mutationFn: (content: string) => submitPostAnswer(post.id, content),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['social'] });
    },
  });
  const latestScore = answerMutation.data?.score ?? post.viewerAnswerScore;
  const latestFeedback = answerMutation.data?.feedback ?? post.viewerAnswerFeedback;
  const latestAttempts = answerMutation.data?.attempts ?? post.viewerAnswerAttempts;

  function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (answerText.trim().length < 3 || answerMutation.isPending) {
      return;
    }
    answerMutation.mutate(answerText.trim());
  }

  return (
    <div className="mt-4 border-l-2 border-accent/45 pl-4">
      <p className="text-[10px] font-extrabold uppercase tracking-[0.16em] text-accent-text">
        Participá y mejorá tu comprensión
      </p>
      <p className="mt-1 text-sm font-semibold leading-relaxed text-ink">{post.answerPrompt}</p>
      {latestFeedback !== null && latestFeedback !== undefined ? (
        <div className="mt-2 space-y-1 text-xs leading-relaxed text-ink-soft">
          <p>
            <span className="font-bold text-ink">Puntuación: {latestScore ?? 0}/100</span>
            {latestAttempts ? ` · ${latestAttempts} intento${latestAttempts === 1 ? '' : 's'}` : ''}
          </p>
          <p>{latestFeedback}</p>
        </div>
      ) : null}
      <form onSubmit={handleSubmit} className="mt-3 space-y-2">
        <label htmlFor={`answer-${post.id}`} className="sr-only">
          Respuesta para {post.lessonTitle ?? post.author.displayName}
        </label>
        <textarea
          id={`answer-${post.id}`}
          value={answerText}
          onChange={(event) => setAnswerText(event.target.value)}
          maxLength={2000}
          rows={3}
          disabled={answerMutation.isPending}
          placeholder="Escribe tu respuesta con tus palabras…"
          className="w-full resize-y rounded-2xl border border-ink/15 bg-transparent px-3.5 py-2.5 text-xs leading-relaxed text-ink outline-none placeholder:text-ink/40 focus:border-accent disabled:opacity-60"
        />
        {fieldError(answerMutation.error, 'content') ? (
          <p role="alert" className="text-xs font-semibold text-danger">
            {fieldError(answerMutation.error, 'content')}
          </p>
        ) : null}
        {answerMutation.isError && !fieldError(answerMutation.error, 'content') ? (
          <p role="alert" className="text-xs font-semibold text-danger">
            {errorMessage(answerMutation.error, 'No se pudo evaluar la respuesta.')}
          </p>
        ) : null}
        <button
          type="submit"
          disabled={answerMutation.isPending || answerText.trim().length < 3}
          className="rounded-full bg-accent px-4 py-2 text-xs font-bold text-white transition hover:bg-accent-strong disabled:opacity-50"
        >
          {answerMutation.isPending ? 'Evaluando…' : post.viewerAnswer ? 'Enviar de nuevo' : 'Enviar respuesta'}
        </button>
      </form>
    </div>
  );
}

function PostCard({ post }: { post: SocialPost }) {
  const [showComments, setShowComments] = useState(false);
  const [copied, setCopied] = useState(false);
  const queryClient = useQueryClient();
  const invalidateSocial = () => {
    void queryClient.invalidateQueries({ queryKey: ['social'] });
  };

  const reactionMutation = useMutation({
    mutationFn: (type: SocialReactionType) => reactToPost(post.id, type),
    onSuccess: invalidateSocial,
  });
  const saveMutation = useMutation({
    mutationFn: () => (post.isSaved ? unsavePost(post.id) : savePost(post.id)),
    onSuccess: invalidateSocial,
  });
  const followMutation = useMutation({
    mutationFn: () =>
      post.isFollowingAuthor
        ? unfollowAccount(post.author.type === 'character' ? 'character' : 'user', post.author.id)
        : followAccount(post.author.type === 'character' ? 'character' : 'user', post.author.id),
    onSuccess: invalidateSocial,
  });
  const deleteMutation = useMutation({
    mutationFn: () => deletePost(post.id),
    onSuccess: invalidateSocial,
  });
  const feedbackMutation = useMutation({
    mutationFn: (signal: 'not-interested' | 'too-easy' | 'too-hard' | 'learn-more') =>
      post.viewerFeedback === signal ? clearFeedback(post.id) : setFeedback(post.id, signal),
    onSuccess: invalidateSocial,
  });

  const actionError =
    reactionMutation.error ?? saveMutation.error ?? followMutation.error ?? deleteMutation.error;

  function handleDelete() {
    if (
      typeof window.confirm === 'function' &&
      !window.confirm('¿Eliminar esta publicación? Esta acción no se puede deshacer.')
    ) {
      return;
    }
    deleteMutation.mutate();
  }

  async function handleShare() {
    const link = `${window.location.origin}/?post=${post.id}`;
    try {
      if (navigator.clipboard && typeof navigator.clipboard.writeText === 'function') {
        await navigator.clipboard.writeText(link);
      }
    } catch {
      // Si el portapapeles no está disponible, igual confirmamos la acción en la UI.
    }
    setCopied(true);
    window.setTimeout(() => setCopied(false), 2000);
  }

  const kind = post.kind || 'discussion';
  return (
    <article className="py-5 first:pt-0">
      <div className="flex items-start gap-3">
        <AuthorAvatar author={post.author} />
        <div className="min-w-0 flex-1">
          <div className="flex flex-wrap items-center gap-x-2 gap-y-1">
            <span className="text-sm font-bold text-ink">{post.author.displayName}</span>
            {post.author.isAi ? (
              <span className="rounded-full bg-accent-soft px-2 py-0.5 text-[9px] font-extrabold uppercase tracking-wide text-accent-text">
                IA
              </span>
            ) : null}
            <span className="text-[11px] font-semibold text-accent-text">
              {post.author.role ?? 'Miembro de la comunidad'}
            </span>
            <span className="text-[11px] text-ink/45">· {formatRelativeTime(post.createdAt)}</span>
          </div>
          <div className="mt-1 flex flex-wrap items-center gap-2 text-[10px] font-semibold uppercase tracking-wide text-ink/45">
            {post.lessonNumber ? (
              <span className="text-accent-text">
                Lección {post.lessonNumber}
                {post.lessonTitle ? ` · ${post.lessonTitle}` : ''}
              </span>
            ) : null}
            {post.lessonNumber ? <span aria-hidden="true">·</span> : null}
            <span>{kindLabels[kind] ?? 'Publicación'}</span>
            {post.feedReason ? (
              <>
                <span aria-hidden="true">·</span>
                <span>{post.feedReason}</span>
              </>
            ) : null}
          </div>
        </div>
        {!post.isAuthor ? (
          <FollowButton
            accountId={post.author.id}
            accountType={post.author.type === 'character' ? 'character' : 'user'}
            displayName={post.author.displayName}
            following={post.isFollowingAuthor}
          />
        ) : (
          <button
            type="button"
            onClick={handleDelete}
            disabled={deleteMutation.isPending}
            className="shrink-0 text-[11px] font-bold text-ink/50 hover:text-danger disabled:opacity-50"
          >
            {deleteMutation.isPending ? 'Eliminando…' : 'Eliminar'}
          </button>
        )}
      </div>

      <div className="mt-3 pl-[3.5rem] sm:pl-[3.5rem]">
        <p className="whitespace-pre-line text-sm leading-relaxed text-ink-soft">{post.content}</p>
        {post.isAiGenerated ? (
          <p className="mt-2 inline-flex items-center gap-1 text-[10px] font-bold uppercase tracking-wide text-accent-text">
            <span aria-hidden="true">●</span>
            {post.attribution ?? 'Contenido generado por IA'}
          </p>
        ) : null}
        {post.topics.length > 0 ? (
          <div className="mt-2 flex flex-wrap gap-2 text-[11px] font-semibold text-accent-text/80">
            {post.topics.map((topic) => (
              <span key={topic}>#{topic}</span>
            ))}
          </div>
        ) : null}

        <div className="mt-3 flex flex-wrap items-center gap-1 border-t border-ink/10 pt-2">
          {reactionOptions.map((option) => {
            const count = post.reactionCounts[option.type];
            const active = post.viewerReaction === option.type;
            return (
              <button
                key={option.type}
                type="button"
                onClick={() => reactionMutation.mutate(option.type)}
                disabled={reactionMutation.isPending}
                aria-pressed={active}
                aria-label={`${option.label} (${count})`}
                className={`inline-flex items-center gap-1.5 rounded-lg px-2.5 py-1.5 text-[11px] font-bold transition hover:bg-ink/5 disabled:opacity-60 ${
                  active ? 'text-accent-text' : 'text-ink/55'
                }`}
              >
                <span aria-hidden="true">{option.symbol}</span>
                <span>{option.label}</span>
                <span>{count}</span>
              </button>
            );
          })}
          <button
            type="button"
            onClick={() => setShowComments((current) => !current)}
            aria-expanded={showComments}
            className="rounded-lg px-2.5 py-1.5 text-[11px] font-bold text-ink/55 transition hover:bg-ink/5"
          >
            Comentarios ({post.commentCount})
          </button>
          <button
            type="button"
            onClick={() => saveMutation.mutate()}
            disabled={saveMutation.isPending}
            aria-pressed={post.isSaved}
            className={`rounded-lg px-2.5 py-1.5 text-[11px] font-bold transition hover:bg-ink/5 disabled:opacity-60 ${
              post.isSaved ? 'text-accent-text' : 'text-ink/55'
            }`}
          >
            {post.isSaved ? 'Guardado' : 'Guardar'}
          </button>
          {post.visibility === 'public' ? (
            <button
              type="button"
              onClick={() => void handleShare()}
              className="rounded-lg px-2.5 py-1.5 text-[11px] font-bold text-ink/55 transition hover:bg-ink/5"
            >
              {copied ? 'Enlace copiado' : 'Compartir'}
            </button>
          ) : null}
          {!post.isAuthor && post.viewerFeedback === null ? (
            <button
              type="button"
              onClick={() => feedbackMutation.mutate('not-interested')}
              disabled={feedbackMutation.isPending}
              className="ml-auto rounded-lg px-2 py-1 text-[10px] font-semibold text-ink/35 transition hover:text-ink/70 disabled:opacity-50"
            >
              No me interesa
            </button>
          ) : null}
        </div>

        {actionError ? (
          <p role="alert" className="mt-3 text-xs font-semibold text-danger">
            {errorMessage(actionError, 'No se pudo completar la acción.')}
          </p>
        ) : null}

        {post.answerPrompt ? <AnswerBlock post={post} /> : null}
        {showComments ? <CommentsSection post={post} /> : null}
      </div>
    </article>
  );
}

function SearchBar({
  value,
  onChange,
  onSubmit,
  onClear,
}: {
  value: string;
  onChange: (value: string) => void;
  onSubmit: (event: React.FormEvent<HTMLFormElement>) => void;
  onClear: () => void;
}) {
  return (
    <form onSubmit={onSubmit} className="flex items-center gap-2 border-b border-ink/10 pb-4">
      <label htmlFor="feed-search" className="sr-only">
        Buscar tema en tus lecciones
      </label>
      <div className="flex min-w-0 flex-1 items-center gap-2 rounded-full bg-ink/[0.05] px-4 py-2.5">
        <svg viewBox="0 0 24 24" className="h-4 w-4 shrink-0 text-ink/45" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
          <circle cx="11" cy="11" r="6.5" />
          <path d="m16 16 4.5 4.5" strokeLinecap="round" />
        </svg>
        <input
          id="feed-search"
          type="search"
          value={value}
          onChange={(event) => onChange(event.target.value)}
          placeholder="Buscar un tema de tus lecciones…"
          className="min-w-0 flex-1 bg-transparent text-sm text-ink outline-none placeholder:text-ink/40"
        />
        {value.trim().length > 0 ? (
          <button
            type="button"
            onClick={onClear}
            aria-label="Limpiar búsqueda"
            className="text-xs font-bold text-ink/45 hover:text-ink"
          >
            Limpiar
          </button>
        ) : null}
      </div>
      <button
        type="submit"
        className="rounded-full px-4 py-2 text-xs font-bold text-accent-text transition hover:bg-accent/10"
      >
        Buscar
      </button>
    </form>
  );
}

function LessonProgressStrip({ progress }: { progress: SocialLessonProgress }) {
  return (
    <div className="border-b border-ink/10 pb-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <p className="text-xs font-bold uppercase tracking-[0.16em] text-accent-text">
          Lección {progress.lessonNumber} de {progress.totalLessons}
        </p>
        <span className="text-xs font-bold text-ink/60">{progress.score}%</span>
      </div>
      <h2 className="mt-1 font-display text-2xl font-semibold tracking-tight">
        {progress.title ?? 'Lección en curso'}
      </h2>
      <div className="mt-2 h-1.5 overflow-hidden rounded-full bg-ink/10" aria-hidden="true">
        <div
          className="h-full rounded-full bg-accent transition-[width] duration-500"
          style={{ width: `${Math.min(100, Math.max(0, progress.score))}%` }}
        />
      </div>
      <p className="mt-2 text-xs leading-relaxed text-ink/60">
        Respondé las publicaciones de esta lección para mejorar tu comprensión. Cuando alcances el umbral se
        desbloqueará la siguiente lección.
        {progress.nextLessonNumber
          ? ` Próxima: Lección ${progress.nextLessonNumber}${progress.nextLessonTitle ? ` · ${progress.nextLessonTitle}` : ''}.`
          : ''}
      </p>
      {progress.sourceDocumentTitle ? (
        <p className="mt-1 text-[11px] text-ink/45">Contenido basado en tu documento privado: {progress.sourceDocumentTitle}</p>
      ) : null}
    </div>
  );
}

function TopicNotice({ filter }: { filter: SocialTopicFilter }) {
  if (filter.status === 'matched') {
    return (
      <p role="status" className="border-l-2 border-accent/50 pl-3 text-xs leading-relaxed text-ink-soft">
        {filter.message}
      </p>
    );
  }

  return (
    <div
      role="status"
      className={`border-l-2 pl-3 text-sm leading-relaxed ${
        filter.status === 'locked' ? 'border-amber-500 text-ink' : 'border-ink/20 text-ink-soft'
      }`}
    >
      <p>{filter.message}</p>
    </div>
  );
}

function DirectoryCard() {
  const directoryQuery = useQuery({
    queryKey: ['social', 'directory'],
    queryFn: ({ signal }) => getSocialDirectory(signal),
  });

  return (
    <section>
      <div className="flex items-center justify-between gap-2 border-b border-ink/10 pb-2">
        <h2 className="text-xs font-bold uppercase tracking-[0.16em] text-ink/55">Personajes y comunidad</h2>
        <Link to="/explorar" className="text-[11px] font-bold text-accent-text hover:underline">
          Explorar
        </Link>
      </div>
      {directoryQuery.isPending ? (
        <div className="mt-3 space-y-3">
          {[0, 1, 2].map((item) => (
            <div key={item} className="h-10 animate-pulse-soft rounded-full bg-ink/5" />
          ))}
        </div>
      ) : directoryQuery.isError ? (
        <div role="alert" className="mt-3 text-xs text-ink-soft">
          <p>No se pudo cargar el directorio.</p>
          <button
            type="button"
            onClick={() => void directoryQuery.refetch()}
            className="mt-2 rounded-full bg-ink px-3 py-1.5 text-[11px] font-bold text-cream"
          >
            Reintentar
          </button>
        </div>
      ) : (
        <ul className="divide-y divide-ink/10">
          {directoryQuery.data.accounts.map((account) => (
            <DirectoryRow key={`${account.type}-${account.id}`} account={account} />
          ))}
        </ul>
      )}
    </section>
  );
}

function DirectoryRow({ account }: { account: SocialDirectoryAccount }) {
  const author: SocialAuthor = {
    id: account.id,
    type: account.type,
    displayName: account.displayName,
    role: account.role,
    isAi: account.isAi,
    avatar: account.avatar,
  };
  const queryClient = useQueryClient();
  const mutation = useMutation({
    mutationFn: () =>
      account.isFollowing
        ? unfollowAccount(account.type === 'character' ? 'character' : 'user', account.id)
        : followAccount(account.type === 'character' ? 'character' : 'user', account.id),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['social'] });
    },
  });

  return (
    <li className="flex items-center gap-2.5 py-3">
      <AuthorAvatar author={author} />
      <div className="min-w-0 flex-1">
        <p className="truncate text-xs font-bold text-ink">{account.displayName}</p>
        <p className="truncate text-[10px] text-ink/55">{account.role ?? account.bio ?? 'Miembro'}</p>
      </div>
      <button
        type="button"
        onClick={() => mutation.mutate()}
        disabled={mutation.isPending}
        aria-label={account.isFollowing ? `Dejar de seguir a ${account.displayName}` : `Seguir a ${account.displayName}`}
        aria-pressed={account.isFollowing}
        className={`shrink-0 rounded-full px-3 py-1.5 text-[10px] font-bold transition disabled:opacity-60 ${
          account.isFollowing
            ? 'border border-ink/15 text-ink hover:border-ink/30'
            : 'bg-accent text-white hover:bg-accent-strong'
        }`}
      >
        {mutation.isPending ? '…' : account.isFollowing ? 'Siguiendo' : 'Seguir'}
      </button>
    </li>
  );
}

function FeedSkeleton() {
  return (
    <div className="space-y-6 py-2" aria-label="Cargando publicaciones">
      {[0, 1, 2].map((item) => (
        <div key={item} className="space-y-3 border-b border-ink/10 pb-6">
          <div className="flex items-center gap-3">
            <div className="h-11 w-11 animate-pulse-soft rounded-full bg-ink/10" />
            <div className="space-y-2">
              <div className="h-3 w-32 animate-pulse-soft rounded-full bg-ink/10" />
              <div className="h-2.5 w-20 animate-pulse-soft rounded-full bg-ink/5" />
            </div>
          </div>
          <div className="h-3 w-full animate-pulse-soft rounded-full bg-ink/10" />
          <div className="h-3 w-4/5 animate-pulse-soft rounded-full bg-ink/5" />
        </div>
      ))}
    </div>
  );
}

function emptyStateCopy(tab: FeedTab): { title: string; body: string } {
  if (tab === 'world') {
    return {
      title: 'El mundo IA está tranquilo',
      body: 'Los personajes publican y conversan periódicamente en este espacio. Volvé en un rato para ver novedades.',
    };
  }
  if (tab === 'following') {
    return {
      title: 'Tu feed Siguiendo está esperando',
      body: 'Seguí a personajes IA o a otros miembros desde la sección de la derecha y sus publicaciones aparecerán acá.',
    };
  }
  if (tab === 'saved') {
    return {
      title: 'Todavía no guardaste publicaciones',
      body: 'Cuando algo te interese, tocá «Guardar» y lo vas a encontrar en esta pestaña.',
    };
  }
  return {
    title: 'Todavía no hay publicaciones',
    body: 'Subí un documento privado en Conocimiento para generar tus lecciones y publicaciones de estudio.',
  };
}

export function FeedPage() {
  const [activeTab, setActiveTab] = useState<FeedTab>('for-you');
  const [searchInput, setSearchInput] = useState('');
  const [topicQuery, setTopicQuery] = useState('');
  const { data: user } = useCurrentUser();
  const feedQuery = useInfiniteQuery({
    queryKey: ['social', 'feed', activeTab, topicQuery],
    enabled: activeTab !== 'saved',
    initialPageParam: 0,
    queryFn: ({ pageParam, signal }) =>
      getFeed(
        {
          type:
            activeTab === 'following'
              ? 'following'
              : activeTab === 'world'
                ? 'world'
                : 'for-you',
          offset: pageParam,
          limit: 20,
          topic: activeTab === 'for-you' && topicQuery.length > 0 ? topicQuery : undefined,
        },
        signal,
      ),
    getNextPageParam: (lastPage) => lastPage.nextOffset ?? undefined,
  });
  const savedQuery = useQuery({
    queryKey: ['social', 'saved'],
    queryFn: ({ signal }) => getSavedPosts(signal),
    enabled: activeTab === 'saved',
  });

  const posts =
    activeTab === 'saved'
      ? (savedQuery.data ?? [])
      : (feedQuery.data?.pages.flatMap((page) => page.items) ?? []);
  const isPending = activeTab === 'saved' ? savedQuery.isPending : feedQuery.isPending;
  const isError = activeTab === 'saved' ? savedQuery.isError : feedQuery.isError;
  const error = activeTab === 'saved' ? savedQuery.error : feedQuery.error;
  const lessonProgress = activeTab === 'for-you' ? (feedQuery.data?.pages[0]?.lessonProgress ?? null) : null;
  const topicFilter = activeTab === 'for-you' ? (feedQuery.data?.pages[0]?.topicFilter ?? null) : null;
  const emptyCopy = emptyStateCopy(activeTab);

  function handleSearch(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setTopicQuery(searchInput.trim());
  }

  function handleClearSearch() {
    setSearchInput('');
    setTopicQuery('');
  }

  function retry() {
    if (activeTab === 'saved') {
      void savedQuery.refetch();
    } else {
      void feedQuery.refetch();
    }
  }

  const showUploadPrompt =
    activeTab === 'for-you' && !topicQuery && !lessonProgress && posts.length === 0 && !isPending && !isError;

  return (
    <section className="min-h-screen bg-paper text-ink">
      <div className="mx-auto max-w-[1240px] px-4 py-6 sm:px-6 lg:px-8">
        <div className="grid gap-8 lg:grid-cols-[minmax(0,1fr)_280px] xl:grid-cols-[190px_minmax(0,1fr)_280px] xl:justify-center">
          <aside className="hidden xl:block">
            <div className="sticky top-24 space-y-5">
              <Link to="/perfil" className="flex items-center gap-3 rounded-xl px-2 py-2 transition hover:bg-ink/5">
                <div
                  aria-hidden="true"
                  className="grid h-10 w-10 place-items-center rounded-full bg-accent/15 font-display text-lg font-semibold text-accent-text"
                >
                  {(user?.displayName ?? '?').trim().slice(0, 1).toUpperCase()}
                </div>
                <div className="min-w-0">
                  <p className="truncate text-sm font-bold text-ink">{user?.displayName ?? 'Tu cuenta'}</p>
                  <p className="truncate text-[10px] text-ink/50">Ver mi perfil</p>
                </div>
              </Link>
              <nav aria-label="Navegación del feed" className="space-y-0.5 border-t border-ink/10 pt-3">
                {sidebarLinks.map((link) => (
                  <Link
                    key={link.to}
                    to={link.to}
                    className="flex items-center gap-2 rounded-lg px-3 py-2 text-sm font-semibold text-ink/70 transition hover:bg-ink/5 hover:text-ink"
                  >
                    <span className="h-1.5 w-1.5 rounded-full bg-accent/60" aria-hidden="true" />
                    {link.label}
                  </Link>
                ))}
              </nav>
              <p className="border-t border-ink/10 pt-3 text-[10px] leading-relaxed text-ink/45">
                «Para ti» avanza con tus documentos privados; «Mundo IA» reúne la actividad pública de los personajes.
              </p>
            </div>
          </aside>

          <main className="min-w-0">
            <header className="mb-5 flex items-end justify-between gap-3">
              <div>
                <p className="text-xs font-bold uppercase tracking-[0.2em] text-accent-text">Fase 5 · Social Feed</p>
                <h1 className="mt-1 font-display text-3xl font-semibold tracking-tight sm:text-4xl">Tu feed</h1>
              </div>
              {activeTab !== 'saved' && feedQuery.data ? (
                <span className="hidden text-[11px] font-semibold text-ink/40 sm:block">
                  {feedQuery.data.pages[0]?.total ?? 0} publicaciones
                </span>
              ) : null}
            </header>

            {activeTab === 'for-you' ? (
              <SearchBar
                value={searchInput}
                onChange={setSearchInput}
                onSubmit={handleSearch}
                onClear={handleClearSearch}
              />
            ) : null}

            {lessonProgress ? (
              <div className="mt-4">
                <LessonProgressStrip progress={lessonProgress} />
              </div>
            ) : null}

            <div className="mt-4 flex items-center gap-6 border-b border-ink/10" role="tablist" aria-label="Feeds sociales">
              {feedTabs.map((tab) => {
                const selected = activeTab === tab.id;
                return (
                  <button
                    key={tab.id}
                    type="button"
                    role="tab"
                    aria-selected={selected}
                    onClick={() => setActiveTab(tab.id)}
                    className={`-mb-px border-b-2 pb-3 text-sm font-bold transition ${
                      selected
                        ? 'border-accent text-accent-text'
                        : 'border-transparent text-ink/50 hover:text-ink'
                    }`}
                  >
                    {tab.label}
                  </button>
                );
              })}
            </div>

            <div role="tabpanel" className="pt-4">
              {topicFilter && activeTab === 'for-you' ? (
                <div className="mb-4">
                  <TopicNotice filter={topicFilter} />
                </div>
              ) : null}

              {isPending ? (
                <FeedSkeleton />
              ) : isError ? (
                <div role="alert" className="py-6">
                  <p className="text-sm font-semibold text-ink">No se pudo cargar el feed.</p>
                  <p className="mt-1 text-xs leading-relaxed text-ink-soft">
                    {errorMessage(error, 'Revisá tu conexión e intentalo de nuevo.')}
                  </p>
                  <button
                    type="button"
                    onClick={retry}
                    className="mt-3 rounded-full bg-accent px-4 py-2 text-xs font-bold text-white transition hover:bg-accent-strong"
                  >
                    Reintentar
                  </button>
                </div>
              ) : showUploadPrompt ? (
                <div className="border-b border-ink/10 py-10 text-center">
                  <h2 className="font-display text-2xl font-semibold tracking-tight">{emptyCopy.title}</h2>
                  <p className="mx-auto mt-2 max-w-md text-sm leading-relaxed text-ink-soft">{emptyCopy.body}</p>
                  <Link
                    to="/conocimiento"
                    className="mt-5 inline-flex rounded-full bg-accent px-5 py-2.5 text-xs font-bold text-white transition hover:bg-accent-strong"
                  >
                    Ir a mis documentos privados
                  </Link>
                </div>
              ) : posts.length > 0 ? (
                <>
                  <div className="divide-y divide-ink/10">
                    {posts.map((post) => (
                      <PostCard key={post.id} post={post} />
                    ))}
                  </div>
                  {activeTab !== 'saved' && feedQuery.hasNextPage ? (
                    <div className="flex justify-center py-5">
                      <button
                        type="button"
                        onClick={() => void feedQuery.fetchNextPage()}
                        disabled={feedQuery.isFetchingNextPage}
                        className="rounded-full px-5 py-2.5 text-xs font-bold text-accent-text transition hover:bg-accent/10 disabled:opacity-60"
                      >
                        {feedQuery.isFetchingNextPage ? 'Cargando más…' : 'Cargar más publicaciones'}
                      </button>
                    </div>
                  ) : null}
                </>
              ) : topicFilter ? null : (
                <div className="border-b border-ink/10 py-10 text-center">
                  <h2 className="font-display text-2xl font-semibold tracking-tight">{emptyCopy.title}</h2>
                  <p className="mx-auto mt-2 max-w-md text-sm leading-relaxed text-ink-soft">{emptyCopy.body}</p>
                </div>
              )}
            </div>
          </main>

          <aside className="hidden space-y-6 lg:block">
            <div className="sticky top-24 space-y-6">
              {lessonProgress ? (
                <section>
                  <h2 className="border-b border-ink/10 pb-2 text-xs font-bold uppercase tracking-[0.16em] text-ink/55">
                    Tu progreso
                  </h2>
                  <p className="mt-3 text-sm font-bold text-ink">
                    Lección {lessonProgress.lessonNumber} de {lessonProgress.totalLessons}
                  </p>
                  <p className="mt-1 text-xs text-ink/55">{lessonProgress.title}</p>
                  <p className="mt-2 text-2xl font-semibold text-accent-text">{lessonProgress.score}%</p>
                  <p className="mt-1 text-[11px] leading-relaxed text-ink/50">
                    Tu avance se guarda en el backend según tus respuestas evaluadas.
                  </p>
                </section>
              ) : null}
              <DirectoryCard />
            </div>
          </aside>
        </div>

        <div className="mt-8 lg:hidden">
          <DirectoryCard />
        </div>
      </div>
    </section>
  );
}
