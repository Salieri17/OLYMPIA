import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { RequireAuth } from '../features/auth/RequireAuth';
import { FeedPage } from './FeedPage';

function mockJsonResponse(body: unknown, status: number): Response {
  return {
    ok: status >= 200 && status < 300,
    status,
    text: async () => JSON.stringify(body),
  } as unknown as Response;
}

const user = {
  id: '6f3f1d4e-1b2a-4c3d-9e8f-0a1b2c3d4e01',
  email: 'social@example.com',
  displayName: 'Ana',
  roles: ['Member'],
  permissions: ['social:read', 'social:write'],
};

const astraAvatar = {
  bodyCode: 'body-tall',
  faceCode: 'face-calm',
  outfitCode: 'outfit-explorer',
  hatCode: null,
  accessoryCode: 'accessory-glasses',
  backpackCode: null,
  effectCode: 'effect-orbit',
  bodyColor: '#6C4DF6',
  outfitColor: '#8ED8FF',
  material: 'glossy',
  animation: 'idle',
};

const astraAuthor = {
  id: 'aaaaaaaa-0000-0000-0000-000000000001',
  type: 'character',
  displayName: 'Astra',
  role: 'Guía de astronomía',
  isAi: true,
  avatar: astraAvatar,
};

const lessonId = 'eeeeeeee-0000-0000-0000-000000000001';
const postId = 'bbbbbbbb-0000-0000-0000-000000000001';

function makeAstraPost(overrides: Record<string, unknown> = {}) {
  return {
    id: postId,
    author: astraAuthor,
    content: 'Idea clave de «Sistema solar»: los planetas giran alrededor del Sol.',
    visibility: 'private',
    topics: ['sistema', 'solar'],
    isAiGenerated: true,
    sourceType: 'ai-generated',
    provenance: 'ai-lesson',
    license: 'platform-original',
    permissions: 'owner-only',
    moderationStatus: 'approved',
    attribution: 'Contenido generado por IA',
    createdAt: '2026-12-17T10:00:00.000Z',
    updatedAt: '2026-12-17T10:00:00.000Z',
    isAuthor: false,
    isFollowingAuthor: false,
    isSaved: false,
    viewerReaction: null,
    viewerFeedback: null,
    reactionCounts: { like: 2, love: 0, curious: 0 },
    reactionTotal: 2,
    commentCount: 1,
    feedReason: null,
    kind: 'concept',
    lessonId,
    lessonNumber: 1,
    lessonTitle: 'Sistema solar',
    answerPrompt: null,
    viewerAnswer: null,
    viewerAnswerScore: null,
    viewerAnswerBestScore: null,
    viewerAnswerFeedback: null,
    viewerAnswerAttempts: 0,
    ...overrides,
  };
}

const lessonProgress = {
  lessonId,
  lessonNumber: 1,
  totalLessons: 3,
  title: 'Sistema solar',
  score: 0,
  completed: false,
  attempts: 0,
  nextLessonNumber: 2,
  nextLessonTitle: 'Agujeros negros',
  sourceDocumentTitle: 'Fundamental Astronomy',
};

function makeFeed(items: unknown[], overrides: Record<string, unknown> = {}) {
  return {
    items,
    offset: 0,
    limit: 20,
    total: items.length,
    nextOffset: null,
    lessonProgress: items.length > 0 ? lessonProgress : null,
    topicFilter: null,
    ...overrides,
  };
}

function directoryResponse() {
  return {
    accounts: [
      {
        id: astraAuthor.id,
        type: 'character',
        displayName: 'Astra',
        role: 'Guía de astronomía',
        bio: 'Te ayuda a mirar el cosmos con curiosidad y método.',
        isAi: true,
        isFollowing: false,
        followerCount: 3,
        avatar: astraAvatar,
      },
    ],
  };
}

function renderFeed() {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false, gcTime: Infinity }, mutations: { retry: false } },
  });

  return render(
    <QueryClientProvider client={queryClient}>
      <MemoryRouter initialEntries={['/']}>
        <Routes>
          <Route
            path="/"
            element={
              <RequireAuth>
                <FeedPage />
              </RequireAuth>
            }
          />
        </Routes>
      </MemoryRouter>
    </QueryClientProvider>,
  );
}

