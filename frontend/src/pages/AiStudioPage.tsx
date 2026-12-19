import { useEffect, useRef, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import type {
  AiCharacter,
  ChatResponse,
  Conversation,
  ConversationMessage,
  QuizResponse,
} from '../features/ai/ai-api';
import {
  chatWithCharacter,
  clearConversation,
  generateExplanation,
  generateQuiz,
  getAiCharacters,
  getConversation,
} from '../features/ai/ai-api';
import { CharacterAvatar } from '../features/ai/CharacterAvatar';
import { getKnowledgeDocuments } from '../features/knowledge/knowledge-api';
import { ApiError } from '../lib/api-client';

type StudioTab = 'explain' | 'quiz' | 'characters';

const TYPING_MIN_DELAY_MS = 1000;
const REVEAL_TICK_MS = 24;
const MAX_REVEAL_TICKS = 60;

interface PendingChat {
  characterId: string;
  userText: string;
  baseMessages: ConversationMessage[];
  phase: 'thinking' | 'streaming';
  reply: string;
  visibleCount: number;
}

function prefersReducedMotion(): boolean {
  return (
    typeof window.matchMedia === 'function' &&
    window.matchMedia('(prefers-reduced-motion: reduce)').matches
  );
}

function TypingIndicator({ characterName }: { characterName: string }) {
  return (
    <div
      role="status"
      aria-live="polite"
      className="max-w-[90%] rounded-2xl border border-ink/10 bg-paper/65 px-4 py-3 text-ink"
    >
      <p className="mb-1 text-[10px] font-extrabold uppercase tracking-wide text-accent-text">
        {characterName} · IA
      </p>
      <span className="sr-only">{characterName} está escribiendo…</span>
      <span className="flex items-center gap-1.5 py-1" aria-hidden="true">
        <span className="h-2 w-2 rounded-full bg-accent/70 motion-safe:animate-bounce [animation-delay:-0.3s]" />
        <span className="h-2 w-2 rounded-full bg-accent/70 motion-safe:animate-bounce [animation-delay:-0.15s]" />
        <span className="h-2 w-2 rounded-full bg-accent/70 motion-safe:animate-bounce" />
      </span>
    </div>
  );
}

const tabs: { id: StudioTab; label: string }[] = [
  { id: 'explain', label: 'Explicaciones' },
  { id: 'quiz', label: 'Quizzes' },
  { id: 'characters', label: 'Personajes IA' },
];

const levelOptions = [
  { value: 'basico', label: 'Básico' },
  { value: 'intermedio', label: 'Intermedio' },
  { value: 'avanzado', label: 'Avanzado' },
];

const relationshipLabels: Record<string, string> = {
  nuevo: 'Nuevo',
  conocido: 'Conocido',
  cercano: 'Cercano',
  'de-confianza': 'De confianza',
};

function ApiErrorAlert({ error, fallback }: { error: unknown; fallback: string }) {
  if (!error) {
    return null;
  }

  const message =
    error instanceof ApiError
      ? error.message
      : error instanceof Error
        ? error.message
        : fallback;
  return (
    <p role="alert" className="rounded-2xl border border-danger/40 bg-danger/10 px-4 py-3 text-sm font-semibold text-ink">
      {message}
    </p>
  );
}

function fieldError(error: unknown, field: string): string | null {
  return error instanceof ApiError ? (error.fieldErrors[field]?.[0] ?? null) : null;
}

function AiAttribution({ attribution }: { attribution: string }) {
  return (
    <span className="inline-flex items-center gap-1.5 rounded-full bg-accent-soft px-2.5 py-1 text-[10px] font-extrabold uppercase tracking-wide text-accent-text">
      <span className="h-1.5 w-1.5 rounded-full bg-accent" aria-hidden="true" />
      {attribution}
    </span>
  );
}

function KnowledgeDocumentSelect({
  value,
  onChange,
  options,
  id,
}: {
  value: string;
  onChange: (value: string) => void;
  options: { id: string; title: string }[];
  id: string;
}) {
  return (
    <div>
      <label htmlFor={id} className="block text-sm font-bold text-ink">
        Documento de apoyo <span className="font-normal text-ink/55">(opcional)</span>
      </label>
      <select
        id={id}
        value={value}
        onChange={(event) => onChange(event.target.value)}
        className="mt-2 w-full rounded-2xl border border-ink/15 bg-paper/60 px-4 py-3 text-sm text-ink outline-none focus:border-accent"
      >
        <option value="">Sin documento</option>
        {options.map((document) => (
          <option key={document.id} value={document.id}>
            {document.title}
          </option>
        ))}
      </select>
    </div>
  );
}

function ExplanationTab({ documents }: { documents: { id: string; title: string }[] }) {
  const [topic, setTopic] = useState('');
  const [documentId, setDocumentId] = useState('');
  const [level, setLevel] = useState('intermedio');
  const mutation = useMutation({ mutationFn: generateExplanation });

  function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    mutation.mutate({ topic, documentId: documentId || null, level });
  }

  return (
    <div className="grid gap-6 lg:grid-cols-[0.9fr_1.1fr] lg:items-start">
      <form onSubmit={handleSubmit} className="rounded-[2rem] border border-ink/10 bg-panel/85 p-6 shadow-soft sm:p-8">
        <p className="text-xs font-bold uppercase tracking-[0.2em] text-accent-text">Explicación educativa</p>
        <h2 className="mt-1 font-display text-2xl font-semibold tracking-tight">Pide una idea clara</h2>
        <p className="mt-2 text-xs leading-relaxed text-ink/65">
          La explicación se genera con el proveedor configurado y siempre lleva etiqueta visible de IA.
          Si eliges un documento, se usan fragmentos de tus documentos privados como apoyo.
        </p>
        <div className="mt-5 space-y-4">
          <div>
            <label htmlFor="ai-explain-topic" className="block text-sm font-bold text-ink">
              Tema
            </label>
            <input
              id="ai-explain-topic"
              type="text"
              value={topic}
              onChange={(event) => setTopic(event.target.value)}
              maxLength={300}
              aria-invalid={fieldError(mutation.error, 'topic') ? true : undefined}
              className="mt-2 w-full rounded-2xl border border-ink/15 bg-paper/60 px-4 py-3 text-sm text-ink outline-none focus:border-accent"
              placeholder="Ej.: agujeros negros, fotosíntesis, integrales"
            />
            {fieldError(mutation.error, 'topic') ? (
              <p role="alert" className="mt-2 text-xs font-semibold text-danger">
                {fieldError(mutation.error, 'topic')}
              </p>
            ) : null}
          </div>
          <KnowledgeDocumentSelect id="ai-explain-document" value={documentId} onChange={setDocumentId} options={documents} />
          <div>
            <label htmlFor="ai-explain-level" className="block text-sm font-bold text-ink">
              Nivel
            </label>
            <select
              id="ai-explain-level"
              value={level}
              onChange={(event) => setLevel(event.target.value)}
              className="mt-2 w-full rounded-2xl border border-ink/15 bg-paper/60 px-4 py-3 text-sm text-ink outline-none focus:border-accent"
            >
              {levelOptions.map((option) => (
                <option key={option.value} value={option.value}>
                  {option.label}
                </option>
              ))}
            </select>
          </div>
          <button
            type="submit"
            disabled={mutation.isPending}
            className="w-full rounded-full bg-accent px-5 py-3 text-sm font-bold text-white transition hover:bg-accent-strong disabled:opacity-60"
          >
            {mutation.isPending ? 'Generando…' : 'Generar explicación'}
          </button>
        </div>
      </form>

      <div className="rounded-[2rem] border border-ink/10 bg-panel/85 p-6 shadow-soft sm:p-8" aria-live="polite">
        {mutation.isPending ? (
          <p className="text-sm font-semibold text-ink-soft">Preparando la explicación…</p>
        ) : mutation.isError ? (
          <div className="space-y-3">
            <ApiErrorAlert error={mutation.error} fallback="No se pudo generar la explicación." />
            {['topic', 'level', 'documentId'].map((field) =>
              fieldError(mutation.error, field) ? (
                <p key={field} className="text-xs font-semibold text-danger">
                  {fieldError(mutation.error, field)}
                </p>
              ) : null,
            )}
          </div>
        ) : mutation.data ? (
          <article className="space-y-4">
            <div className="flex flex-wrap items-center gap-2">
              <AiAttribution attribution={mutation.data.attribution} />
              <span className="rounded-full border border-ink/10 px-2.5 py-1 text-[10px] font-bold uppercase tracking-wide text-ink/60">
                {mutation.data.level}
              </span>
            </div>
            <h2 className="font-display text-3xl font-semibold tracking-tight">{mutation.data.title}</h2>
            <p className="whitespace-pre-line text-sm leading-relaxed text-ink-soft">{mutation.data.explanation}</p>
            <div>
              <h3 className="text-sm font-bold text-ink">Puntos clave</h3>
              <ul className="mt-2 list-disc space-y-1 pl-5 text-sm text-ink-soft">
                {mutation.data.keyPoints.map((point) => (
                  <li key={point}>{point}</li>
                ))}
              </ul>
            </div>
            {mutation.data.sources.length > 0 ? (
              <div>
                <h3 className="text-sm font-bold text-ink">Fuentes privadas usadas</h3>
                <ul className="mt-2 flex flex-wrap gap-2">
                  {mutation.data.sources.map((source) => (
                    <li key={source.documentId} className="rounded-full border border-ink/10 bg-paper/60 px-3 py-1 text-xs text-ink/70">
                      {source.documentTitle}
                    </li>
                  ))}
                </ul>
              </div>
            ) : null}
            <p className="text-[11px] text-ink/50">
              {mutation.data.provider} · {mutation.data.model}
            </p>
          </article>
        ) : (
          <p className="rounded-2xl border border-dashed border-ink/15 px-4 py-6 text-sm text-ink-soft">
            Elige un tema (y opcionalmente un documento) para generar una explicación.
          </p>
        )}
      </div>
    </div>
  );
}

