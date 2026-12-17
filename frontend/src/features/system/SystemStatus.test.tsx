import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { SystemStatus } from './SystemStatus';

function renderSystemStatus() {
  const queryClient = new QueryClient({
    defaultOptions: {
      queries: {
        retry: false,
        gcTime: Infinity,
      },
    },
  });

  return render(
    <QueryClientProvider client={queryClient}>
      <SystemStatus />
    </QueryClientProvider>,
  );
}

function mockJsonResponse(body: unknown, status: number): Response {
  return {
    ok: status >= 200 && status < 300,
    status,
    text: async () => JSON.stringify(body),
  } as unknown as Response;
}

function healthPayload(status: 'healthy' | 'unhealthy', postgres: 'healthy' | 'unhealthy') {
  return {
    status,
    checks: { postgres },
    timestamp: '2026-12-15T12:00:00.000Z',
  };
}

afterEach(() => {
  vi.unstubAllGlobals();
});

describe('SystemStatus', () => {
  it('muestra API y base de datos conectadas cuando la readiness es healthy', async () => {
    const fetchMock = vi
      .fn()
      .mockResolvedValue(mockJsonResponse(healthPayload('healthy', 'healthy'), 200));
    vi.stubGlobal('fetch', fetchMock);

    renderSystemStatus();

    expect(await screen.findByText('Conectada')).toBeInTheDocument();
    expect(screen.getByText('Lista')).toBeInTheDocument();
    expect(
      await screen.findByText('API y base de datos responden correctamente. La base técnica está lista.'),
    ).toBeInTheDocument();
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/health/ready',
      expect.objectContaining({ headers: { Accept: 'application/json' } }),
    );
  });

  it('mantiene la API conectada y marca PostgreSQL no disponible ante un 503', async () => {
    const fetchMock = vi
      .fn()
      .mockResolvedValue(mockJsonResponse(healthPayload('unhealthy', 'unhealthy'), 503));
    vi.stubGlobal('fetch', fetchMock);

    renderSystemStatus();

    expect(await screen.findByText('No disponible')).toBeInTheDocument();
    expect(screen.getByText('Conectada')).toBeInTheDocument();
    expect(
      screen.getByText(
        'La API responde, pero PostgreSQL no está disponible. Levanta la base de datos con Docker Compose.',
      ),
    ).toBeInTheDocument();
  });

  it('muestra el error de conexión y permite volver a comprobar', async () => {
    const fetchMock = vi
      .fn()
      .mockRejectedValueOnce(new TypeError('Failed to fetch'))
      .mockResolvedValueOnce(mockJsonResponse(healthPayload('healthy', 'healthy'), 200));
    vi.stubGlobal('fetch', fetchMock);

    renderSystemStatus();

    expect(await screen.findByText('Sin conexión')).toBeInTheDocument();
    expect(screen.getByText('Sin datos')).toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: /volver a comprobar/i }));

    expect(await screen.findByText('Conectada')).toBeInTheDocument();
    expect(await screen.findByText('Lista')).toBeInTheDocument();
    expect(fetchMock).toHaveBeenCalledTimes(2);
  });
});
