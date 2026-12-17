import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { RequireAuth } from '../features/auth/RequireAuth';
import { AvatarEditorPage } from './AvatarEditorPage';

function mockJsonResponse(body: unknown, status: number): Response {
  return {
    ok: status >= 200 && status < 300,
    status,
    text: async () => JSON.stringify(body),
  } as unknown as Response;
}

const user = {
  id: '6f3f1d4e-1b2a-4c3d-9e8f-0a1b2c3d4e01',
  email: 'avatar@example.com',
  displayName: 'Avatar',
  roles: ['Member'],
  permissions: ['profile:read', 'profile:update', 'avatar:read', 'avatar:update'],
};

const catalog = {
  items: [
    { id: 'b1', code: 'body-round', name: 'Redondo', description: 'Silueta suave.', slot: 'body', isStarter: true },
    { id: 'b2', code: 'body-tall', name: 'Estilizado', description: 'Silueta alta.', slot: 'body', isStarter: true },
    { id: 'f1', code: 'face-smile', name: 'Sonrisa', description: 'Expresión cercana.', slot: 'face', isStarter: true },
    { id: 'o1', code: 'outfit-explorer', name: 'Explorador', description: 'Chaqueta ligera.', slot: 'outfit', isStarter: true },
    { id: 'h1', code: 'hat-beret', name: 'Boina', description: 'Boina suave.', slot: 'hat', isStarter: true },
    { id: 'h2', code: 'hat-crown', name: 'Corona de ideas', description: 'Objeto desbloqueable.', slot: 'hat', isStarter: false },
  ],
  palette: ['#6C4DF6', '#FF8B7B', '#C8F169'],
  materials: ['matte', 'glossy', 'metallic'],
  animations: ['idle', 'wave', 'bounce'],
};

const avatar = {
  userId: user.id,
  bodyItemId: 'b1',
  faceItemId: 'f1',
  outfitItemId: 'o1',
  hatItemId: null,
  accessoryItemId: null,
  backpackItemId: null,
  effectItemId: null,
  bodyColor: '#6C4DF6',
  outfitColor: '#C8F169',
  material: 'matte',
  animation: 'idle',
  updatedAt: '2026-12-16T10:00:00.000Z',
};

function renderEditor() {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false, gcTime: Infinity }, mutations: { retry: false } },
  });

  return render(
    <QueryClientProvider client={queryClient}>
      <MemoryRouter initialEntries={['/avatar']}>
        <Routes>
          <Route
            path="/avatar"
            element={
              <RequireAuth>
                <AvatarEditorPage />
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

describe('AvatarEditorPage', () => {
  it('muestra inventario bloqueado, permite equipar piezas y guarda la apariencia', async () => {
    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      const method = init?.method ?? 'GET';
      if (url === '/api/auth/me') {
        return mockJsonResponse(user, 200);
      }
      if (url === '/api/avatar/catalog') {
        return mockJsonResponse(catalog, 200);
      }
      if (url === '/api/avatar/me' && method === 'GET') {
        return mockJsonResponse(
          { avatar, inventoryItemIds: ['b1', 'b2', 'f1', 'o1', 'h1'] },
          200,
        );
      }
      if (url === '/api/avatar/me' && method === 'PUT') {
        return mockJsonResponse(
          {
            ...avatar,
            hatItemId: 'h1',
            animation: 'bounce',
            updatedAt: '2026-12-16T11:00:00.000Z',
          },
          200,
        );
      }

      throw new Error(`Petición inesperada: ${method} ${url}`);
    });
    vi.stubGlobal('fetch', fetchMock);

    renderEditor();

    expect(await screen.findByLabelText('Vista previa modular de tu avatar')).toBeInTheDocument();

    fireEvent.click(screen.getByRole('tab', { name: 'Sombrero' }));
    expect(screen.getByRole('button', { name: /Corona de ideas/ })).toBeDisabled();
    fireEvent.click(screen.getByRole('button', { name: /Boina/ }));

    fireEvent.click(screen.getByRole('button', { name: 'Rebote' }));
    expect(screen.getByLabelText('Vista previa modular de tu avatar')).toHaveAttribute(
      'data-animation',
      'bounce',
    );

    fireEvent.click(screen.getByRole('button', { name: 'Guardar apariencia' }));

    expect(await screen.findByText('Avatar guardado correctamente.')).toBeInTheDocument();
    const putCall = fetchMock.mock.calls.find(
      ([url, init]) => url === '/api/avatar/me' && init?.method === 'PUT',
    );
    expect(putCall).toBeDefined();
    const sentBody = JSON.parse(String(putCall?.[1]?.body)) as Record<string, unknown>;
    expect(sentBody.hatItemId).toBe('h1');
    expect(sentBody.animation).toBe('bounce');
    expect(sentBody.bodyItemId).toBe('b1');
  });
});