function QuizTab({ documents }: { documents: { id: string; title: string }[] }) {
  const [topic, setTopic] = useState('');
  const [documentId, setDocumentId] = useState('');
  const [level, setLevel] = useState('intermedio');
  const [questionCount, setQuestionCount] = useState(3);
  const [answers, setAnswers] = useState<Record<number, number>>({});
  const [submitted, setSubmitted] = useState(false);
  const mutation = useMutation({
    mutationFn: generateQuiz,
    onSuccess: () => {
      setAnswers({});
      setSubmitted(false);
    },
  });
  const quiz: QuizResponse | undefined = mutation.data;
  const score = quiz
    ? quiz.questions.reduce((total, question, index) => total + (answers[index] === question.correctIndex ? 1 : 0), 0)
    : 0;

  function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    mutation.mutate({ topic, documentId: documentId || null, level, questionCount });
  }

  return (
    <div className="space-y-6">
      <form onSubmit={handleSubmit} className="rounded-[2rem] border border-ink/10 bg-panel/85 p-6 shadow-soft sm:p-8">
        <p className="text-xs font-bold uppercase tracking-[0.2em] text-accent-text">Quiz generado y validado</p>
        <h2 className="mt-1 font-display text-2xl font-semibold tracking-tight">Pon a prueba lo que sabes</h2>
        <div className="mt-5 grid gap-4 sm:grid-cols-2">
          <div>
            <label htmlFor="ai-quiz-topic" className="block text-sm font-bold text-ink">
              Tema
            </label>
            <input
              id="ai-quiz-topic"
              type="text"
              value={topic}
              onChange={(event) => setTopic(event.target.value)}
              maxLength={300}
              aria-invalid={fieldError(mutation.error, 'topic') ? true : undefined}
              className="mt-2 w-full rounded-2xl border border-ink/15 bg-paper/60 px-4 py-3 text-sm text-ink outline-none focus:border-accent"
              placeholder="Ej.: sistema solar, células"
            />
            {fieldError(mutation.error, 'topic') ? (
              <p role="alert" className="mt-2 text-xs font-semibold text-danger">
                {fieldError(mutation.error, 'topic')}
              </p>
            ) : null}
          </div>
          <KnowledgeDocumentSelect id="ai-quiz-document" value={documentId} onChange={setDocumentId} options={documents} />
          <div>
            <label htmlFor="ai-quiz-level" className="block text-sm font-bold text-ink">
              Dificultad
            </label>
            <select
              id="ai-quiz-level"
              value={level}
              onChange={(event) => setLevel(event.target.value)}
              className="mt-2 w-full rounded-2xl border border-ink/15 bg-paper/60 px-4 py-3 text-sm text-ink outline-none focus:border-accent"
            >
              {levelOptions.map((option) => (
                <option key={option.value} value={option.value}>
                  {option.label}
                </option>
              ))}
            </select>
          </div>
          <div>
            <label htmlFor="ai-quiz-count" className="block text-sm font-bold text-ink">
              Número de preguntas
            </label>
            <select
              id="ai-quiz-count"
              value={questionCount}
              onChange={(event) => setQuestionCount(Number(event.target.value))}
              className="mt-2 w-full rounded-2xl border border-ink/15 bg-paper/60 px-4 py-3 text-sm text-ink outline-none focus:border-accent"
            >
              {[1, 2, 3, 4, 5].map((count) => (
                <option key={count} value={count}>
                  {count}
                </option>
              ))}
            </select>
          </div>
        </div>
        <button
          type="submit"
          disabled={mutation.isPending}
          className="mt-5 rounded-full bg-accent px-6 py-3 text-sm font-bold text-white transition hover:bg-accent-strong disabled:opacity-60"
        >
          {mutation.isPending ? 'Generando…' : 'Generar quiz'}
        </button>
      </form>

      {mutation.isError ? (
        <div className="rounded-[2rem] border border-danger/40 bg-panel/85 p-6">
          <ApiErrorAlert error={mutation.error} fallback="No se pudo generar el quiz." />
        </div>
      ) : null}

      {mutation.isPending ? (
        <p className="text-sm font-semibold text-ink-soft" role="status">
          Creando preguntas y validando su estructura…
        </p>
      ) : null}

      {quiz ? (
        <article className="rounded-[2rem] border border-ink/10 bg-panel/85 p-6 shadow-soft sm:p-8">
          <div className="flex flex-wrap items-center justify-between gap-3">
            <div>
              <AiAttribution attribution={quiz.attribution} />
              <h2 className="mt-2 font-display text-3xl font-semibold tracking-tight">{quiz.title}</h2>
            </div>
            <span className="rounded-full border border-ink/10 bg-paper/70 px-3 py-1 text-xs font-bold text-ink/65">
              {quiz.difficulty} · {quiz.questions.length} preguntas
            </span>
          </div>

          <ol className="mt-6 space-y-5">
            {quiz.questions.map((question, questionIndex) => (
              <li key={`${question.prompt}-${questionIndex}`} className="rounded-2xl border border-ink/10 bg-paper/55 p-5">
                <fieldset>
                  <legend className="text-sm font-bold text-ink">
                    {questionIndex + 1}. {question.prompt}
                  </legend>
                  <div className="mt-3 space-y-2">
                    {question.options.map((option, optionIndex) => {
                      const selected = answers[questionIndex] === optionIndex;
                      const isCorrect = submitted && optionIndex === question.correctIndex;
                      const isWrong = submitted && selected && optionIndex !== question.correctIndex;
                      return (
                        <label
                          key={`${optionIndex}-${option}`}
                          className={`flex cursor-pointer items-start gap-2 rounded-xl border px-3 py-2 text-sm transition ${
                            isCorrect
                              ? 'border-success bg-success/20 text-ink'
                              : isWrong
                                ? 'border-danger bg-danger/15 text-ink'
                                : selected
                                  ? 'border-accent bg-accent/10 text-ink'
                                  : 'border-ink/10 bg-panel/60 text-ink-soft hover:border-ink/25'
                          }`}
                        >
                          <input
                            type="radio"
                            name={`question-${questionIndex}`}
                            checked={selected}
                            disabled={submitted}
                            onChange={() =>
                              setAnswers((current) => ({ ...current, [questionIndex]: optionIndex }))
                            }
                            className="mt-1"
                          />
                          <span>{option}</span>
                        </label>
                      );
                    })}
                  </div>
                </fieldset>
                {submitted ? (
                  <p className="mt-3 text-xs leading-relaxed text-ink-soft">
                    <strong className="text-ink">Explicación:</strong> {question.explanation}
                  </p>
                ) : null}
              </li>
            ))}
          </ol>

          <div className="mt-6 flex flex-wrap items-center gap-3 border-t border-ink/10 pt-5">
            {submitted ? (
              <p role="status" className="text-sm font-bold text-ink">
                Resultado: {score}/{quiz.questions.length} correctas
              </p>
            ) : (
              <button
                type="button"
                onClick={() => setSubmitted(true)}
                className="rounded-full bg-ink px-5 py-2.5 text-sm font-bold text-cream transition hover:bg-accent hover:text-white"
              >
                Corregir respuestas
              </button>
            )}
            <button
              type="button"
              onClick={() => {
                mutation.reset();
                setAnswers({});
                setSubmitted(false);
              }}
              className="rounded-full border border-ink/15 px-5 py-2.5 text-sm font-bold text-ink transition hover:border-ink/30"
            >
              Limpiar quiz
            </button>
            <span className="text-[11px] text-ink/50">
              {quiz.provider} · {quiz.model}
            </span>
          </div>
        </article>
      ) : null}
    </div>
  );
}

