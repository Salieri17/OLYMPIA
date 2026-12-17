import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { RequireAuth } from '../features/auth/RequireAuth';
import { ProfilePage } from './ProfilePage';

function mockJsonResponse(body: unknown, status: number): Response {
  return {
    ok: status >= 200 && status < 300,
    status,
    text: async () => JSON.stringify(body),
  } as unknown as Response;
}

const user = {
  id: '6f3f1d4e-1b2a-4c3d-9e8f-0a1b2c3d4e01',
  email: 'ana@example.com',
  displayName: 'Ana',
  roles: ['Member'],
  permissions: ['profile:read', 'profile:update'],
};

const profile = {
  userId: user.id,
  displayName: 'Ana',
  bio: 'Biografía inicial',
  createdAt: '2026-12-16T10:00:00.000Z',
  updatedAt: '2026-12-16T10:00:00.000Z',
};

function renderProfilePage() {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false, gcTime: Infinity }, mutations: { retry: false } },
  });

  return render(
    <QueryClientProvider client={queryClient}>
      <MemoryRouter initialEntries={['/perfil']}>
        <Routes>
          <Route
            path="/perfil"
            element={
              <RequireAuth>
                <ProfilePage />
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

describe('ProfilePage', () => {
  it('carga el perfil y guarda los cambios contra la API', async () => {
    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      const method = init?.method ?? 'GET';
      if (url === '/api/auth/me') {
        return mockJsonResponse(user, 200);
      }
      if (url === '/api/profiles/me' && method === 'GET') {
        return mockJsonResponse(profile, 200);
      }
      if (url === '/api/profiles/me' && method === 'PUT') {
        return mockJsonResponse(
          {
            ...profile,
            displayName: 'Ana María',
            bio: 'Nueva biografía',
            updatedAt: '2026-12-16T11:00:00.000Z',
          },
          200,
        );
      }
      throw new Error(`Petición inesperada: ${method} ${url}`);
    });
    vi.stubGlobal('fetch', fetchMock);

    renderProfilePage();

    const displayNameInput = await screen.findByLabelText('Nombre visible');
    expect(displayNameInput).toHaveValue('Ana');

    fireEvent.change(displayNameInput, { target: { value: 'Ana María' } });
    fireEvent.change(screen.getByLabelText('Biografía'), { target: { value: 'Nueva biografía' } });
    fireEvent.click(screen.getByRole('button', { name: 'Guardar cambios' }));

    expect(await screen.findByText('Perfil guardado correctamente.')).toBeInTheDocument();
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/profiles/me',
      expect.objectContaining({
        method: 'PUT',
        body: JSON.stringify({ displayName: 'Ana María', bio: 'Nueva biografía' }),
      }),
    );
  });

  it('redirige al login si no hay sesión', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue(
        mockJsonResponse({ status: 401, title: 'No autenticado' }, 401),
      ),
    );

    const queryClient = new QueryClient({
      defaultOptions: { queries: { retry: false, gcTime: Infinity } },
    });
    render(
      <QueryClientProvider client={queryClient}>
        <MemoryRouter initialEntries={['/perfil']}>
          <Routes>
            <Route
              path="/perfil"
              element={
                <RequireAuth>
                  <ProfilePage />
                </RequireAuth>
              }
            />
            <Route path="/login" element={<p>Pantalla de login</p>} />
          </Routes>
        </MemoryRouter>
      </QueryClientProvider>,
    );

    expect(await screen.findByText('Pantalla de login')).toBeInTheDocument();
  });
});