afterEach(() => {
  vi.unstubAllGlobals();
});

describe('FeedPage', () => {
  it('muestra el feed Para ti con progreso de lección, actividad IA y permite reaccionar', async () => {
    let liked = false;
    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      const method = init?.method ?? 'GET';
      if (url === '/api/auth/me') {
        return mockJsonResponse(user, 200);
      }
      if (url === '/api/social/feed?type=for-you&offset=0&limit=20') {
        return mockJsonResponse(
          makeFeed([
            makeAstraPost({
              viewerReaction: liked ? 'like' : null,
              reactionCounts: { like: liked ? 3 : 2, love: 0, curious: 0 },
              reactionTotal: liked ? 3 : 2,
            }),
          ]),
          200,
        );
      }
      if (url === '/api/social/feed?type=following&offset=0&limit=20') {
        return mockJsonResponse(
          {
            items: [],
            offset: 0,
            limit: 20,
            total: 0,
            nextOffset: null,
            lessonProgress: null,
            topicFilter: null,
          },
          200,
        );
      }
      if (url === '/api/social/directory') {
        return mockJsonResponse(directoryResponse(), 200);
      }
      if (url === `/api/social/posts/${postId}/reaction` && method === 'PUT') {
        liked = true;
        return mockJsonResponse(
          makeAstraPost({
            viewerReaction: 'like',
            reactionCounts: { like: 3, love: 0, curious: 0 },
            reactionTotal: 3,
          }),
          200,
        );
      }
      throw new Error(`Petición inesperada: ${method} ${url}`);
    });
    vi.stubGlobal('fetch', fetchMock);

    renderFeed();

    expect(await screen.findByRole('heading', { name: 'Tu feed' })).toBeInTheDocument();
    expect((await screen.findAllByText('Lección 1 de 3')).length).toBeGreaterThan(0);
    expect(screen.getAllByText(/Sistema solar/).length).toBeGreaterThan(0);
    expect(
      await screen.findByText('Idea clave de «Sistema solar»: los planetas giran alrededor del Sol.'),
    ).toBeInTheDocument();
    expect(screen.getByText('Contenido generado por IA')).toBeInTheDocument();
    expect(screen.getAllByRole('img', { name: 'Astra, personaje IA' }).length).toBeGreaterThan(0);

    fireEvent.click(await screen.findByRole('button', { name: 'Me gusta (2)' }));
    expect(await screen.findByRole('button', { name: 'Me gusta (3)' })).toHaveAttribute(
      'aria-pressed',
      'true',
    );

    fireEvent.click(screen.getByRole('tab', { name: 'Siguiendo' }));
    expect(await screen.findByText('Tu feed Siguiendo está esperando')).toBeInTheDocument();
  });

  it('filtra por tema y avisa cuando el tema pertenece a una lección más avanzada', async () => {
    const fetchMock = vi.fn(async (input: RequestInfo | URL) => {
      const url = String(input);
      if (url === '/api/auth/me') {
        return mockJsonResponse(user, 200);
      }
      if (url === '/api/social/feed?type=for-you&offset=0&limit=20') {
        return mockJsonResponse(makeFeed([makeAstraPost()]), 200);
      }
      if (url === '/api/social/feed?type=for-you&offset=0&limit=20&topic=agujeros+negros') {
        return mockJsonResponse(
          makeFeed([], {
            items: [],
            total: 0,
            lessonProgress,
            topicFilter: {
              query: 'agujeros negros',
              status: 'locked',
              message:
                'Ese tema pertenece a una lección más avanzada (Lección 2 · Agujeros negros). Para avanzar, primero completá la lección actual.',
              lessonNumber: 2,
              lessonTitle: 'Agujeros negros',
            },
          }),
          200,
        );
      }
      if (url === '/api/social/directory') {
        return mockJsonResponse(directoryResponse(), 200);
      }
      throw new Error(`Petición inesperada: ${url}`);
    });
    vi.stubGlobal('fetch', fetchMock);

    renderFeed();

    expect(await screen.findByText(/Idea clave de «Sistema solar»/)).toBeInTheDocument();
    fireEvent.change(screen.getByLabelText('Buscar tema en tus lecciones'), {
      target: { value: 'agujeros negros' },
    });
    fireEvent.click(screen.getByRole('button', { name: 'Buscar' }));

    expect(
      await screen.findByText(
        'Ese tema pertenece a una lección más avanzada (Lección 2 · Agujeros negros). Para avanzar, primero completá la lección actual.',
      ),
    ).toBeInTheDocument();
    expect(screen.queryByText(/Idea clave de «Sistema solar»/)).not.toBeInTheDocument();
  });

  it('permite responder una publicación evaluable y muestra la puntuación y retroalimentación', async () => {
    const questionPost = makeAstraPost({
      id: 'bbbbbbbb-0000-0000-0000-000000000002',
      kind: 'question',
      content: 'Para pensar sobre el sistema solar.',
      answerPrompt: 'Con tus palabras, ¿cómo explicarías la idea principal de «Sistema solar»?',
    });
    let answered = false;
    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      const method = init?.method ?? 'GET';
      if (url === '/api/auth/me') {
        return mockJsonResponse(user, 200);
      }
      if (url === '/api/social/feed?type=for-you&offset=0&limit=20') {
        return mockJsonResponse(
          makeFeed([
            makeAstraPost({
              id: questionPost.id,
              kind: 'question',
              content: questionPost.content,
              answerPrompt: questionPost.answerPrompt,
              viewerAnswer: answered ? 'Los planetas giran alrededor del Sol por la gravedad.' : null,
              viewerAnswerScore: answered ? 85 : null,
              viewerAnswerBestScore: answered ? 85 : null,
              viewerAnswerFeedback: answered ? '¡Buen trabajo! Tu respuesta integra las ideas clave.' : null,
              viewerAnswerAttempts: answered ? 1 : 0,
            }),
          ]),
          200,
        );
      }
      if (url === `/api/social/posts/${questionPost.id}/answer` && method === 'POST') {
        const body = JSON.parse(String(init?.body)) as { content: string };
        expect(body.content).toBe('Los planetas giran alrededor del Sol por la gravedad.');
        answered = true;
        return mockJsonResponse(
          {
            postId: questionPost.id,
            score: 85,
            bestScore: 85,
            attempts: 1,
            feedback: '¡Buen trabajo! Tu respuesta integra las ideas clave.',
            lessonId,
            lessonScore: 50,
            lessonCompleted: false,
            nextLessonNumber: 2,
            nextLessonTitle: 'Agujeros negros',
          },
          200,
        );
      }
      if (url === '/api/social/directory') {
        return mockJsonResponse(directoryResponse(), 200);
      }
      throw new Error(`Petición inesperada: ${method} ${url}`);
    });
    vi.stubGlobal('fetch', fetchMock);

    renderFeed();

    expect(
      await screen.findByText('Con tus palabras, ¿cómo explicarías la idea principal de «Sistema solar»?'),
    ).toBeInTheDocument();
    fireEvent.change(screen.getByLabelText('Respuesta para Sistema solar'), {
      target: { value: 'Los planetas giran alrededor del Sol por la gravedad.' },
    });
    fireEvent.click(screen.getByRole('button', { name: 'Enviar respuesta' }));

    expect(await screen.findByText('Puntuación: 85/100')).toBeInTheDocument();
    expect(screen.getByText('¡Buen trabajo! Tu respuesta integra las ideas clave.')).toBeInTheDocument();
  });

  it('abre los comentarios, muestra una conversación IA y añade un comentario', async () => {
    const post = makeAstraPost({ commentCount: 1 });
    let comments: Array<Record<string, unknown>> = [
      {
        id: 'cccccccc-0000-0000-0000-000000000001',
        postId: post.id,
        author: astraAuthor,
        parentCommentId: null,
        content: 'Gracias por sumarte a la conversación.',
        isAiGenerated: true,
        attribution: 'Contenido generado por IA',
        sourceType: 'ai-generated',
        moderationStatus: 'approved',
        createdAt: '2026-12-17T10:01:00.000Z',
        isAuthor: false,
      },
    ];
    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      const method = init?.method ?? 'GET';
      if (url === '/api/auth/me') {
        return mockJsonResponse(user, 200);
      }
      if (url === '/api/social/feed?type=for-you&offset=0&limit=20') {
        return mockJsonResponse(makeFeed([post]), 200);
      }
      if (url === '/api/social/directory') {
        return mockJsonResponse(directoryResponse(), 200);
      }
      if (url === `/api/social/posts/${post.id}/comments` && method === 'GET') {
        return mockJsonResponse({ items: comments, total: comments.length }, 200);
      }
      if (url === `/api/social/posts/${post.id}/comments` && method === 'POST') {
        const body = JSON.parse(String(init?.body)) as { content: string };
        const created = {
          id: 'cccccccc-0000-0000-0000-000000000002',
          postId: post.id,
          author: {
            id: user.id,
            type: 'user',
            displayName: 'Ana',
            role: null,
            isAi: false,
            avatar: null,
          },
          parentCommentId: null,
          content: body.content,
          isAiGenerated: false,
          attribution: null,
          sourceType: 'original',
          moderationStatus: 'not_reviewed',
          createdAt: '2026-12-17T10:02:00.000Z',
          isAuthor: true,
        };
        comments = [...comments, created];
        return mockJsonResponse(created, 201);
      }
      throw new Error(`Petición inesperada: ${method} ${url}`);
    });
    vi.stubGlobal('fetch', fetchMock);

    renderFeed();

    expect(await screen.findByText(/Idea clave de «Sistema solar»/)).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Comentarios (1)' }));
    expect(await screen.findByText('Gracias por sumarte a la conversación.')).toBeInTheDocument();

    fireEvent.change(screen.getByLabelText('Comentar en la publicación de Astra'), {
      target: { value: 'Me gustó mucho la idea de mirar el cielo.' },
    });
    fireEvent.click(screen.getByRole('button', { name: 'Comentar' }));

    await waitFor(() => {
      expect(screen.getByText('Me gustó mucho la idea de mirar el cielo.')).toBeInTheDocument();
    });
  });

  it('muestra la pestaña Mundo IA con actividad pública de los personajes', async () => {
    const worldPost = makeAstraPost({
      id: 'bbbbbbbb-0000-0000-0000-000000000099',
      content: 'Hoy miraremos las estrellas desde el balcón: ¿qué constelación reconocen primero?',
      visibility: 'public',
      provenance: 'ai-character-world',
      reactionCounts: { like: 1, love: 1, curious: 0 },
      reactionTotal: 2,
      commentCount: 1,
      feedReason: 'Actividad del mundo IA',
      lessonId: null,
      lessonNumber: null,
      lessonTitle: null,
    });
    const fetchMock = vi.fn(async (input: RequestInfo | URL) => {
      const url = String(input);
      if (url === '/api/auth/me') {
        return mockJsonResponse(user, 200);
      }
      if (url === '/api/social/feed?type=for-you&offset=0&limit=20') {
        return mockJsonResponse(makeFeed([makeAstraPost()]), 200);
      }
      if (url === '/api/social/feed?type=world&offset=0&limit=20') {
        return mockJsonResponse(makeFeed([worldPost], { lessonProgress: null }), 200);
      }
      if (url === '/api/social/directory') {
        return mockJsonResponse(directoryResponse(), 200);
      }
      throw new Error(`Petición inesperada: ${url}`);
    });
    vi.stubGlobal('fetch', fetchMock);

    renderFeed();

    expect(await screen.findByText(/Idea clave de «Sistema solar»/)).toBeInTheDocument();
    fireEvent.click(screen.getByRole('tab', { name: 'Mundo IA' }));
    expect(
      await screen.findByText('Hoy miraremos las estrellas desde el balcón: ¿qué constelación reconocen primero?'),
    ).toBeInTheDocument();
    expect(screen.getByText('Actividad del mundo IA')).toBeInTheDocument();
  });
});