function CharactersTab() {
  const queryClient = useQueryClient();
  const [selectedId, setSelectedId] = useState<string | undefined>(undefined);
  const [message, setMessage] = useState('');
  const [pendingChat, setPendingChat] = useState<PendingChat | null>(null);
  const activeCharacterIdRef = useRef<string | undefined>(undefined);
  const typingTimeoutRef = useRef<number | null>(null);
  const refreshPromiseRef = useRef<Promise<unknown> | null>(null);
  const chatScrollRef = useRef<HTMLDivElement | null>(null);
  const charactersQuery = useQuery({
    queryKey: ['ai', 'characters'],
    queryFn: ({ signal }) => getAiCharacters(signal),
  });
  const characters = charactersQuery.data ?? [];
  const selectedCharacter: AiCharacter | undefined =
    characters.find((character) => character.id === selectedId) ?? characters[0];
  const conversationQuery = useQuery({
    queryKey: ['ai', 'conversation', selectedCharacter?.id],
    queryFn: ({ signal }) => getConversation(selectedCharacter!.id, signal),
    enabled: Boolean(selectedCharacter),
  });

  const chatMutation = useMutation({
    mutationFn: (payload: { characterId: string; text: string }) =>
      chatWithCharacter(payload.characterId, payload.text),
  });

  const clearMutation = useMutation({
    mutationFn: (characterId: string) => clearConversation(characterId),
    onSuccess: (_data, characterId) => {
      setPendingChat(null);
      void queryClient.invalidateQueries({ queryKey: ['ai', 'conversation', characterId] });
    },
  });

  useEffect(() => {
    return () => {
      if (typingTimeoutRef.current !== null) {
        window.clearTimeout(typingTimeoutRef.current);
      }
    };
  }, []);

  useEffect(() => {
    activeCharacterIdRef.current = selectedCharacter?.id;
  }, [selectedCharacter?.id]);

  const pendingPhase = pendingChat?.phase;
  const pendingReply = pendingChat?.reply ?? '';
  const pendingCharacterId = pendingChat?.characterId;

  useEffect(() => {
    if (pendingPhase !== 'streaming' || !pendingReply || prefersReducedMotion()) {
      return;
    }

    const totalTicks = Math.min(MAX_REVEAL_TICKS, Math.max(12, Math.ceil(pendingReply.length / 2)));
    const chunkSize = Math.max(1, Math.ceil(pendingReply.length / totalTicks));
    const interval = window.setInterval(() => {
      setPendingChat((current) => {
        if (!current || current.phase !== 'streaming') {
          return current;
        }
        const next = Math.min(current.reply.length, current.visibleCount + chunkSize);
        if (next >= current.reply.length) {
          window.clearInterval(interval);
        }
        return { ...current, visibleCount: next };
      });
    }, REVEAL_TICK_MS);

    return () => window.clearInterval(interval);
  }, [pendingPhase, pendingReply, pendingCharacterId]);

  useEffect(() => {
    if (
      !pendingChat ||
      pendingChat.phase !== 'streaming' ||
      pendingChat.reply.length === 0 ||
      pendingChat.visibleCount < pendingChat.reply.length
    ) {
      return;
    }

    const finished = pendingChat;
    void Promise.resolve(refreshPromiseRef.current)
      .catch(() => undefined)
      .finally(() => {
        if (activeCharacterIdRef.current !== finished.characterId) {
          return;
        }
        setPendingChat((current) =>
          current &&
          current.characterId === finished.characterId &&
          current.phase === 'streaming'
            ? null
            : current,
        );
      });
  }, [pendingChat]);

  useEffect(() => {
    const node = chatScrollRef.current;
    if (node) {
      node.scrollTop = node.scrollHeight;
    }
  }, [
    conversationQuery.data?.messages.length,
    pendingChat?.phase,
    pendingChat?.visibleCount,
    selectedCharacter?.id,
  ]);

  if (charactersQuery.isPending) {
    return <p className="text-sm font-semibold text-ink-soft">Cargando personajes IA…</p>;
  }

  if (charactersQuery.isError || characters.length === 0) {
    return (
      <div role="alert" className="rounded-[2rem] border border-danger/40 bg-panel/85 p-6">
        <p className="text-sm font-semibold text-ink">No se pudieron cargar los personajes IA.</p>
        <button
          type="button"
          onClick={() => void charactersQuery.refetch()}
          className="mt-3 rounded-full bg-ink px-4 py-2 text-xs font-bold text-cream"
        >
          Reintentar
        </button>
      </div>
    );
  }

  const conversation = conversationQuery.data;
  const relationship = conversation?.relationship;
  const activePending =
    pendingChat && selectedCharacter && pendingChat.characterId === selectedCharacter.id
      ? pendingChat
      : null;
  const displayedMessages = activePending ? activePending.baseMessages : (conversation?.messages ?? []);
  const isChatBusy = Boolean(activePending) || chatMutation.isPending;

  function handleSend(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!selectedCharacter || message.trim().length === 0 || isChatBusy || conversationQuery.isPending) {
      return;
    }

    const characterId = selectedCharacter.id;
    const text = message.trim();
    const baseMessages = conversationQuery.data?.messages ?? [];
    const startedAt = Date.now();
    setMessage('');
    setPendingChat({
      characterId,
      userText: text,
      baseMessages,
      phase: 'thinking',
      reply: '',
      visibleCount: 0,
    });

    chatMutation.mutate(
      { characterId, text },
      {
        onSuccess: (data: ChatResponse) => {
          const now = new Date().toISOString();
          queryClient.setQueryData<Conversation>(['ai', 'conversation', characterId], (current) =>
            current
              ? {
                  ...current,
                  character: data.character,
                  relationship: data.relationship,
                  memoryCount: Math.min(5, current.memoryCount + 1),
                  messages: [
                    ...current.messages,
                    {
                      id: `local-user-${Date.now()}`,
                      role: 'user',
                      content: text,
                      createdAt: now,
                    },
                    {
                      id: `local-assistant-${Date.now()}`,
                      role: 'assistant',
                      content: data.reply,
                      createdAt: now,
                    },
                  ],
                }
              : current,
          );
          refreshPromiseRef.current = queryClient.invalidateQueries({
            queryKey: ['ai', 'conversation', characterId],
          });
          const remaining = Math.max(0, TYPING_MIN_DELAY_MS - (Date.now() - startedAt));
          if (typingTimeoutRef.current !== null) {
            window.clearTimeout(typingTimeoutRef.current);
          }
          typingTimeoutRef.current = window.setTimeout(() => {
            typingTimeoutRef.current = null;
            if (activeCharacterIdRef.current !== characterId) {
              return;
            }
            setPendingChat((current) =>
              current && current.characterId === characterId && current.phase === 'thinking'
                ? {
                    ...current,
                    phase: 'streaming',
                    reply: data.reply,
                    visibleCount: prefersReducedMotion() ? data.reply.length : 0,
                  }
                : current,
            );
          }, remaining);
        },
        onError: () => {
          refreshPromiseRef.current = null;
          if (activeCharacterIdRef.current !== characterId) {
            return;
          }
          setPendingChat(null);
          setMessage(text);
        },
      },
    );
  }

  function handleSelectCharacter(characterId: string) {
    if (!characterId || characterId === selectedCharacter?.id || isChatBusy) {
      return;
    }
    if (typingTimeoutRef.current !== null) {
      window.clearTimeout(typingTimeoutRef.current);
      typingTimeoutRef.current = null;
    }
    refreshPromiseRef.current = null;
    activeCharacterIdRef.current = characterId;
    setPendingChat(null);
    setMessage('');
    setSelectedId(characterId);
  }

  function handleClear() {
    if (!selectedCharacter || isChatBusy) {
      return;
    }
    if (
      typeof window.confirm === 'function' &&
      !window.confirm('¿Borrar la conversación, la memoria y la relación con este personaje?')
    ) {
      return;
    }
    clearMutation.mutate(selectedCharacter.id);
  }

  return (
    <div className="space-y-6">
      <div className="rounded-[2rem] border border-ink/10 bg-panel/85 p-6 shadow-soft sm:p-8">
        <p className="text-xs font-bold uppercase tracking-[0.2em] text-accent-text">Personajes IA canónicos</p>
        <h2 className="mt-1 font-display text-3xl font-semibold tracking-tight">Voces con identidad propia</h2>
        <p className="mt-2 max-w-3xl text-sm leading-relaxed text-ink-soft">
          Todos los personajes están identificados como IA, mantienen una identidad canónica y recuerdan solo
          un número acotado de interacciones recientes. Puedes borrar tu conversación y memoria cuando quieras.
        </p>
        <div className="mt-5 grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
          {characters.map((character) => {
            const selected = selectedCharacter?.id === character.id;
            return (
              <button
                key={character.id}
                type="button"
                onClick={() => handleSelectCharacter(character.id)}
                disabled={isChatBusy && !selected}
                aria-pressed={selected}
                className={`flex items-center gap-3 rounded-2xl border p-3 text-left transition ${
                  selected ? 'border-accent bg-accent/10' : 'border-ink/10 bg-paper/55 hover:border-ink/25'
                }`}
              >
                <CharacterAvatar
                  name={character.name}
                  bodyCode={character.bodyCode}
                  faceCode={character.faceCode}
                  outfitCode={character.outfitCode}
                  hatCode={character.hatCode}
                  accessoryCode={character.accessoryCode}
                  backpackCode={character.backpackCode}
                  effectCode={character.effectCode}
                  bodyColor={character.bodyColor}
                  outfitColor={character.outfitColor}
                  material={character.material}
                  animation={character.animation}
                  size="sm"
                />
                <span className="min-w-0">
                  <span className="block truncate text-sm font-bold text-ink">{character.name}</span>
                  <span className="block truncate text-[11px] text-ink/60">{character.role}</span>
                </span>
              </button>
            );
          })}
        </div>
      </div>

      {selectedCharacter ? (
        <div className="grid gap-6 lg:grid-cols-[0.75fr_1.25fr] lg:items-start">
          <aside className="rounded-[2rem] border border-ink/10 bg-panel/85 p-6 shadow-soft sm:p-7">
            <div className="flex items-center gap-4">
              <CharacterAvatar
                name={selectedCharacter.name}
                bodyCode={selectedCharacter.bodyCode}
                faceCode={selectedCharacter.faceCode}
                outfitCode={selectedCharacter.outfitCode}
                hatCode={selectedCharacter.hatCode}
                accessoryCode={selectedCharacter.accessoryCode}
                backpackCode={selectedCharacter.backpackCode}
                effectCode={selectedCharacter.effectCode}
                bodyColor={selectedCharacter.bodyColor}
                outfitColor={selectedCharacter.outfitColor}
                material={selectedCharacter.material}
                animation={selectedCharacter.animation}
                size="md"
              />
              <div>
                <h3 className="font-display text-3xl font-semibold tracking-tight">{selectedCharacter.name}</h3>
                <p className="text-sm font-semibold text-accent-text">{selectedCharacter.role}</p>
              </div>
            </div>
            <p className="mt-4 text-sm leading-relaxed text-ink-soft">{selectedCharacter.description}</p>
            <dl className="mt-5 space-y-2 text-xs">
              <div>
                <dt className="font-bold text-ink">Personalidad</dt>
                <dd className="text-ink/65">{selectedCharacter.personality}</dd>
              </div>
              <div>
                <dt className="font-bold text-ink">Forma de hablar</dt>
                <dd className="text-ink/65">{selectedCharacter.speakingStyle}</dd>
              </div>
              <div>
                <dt className="font-bold text-ink">Relaciones canónicas</dt>
                <dd className="text-ink/65">{selectedCharacter.canonicalRelations}</dd>
              </div>
            </dl>
            <div className="mt-5 rounded-2xl bg-paper/65 p-4">
              <p className="text-xs font-bold text-ink">Relación contigo</p>
              <p className="mt-1 text-sm text-ink-soft">
                {relationship ? relationshipLabels[relationship.level] ?? relationship.level : 'Nuevo'} ·{' '}
                {relationship?.familiarity ?? 0}/100
              </p>
              <p className="mt-1 text-[11px] text-ink/55">
                {relationship?.interactionCount ?? 0} interacciones · {conversation?.memoryCount ?? 0} recuerdos acotados
              </p>
            </div>
            <button
              type="button"
              onClick={handleClear}
              disabled={clearMutation.isPending || isChatBusy}
              className="mt-4 w-full rounded-full border border-danger/40 px-4 py-2.5 text-xs font-bold text-ink transition hover:bg-danger/10 disabled:opacity-50"
            >
              {clearMutation.isPending ? 'Borrando…' : 'Borrar conversación y memoria'}
            </button>
          </aside>

          <section className="flex min-h-[28rem] flex-col rounded-[2rem] border border-ink/10 bg-panel/85 p-6 shadow-soft sm:p-8">
            <div className="flex flex-wrap items-center justify-between gap-2 border-b border-ink/10 pb-4">
              <div>
                <p className="text-xs font-bold uppercase tracking-[0.2em] text-accent-text">Conversación</p>
                <h3 className="mt-1 font-display text-2xl font-semibold tracking-tight">Habla con {selectedCharacter.name}</h3>
              </div>
              <AiAttribution attribution="Personaje IA" />
            </div>

            <div ref={chatScrollRef} className="mt-4 flex-1 space-y-3 overflow-y-auto" aria-live="polite">
              {conversationQuery.isPending && !activePending ? (
                <p className="text-sm text-ink-soft">Cargando conversación…</p>
              ) : conversationQuery.isError && !activePending ? (
                <div role="alert">
                  <p className="text-sm font-semibold text-ink">No se pudo cargar la conversación.</p>
                  <button
                    type="button"
                    onClick={() => void conversationQuery.refetch()}
                    className="mt-2 rounded-full bg-ink px-4 py-2 text-xs font-bold text-cream"
                  >
                    Reintentar
                  </button>
                </div>
              ) : displayedMessages.length > 0 || activePending ? (
                <>
                  {displayedMessages.map((item) => (
                    <div
                      key={item.id}
                      className={`max-w-[90%] whitespace-pre-line rounded-2xl px-4 py-3 text-sm leading-relaxed ${
                        item.role === 'user'
                          ? 'ml-auto bg-accent text-white'
                          : 'border border-ink/10 bg-paper/65 text-ink'
                      }`}
                    >
                      {item.role !== 'user' ? (
                        <p className="mb-1 text-[10px] font-extrabold uppercase tracking-wide text-accent-text">
                          {selectedCharacter.name} · IA
                        </p>
                      ) : null}
                      {item.content}
                    </div>
                  ))}
                  {activePending ? (
                    <div className="ml-auto max-w-[90%] whitespace-pre-line rounded-2xl bg-accent px-4 py-3 text-sm leading-relaxed text-white">
                      {activePending.userText}
                    </div>
                  ) : null}
                  {activePending?.phase === 'thinking' ? (
                    <TypingIndicator characterName={selectedCharacter.name} />
                  ) : null}
                  {activePending?.phase === 'streaming' ? (
                    <div className="max-w-[90%] whitespace-pre-line rounded-2xl border border-ink/10 bg-paper/65 px-4 py-3 text-sm leading-relaxed text-ink">
                      <p className="mb-1 text-[10px] font-extrabold uppercase tracking-wide text-accent-text">
                        {selectedCharacter.name} · IA
                      </p>
                      {activePending.reply.slice(0, activePending.visibleCount)}
                      {activePending.visibleCount < activePending.reply.length ? (
                        <span
                          aria-hidden="true"
                          className="ml-0.5 inline-block h-4 w-1.5 translate-y-0.5 rounded-sm bg-accent motion-safe:animate-pulse"
                        />
                      ) : null}
                    </div>
                  ) : null}
                </>
              ) : (
                <div className="rounded-2xl border border-dashed border-ink/15 p-4 text-sm leading-relaxed text-ink-soft">
                  <p className="font-semibold text-ink">{selectedCharacter.greeting}</p>
                  <p className="mt-1">Escribe un mensaje para empezar. El personaje recordará solo lo reciente.</p>
                </div>
              )}
            </div>

            {chatMutation.isError ? (
              <div className="mt-3">
                <ApiErrorAlert error={chatMutation.error} fallback="No se pudo enviar el mensaje." />
              </div>
            ) : null}

            <form onSubmit={handleSend} className="mt-4 flex flex-col gap-2 border-t border-ink/10 pt-4 sm:flex-row">
              <label htmlFor="ai-chat-message" className="sr-only">
                Mensaje para {selectedCharacter.name}
              </label>
              <input
                id="ai-chat-message"
                type="text"
                value={message}
                onChange={(event) => setMessage(event.target.value)}
                maxLength={1000}
                disabled={isChatBusy}
                className="min-w-0 flex-1 rounded-2xl border border-ink/15 bg-paper/60 px-4 py-3 text-sm text-ink outline-none focus:border-accent disabled:opacity-60"
                placeholder={`Escribe a ${selectedCharacter.name}…`}
              />
              <button
                type="submit"
                disabled={isChatBusy || message.trim().length === 0}
                className="rounded-full bg-accent px-5 py-3 text-sm font-bold text-white transition hover:bg-accent-strong disabled:opacity-60"
              >
                {activePending?.phase === 'thinking'
                  ? 'Escribiendo…'
                  : activePending?.phase === 'streaming' || chatMutation.isPending
                    ? 'Respondiendo…'
                    : 'Enviar'}
              </button>
            </form>
          </section>
        </div>
      ) : null}
    </div>
  );
}

