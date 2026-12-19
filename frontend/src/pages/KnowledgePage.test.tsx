import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { RequireAuth } from '../features/auth/RequireAuth';
import { KnowledgePage } from './KnowledgePage';

function mockJsonResponse(body: unknown, status: number): Response {
  return {
    ok: status >= 200 && status < 300,
    status,
    text: async () => JSON.stringify(body),
  } as unknown as Response;
}

const user = {
  id: '6f3f1d4e-1b2a-4c3d-9e8f-0a1b2c3d4e01',
  email: 'knowledge@example.com',
  displayName: 'Knowledge',
  roles: ['Member'],
  permissions: ['knowledge:read', 'knowledge:update'],
};

const document = {
  id: 'd1',
  title: 'Biología celular',
  originalFileName: 'biologia.txt',
  contentType: 'text/plain',
  sizeBytes: 2048,
  status: 'ready',
  failureReason: null,
  extractedCharacterCount: 1200,
  chunkCount: 2,
  embeddingModel: 'local-hash-384-v1',
  sourceType: 'user-upload',
  privacy: 'private',
  license: 'private-use',
  permissions: 'owner-only',
  provenance: 'upload',
  moderationStatus: 'not-required',
  author: 'knowledge@example.com',
  createdAt: '2026-12-16T10:00:00.000Z',
  updatedAt: '2026-12-16T10:00:05.000Z',
  processedAt: '2026-12-16T10:00:05.000Z',
};

function renderKnowledgePage() {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false, gcTime: Infinity }, mutations: { retry: false } },
  });

  return render(
    <QueryClientProvider client={queryClient}>
      <MemoryRouter initialEntries={['/conocimiento']}>
        <Routes>
          <Route
            path="/conocimiento"
            element={
              <RequireAuth>
                <KnowledgePage />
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

describe('KnowledgePage', () => {
  it('lista documentos privados y muestra resultados de búsqueda semántica', async () => {
    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      const method = init?.method ?? 'GET';
      if (url === '/api/auth/me') {
        return mockJsonResponse(user, 200);
      }
      if (url === '/api/knowledge/documents' && method === 'GET') {
        return mockJsonResponse([document], 200);
      }
      if (url === '/api/knowledge/search' && method === 'POST') {
        return mockJsonResponse(
          {
            query: 'fotosíntesis',
            results: [
              {
                chunkId: 'c1',
                documentId: 'd1',
                documentTitle: 'Biología celular',
                originalFileName: 'biologia.txt',
                chunkIndex: 0,
                content: 'La fotosíntesis transforma la luz en energía química.',
                score: 0.87,
              },
            ],
          },
          200,
        );
      }

      throw new Error(`Petición inesperada: ${method} ${url}`);
    });
    vi.stubGlobal('fetch', fetchMock);

    renderKnowledgePage();

    expect(await screen.findByText('Biología celular')).toBeInTheDocument();
    expect(screen.getByText('Listo')).toBeInTheDocument();
    expect(screen.getByText(/2 fragmentos/)).toBeInTheDocument();

    fireEvent.change(screen.getByLabelText('Consulta de búsqueda'), {
      target: { value: 'fotosíntesis' },
    });
    fireEvent.click(screen.getByRole('button', { name: 'Buscar' }));

    expect(
      await screen.findByText('La fotosíntesis transforma la luz en energía química.'),
    ).toBeInTheDocument();
    expect(screen.getByText('Similitud 87%')).toBeInTheDocument();
  });

  it('sube un documento mediante multipart y refresca la biblioteca', async () => {
    let uploaded = false;
    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      const method = init?.method ?? 'GET';
      if (url === '/api/auth/me') {
        return mockJsonResponse(user, 200);
      }
      if (url === '/api/knowledge/documents' && method === 'GET') {
        return mockJsonResponse(uploaded ? [document] : [], 200);
      }
      if (url === '/api/knowledge/documents' && method === 'POST') {
        uploaded = true;
        return mockJsonResponse({ ...document, status: 'pending' }, 201);
      }

      throw new Error(`Petición inesperada: ${method} ${url}`);
    });
    vi.stubGlobal('fetch', fetchMock);

    renderKnowledgePage();

    expect(await screen.findByText('Tu biblioteca está vacía.')).toBeInTheDocument();

    const file = new File(['La fotosíntesis convierte luz en energía.'], 'apuntes.txt', {
      type: 'text/plain',
    });
    fireEvent.change(screen.getByLabelText('Archivo'), { target: { files: [file] } });
    fireEvent.change(screen.getByLabelText(/Título/), { target: { value: 'Apuntes' } });
    fireEvent.click(screen.getByRole('button', { name: 'Subir documento' }));

    expect(await screen.findByText('Documento subido. Se está procesando en segundo plano.')).toBeInTheDocument();
    expect(await screen.findByText('Biología celular')).toBeInTheDocument();

    const uploadCall = fetchMock.mock.calls.find(
      ([url, init]) => url === '/api/knowledge/documents' && init?.method === 'POST',
    );
    expect(uploadCall).toBeDefined();
    expect(uploadCall?.[1]?.body).toBeInstanceOf(FormData);
    const sentForm = uploadCall?.[1]?.body as FormData;
    expect(sentForm.get('title')).toBe('Apuntes');
    expect((sentForm.get('file') as File).name).toBe('apuntes.txt');
  });

  it('permite reintentar un documento fallido', async () => {
    let retried = false;
    const failedDocument = {
      ...document,
      status: 'failed',
      failureReason: 'No se pudo extraer ni indexar el texto del documento.',
      chunkCount: 0,
      extractedCharacterCount: 0,
      embeddingModel: null,
      processedAt: null,
    };
    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      const method = init?.method ?? 'GET';
      if (url === '/api/auth/me') {
        return mockJsonResponse(user, 200);
      }
      if (url === '/api/knowledge/documents' && method === 'GET') {
        return mockJsonResponse([retried ? { ...failedDocument, status: 'pending', failureReason: null } : failedDocument], 200);
      }
      if (url === `/api/knowledge/documents/${failedDocument.id}/retry` && method === 'POST') {
        retried = true;
        return mockJsonResponse({ ...failedDocument, status: 'pending', failureReason: null }, 200);
      }

      throw new Error(`Petición inesperada: ${method} ${url}`);
    });
    vi.stubGlobal('fetch', fetchMock);

    renderKnowledgePage();

    expect(await screen.findByText('Biología celular')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Reintentar Biología celular' }));

    expect(await screen.findByText('Pendiente')).toBeInTheDocument();
    expect(
      fetchMock.mock.calls.some(
        ([url, init]) => url === `/api/knowledge/documents/${failedDocument.id}/retry` && init?.method === 'POST',
      ),
    ).toBe(true);
  });
});
