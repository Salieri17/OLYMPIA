import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { RequireAuth } from '../features/auth/RequireAuth';
import { AiStudioPage } from './AiStudioPage';

function mockJsonResponse(body: unknown, status: number): Response {
  return {
    ok: status >= 200 && status < 300,
    status,
    text: async () => JSON.stringify(body),
  } as unknown as Response;
}

const user = {
  id: '6f3f1d4e-1b2a-4c3d-9e8f-0a1b2c3d4e01',
  email: 'ai@example.com',
  displayName: 'IA',
  roles: ['Member'],
  permissions: ['ai:read', 'ai:use', 'knowledge:read', 'knowledge:update'],
};

const astra = {
  id: 'aaaaaaaa-0000-0000-0000-000000000001',
  code: 'astra',
  name: 'Astra',
  role: 'Guía de astronomía',
  tagline: 'Te ayuda a mirar el cosmos con curiosidad y método.',
  description: 'Astra acompaña a quien quiere entender el cielo.',
  personality: 'Curiosa, precisa y cálida.',
  speakingStyle: 'Frases claras y analogías visuales.',
  greeting: 'Hola, soy Astra. ¿Qué rincón del cosmos quieres explorar hoy?',
  canonicalRelations: 'Mentora de Lumi en observación.',
  visualShape: 'orbit',
  accentColor: '#6C4DF6',
  secondaryColor: '#8ED8FF',
  motif: 'orbita',
  age: 29,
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
  isAi: true,
};

const relationship = {
  familiarity: 2,
  level: 'conocido',
  interactionCount: 1,
  lastInteractionAt: '2026-12-16T10:00:00.000Z',
};

function renderStudio() {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false, gcTime: Infinity }, mutations: { retry: false } },
  });

  return render(
    <QueryClientProvider client={queryClient}>
      <MemoryRouter initialEntries={['/ia']}>
        <Routes>
          <Route
            path="/ia"
            element={
              <RequireAuth>
                <AiStudioPage />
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

describe('AiStudioPage', () => {
  it('genera una explicación etiquetada como IA', async () => {
    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      const method = init?.method ?? 'GET';
      if (url === '/api/auth/me') {
        return mockJsonResponse(user, 200);
      }
      if (url === '/api/knowledge/documents' && method === 'GET') {
        return mockJsonResponse([], 200);
      }
      if (url === '/api/ai/explanations' && method === 'POST') {
        return mockJsonResponse(
          {
            title: 'Agujeros negros: explicación (basico)',
            topic: 'agujeros negros',
            level: 'basico',
            explanation: 'Un agujero negro es una región donde la gravedad es extrema.',
            keyPoints: ['Idea principal de agujeros negros.', 'Ejemplo cercano.', 'Pregunta de comprobación.'],
            sources: [],
            isAiGenerated: true,
            attribution: 'Contenido generado por IA',
            provider: 'local-dialogue',
            model: 'agora-local-dialogue-v2',
          },
          200,
        );
      }
      throw new Error(`Petición inesperada: ${method} ${url}`);
    });
    vi.stubGlobal('fetch', fetchMock);

    renderStudio();

    fireEvent.change(await screen.findByLabelText('Tema'), {
      target: { value: 'agujeros negros' },
    });
    fireEvent.change(screen.getByLabelText('Nivel'), { target: { value: 'basico' } });
    fireEvent.click(screen.getByRole('button', { name: 'Generar explicación' }));

    expect(await screen.findByText('Agujeros negros: explicación (basico)')).toBeInTheDocument();
    expect(screen.getByText('Contenido generado por IA')).toBeInTheDocument();
    expect(
      screen.getByText('Un agujero negro es una región donde la gravedad es extrema.'),
    ).toBeInTheDocument();
    expect(screen.getByText('Idea principal de agujeros negros.')).toBeInTheDocument();
  });

  it('muestra personajes IA, envía un mensaje y actualiza la conversación', async () => {
    let messages: unknown[] = [];
    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      const method = init?.method ?? 'GET';
      if (url === '/api/auth/me') {
        return mockJsonResponse(user, 200);
      }
      if (url === '/api/knowledge/documents' && method === 'GET') {
        return mockJsonResponse([], 200);
      }
      if (url === '/api/ai/characters' && method === 'GET') {
        return mockJsonResponse([astra], 200);
      }
      if (url === `/api/ai/characters/${astra.id}/conversation` && method === 'GET') {
        return mockJsonResponse(
          {
            character: astra,
            relationship: messages.length === 0 ? { familiarity: 0, level: 'nuevo', interactionCount: 0, lastInteractionAt: null } : relationship,
            messages,
            memoryCount: messages.length === 0 ? 0 : 1,
          },
          200,
        );
      }
      if (url === `/api/ai/characters/${astra.id}/chat` && method === 'POST') {
        messages = [
          { id: 'm1', role: 'user', content: 'Quiero aprender sobre estrellas', createdAt: '2026-12-16T10:00:00.000Z' },
          {
            id: 'm2',
            role: 'assistant',
            content: 'Hola, soy Astra. Me alegra acompañarte con las estrellas.',
            createdAt: '2026-12-16T10:00:00.000Z',
          },
        ];
        return mockJsonResponse(
          {
            reply: 'Hola, soy Astra. Me alegra acompañarte con las estrellas.',
            character: astra,
            relationship,
            isAiGenerated: true,
            attribution: 'Contenido generado por IA',
            provider: 'local-dialogue',
            model: 'agora-local-dialogue-v2',
          },
          200,
        );
      }
      throw new Error(`Petición inesperada: ${method} ${url}`);
    });
    vi.stubGlobal('fetch', fetchMock);

    renderStudio();

    fireEvent.click(await screen.findByRole('tab', { name: 'Personajes IA' }));
    expect(await screen.findByRole('heading', { name: 'Astra' })).toBeInTheDocument();
    expect(screen.getAllByRole('img', { name: 'Astra, personaje IA' }).length).toBeGreaterThan(0);

    fireEvent.change(await screen.findByLabelText('Mensaje para Astra'), {
      target: { value: 'Quiero aprender sobre estrellas' },
    });
    fireEvent.click(screen.getByRole('button', { name: 'Enviar' }));

    expect(await screen.findByText('Astra está escribiendo…')).toBeInTheDocument();
    await waitFor(
      () => {
        expect(
          screen.getByText('Hola, soy Astra. Me alegra acompañarte con las estrellas.', { selector: 'div' }),
        ).toBeInTheDocument();
      },
      { timeout: 8000 },
    );
    expect(screen.queryByText('Astra está escribiendo…')).not.toBeInTheDocument();
    await waitFor(
      () => {
        expect(screen.getByText(/1 interacciones/)).toBeInTheDocument();
      },
      { timeout: 8000 },
    );
    expect(screen.getByText(/1 recuerdos acotados/)).toBeInTheDocument();
  });
});