export function AiStudioPage() {
  const [activeTab, setActiveTab] = useState<StudioTab>('explain');
  const documentsQuery = useQuery({
    queryKey: ['knowledge', 'documents'],
    queryFn: ({ signal }) => getKnowledgeDocuments(signal),
  });
  const readyDocuments = (documentsQuery.data ?? [])
    .filter((document) => document.status === 'ready')
    .map((document) => ({ id: document.id, title: document.title }));

  return (
    <section className="mx-auto max-w-6xl px-5 py-10 sm:px-8 sm:py-14">
      <div className="mb-8">
        <p className="text-xs font-bold uppercase tracking-[0.2em] text-accent-text">Fase 4 · AI Engine</p>
        <h1 className="mt-2 font-display text-4xl font-semibold tracking-tight sm:text-5xl">Estudio de IA</h1>
        <p className="mt-3 max-w-3xl text-sm leading-relaxed text-ink-soft sm:text-base">
          Genera explicaciones y quizzes validados, y conversa con personajes IA de identidad canónica.
          Todo el contenido generado se etiqueta como IA y los personajes usan memoria acotada.
        </p>
      </div>

      <div role="tablist" aria-label="Herramientas de IA" className="mb-6 flex gap-2 overflow-x-auto pb-1">
        {tabs.map((tab) => {
          const selected = activeTab === tab.id;
          return (
            <button
              key={tab.id}
              type="button"
              role="tab"
              aria-selected={selected}
              onClick={() => setActiveTab(tab.id)}
              className={`shrink-0 rounded-full px-4 py-2 text-sm font-bold transition ${
                selected
                  ? 'bg-ink text-cream'
                  : 'border border-ink/15 bg-paper/60 text-ink/70 hover:border-ink/30 hover:text-ink'
              }`}
            >
              {tab.label}
            </button>
          );
        })}
      </div>

      <div role="tabpanel">
        {activeTab === 'explain' ? <ExplanationTab documents={readyDocuments} /> : null}
        {activeTab === 'quiz' ? <QuizTab documents={readyDocuments} /> : null}
        {activeTab === 'characters' ? <CharactersTab /> : null}
      </div>
    </section>
  );
}
