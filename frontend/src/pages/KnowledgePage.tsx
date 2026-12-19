import { useRef, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import type { KnowledgeDocument } from '../features/knowledge/knowledge-api';
import {
  deleteKnowledgeDocument,
  getKnowledgeDocuments,
  retryKnowledgeDocument,
  searchKnowledge,
  uploadKnowledgeDocument,
} from '../features/knowledge/knowledge-api';
import { ApiError } from '../lib/api-client';

const statusLabels: Record<KnowledgeDocument['status'], string> = {
  pending: 'Pendiente',
  processing: 'Procesando',
  ready: 'Listo',
  failed: 'Error',
};

const statusStyles: Record<KnowledgeDocument['status'], string> = {
  pending: 'bg-warning/15 text-ink',
  processing: 'bg-info/15 text-ink',
  ready: 'bg-success/15 text-ink',
  failed: 'bg-danger/15 text-ink',
};

function formatSize(bytes: number): string {
  if (bytes < 1024) {
    return `${bytes} B`;
  }
  if (bytes < 1024 * 1024) {
    return `${(bytes / 1024).toFixed(1)} KB`;
  }
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}

function formatDate(value: string): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return value;
  }

  return new Intl.DateTimeFormat('es', {
    day: '2-digit',
    month: 'short',
    hour: '2-digit',
    minute: '2-digit',
  }).format(date);
}

export function KnowledgePage() {
  const queryClient = useQueryClient();
  const fileInputRef = useRef<HTMLInputElement>(null);
  const [file, setFile] = useState<File | null>(null);
  const [title, setTitle] = useState('');
  const [query, setQuery] = useState('');

  const documentsQuery = useQuery({
    queryKey: ['knowledge', 'documents'],
    queryFn: ({ signal }) => getKnowledgeDocuments(signal),
    refetchInterval: (queryState) => {
      const documents = queryState.state.data;
      return documents?.some((document) => document.status === 'pending' || document.status === 'processing')
        ? 1500
        : false;
    },
  });

  const uploadMutation = useMutation({
    mutationFn: uploadKnowledgeDocument,
    onSuccess: () => {
      setFile(null);
      setTitle('');
      if (fileInputRef.current) {
        fileInputRef.current.value = '';
      }
      void queryClient.invalidateQueries({ queryKey: ['knowledge', 'documents'] });
    },
  });

  const deleteMutation = useMutation({
    mutationFn: deleteKnowledgeDocument,
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['knowledge', 'documents'] });
    },
  });

  const retryMutation = useMutation({
    mutationFn: retryKnowledgeDocument,
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['knowledge', 'documents'] });
    },
  });

  const searchMutation = useMutation({
    mutationFn: searchKnowledge,
  });

  const uploadFieldErrors = uploadMutation.error instanceof ApiError ? uploadMutation.error.fieldErrors : {};
  const uploadGeneralError =
    uploadMutation.error instanceof ApiError && Object.keys(uploadMutation.error.fieldErrors).length === 0
      ? uploadMutation.error.message
      : uploadMutation.error && !(uploadMutation.error instanceof ApiError)
        ? 'No se pudo subir el documento. Inténtalo de nuevo.'
        : null;

  const documents = documentsQuery.data ?? [];
  const searchFieldErrors = searchMutation.error instanceof ApiError ? searchMutation.error.fieldErrors : {};
  const searchGeneralError =
    searchMutation.error instanceof ApiError && Object.keys(searchMutation.error.fieldErrors).length === 0
      ? searchMutation.error.message
      : searchMutation.error && !(searchMutation.error instanceof ApiError)
        ? 'No se pudo completar la búsqueda. Inténtalo de nuevo.'
        : null;

  function handleUpload(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!file) {
      return;
    }

    uploadMutation.mutate({
      file,
      title,
      license: 'private-use',
    });
  }

  function handleDelete(document: KnowledgeDocument) {
    if (
      typeof window.confirm === 'function' &&
      !window.confirm(`¿Eliminar "${document.title}" y todos sus fragmentos indexados?`)
    ) {
      return;
    }

    deleteMutation.mutate(document.id);
  }

  function handleSearch(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    searchMutation.mutate({ query, limit: 5 });
  }

  const readyCount = documents.filter((document) => document.status === 'ready').length;

  return (
    <section className="mx-auto max-w-6xl px-5 py-10 sm:px-8 sm:py-14">
      <div className="mb-8">
        <p className="text-xs font-bold uppercase tracking-[0.2em] text-accent-text">Fase 3 · Knowledge Engine</p>
        <h1 className="mt-2 font-display text-4xl font-semibold tracking-tight sm:text-5xl">Tu conocimiento personal</h1>
        <p className="mt-3 max-w-3xl text-sm leading-relaxed text-ink-soft sm:text-base">
          Sube documentos privados, deja que se procesen en segundo plano y búscalos semánticamente.
          Tus archivos son solo tuyos: no se comparten ni alimentan contenido público.
        </p>
      </div>

      <div className="grid gap-6 lg:grid-cols-[0.95fr_1.05fr] lg:items-start">
        <section className="rounded-[2rem] border border-ink/10 bg-panel/85 p-6 shadow-soft sm:p-8">
          <p className="text-xs font-bold uppercase tracking-[0.2em] text-accent-text">Subir documento</p>
          <h2 className="mt-1 font-display text-2xl font-semibold tracking-tight">Añade una fuente privada</h2>
          <p className="mt-2 text-xs leading-relaxed text-ink/65">
            Formatos admitidos: TXT, MD y PDF (máximo 100 MB por defecto). El texto se extrae, se
            fragmenta y se indexa con embeddings para poder buscarlo.
          </p>

          <form onSubmit={handleUpload} noValidate className="mt-5 space-y-4">
            {uploadGeneralError ? (
              <p role="alert" className="rounded-2xl border border-danger/40 bg-danger/10 px-4 py-3 text-sm font-semibold text-ink">
                {uploadGeneralError}
              </p>
            ) : null}

            {uploadMutation.isSuccess ? (
              <p role="status" className="rounded-2xl border border-success/50 bg-success/15 px-4 py-3 text-sm font-semibold text-ink">
                Documento subido. Se está procesando en segundo plano.
              </p>
            ) : null}

            <div>
              <label htmlFor="knowledge-file" className="block text-sm font-bold text-ink">
                Archivo
              </label>
              <input
                ref={fileInputRef}
                id="knowledge-file"
                type="file"
                accept=".txt,.md,.markdown,.pdf,text/plain,text/markdown,application/pdf"
                onChange={(event) => {
                  setFile(event.target.files?.[0] ?? null);
                  uploadMutation.reset();
                }}
                aria-invalid={uploadFieldErrors.file ? true : undefined}
                aria-describedby={uploadFieldErrors.file ? 'knowledge-file-error' : undefined}
                className="mt-2 block w-full cursor-pointer rounded-2xl border border-ink/15 bg-paper/60 px-4 py-3 text-sm text-ink file:mr-3 file:rounded-full file:border-0 file:bg-accent file:px-4 file:py-2 file:text-xs file:font-bold file:text-white"
              />
              {uploadFieldErrors.file ? (
                <p id="knowledge-file-error" role="alert" className="mt-2 text-xs font-semibold text-danger">
                  {uploadFieldErrors.file[0]}
                </p>
              ) : null}
            </div>

            <div>
              <label htmlFor="knowledge-title" className="block text-sm font-bold text-ink">
                Título <span className="font-normal text-ink/55">(opcional)</span>
              </label>
              <input
                id="knowledge-title"
                type="text"
                maxLength={160}
                value={title}
                onChange={(event) => setTitle(event.target.value)}
                aria-invalid={uploadFieldErrors.title ? true : undefined}
                aria-describedby={uploadFieldErrors.title ? 'knowledge-title-error' : undefined}
                className="mt-2 w-full rounded-2xl border border-ink/15 bg-paper/60 px-4 py-3 text-sm text-ink outline-none transition focus:border-accent"
                placeholder="Se usará el nombre del archivo si lo dejas vacío"
              />
              {uploadFieldErrors.title ? (
                <p id="knowledge-title-error" role="alert" className="mt-2 text-xs font-semibold text-danger">
                  {uploadFieldErrors.title[0]}
                </p>
              ) : null}
            </div>

            <button
              type="submit"
              disabled={!file || uploadMutation.isPending}
              className="w-full rounded-full bg-accent px-5 py-3 text-sm font-bold text-white transition hover:bg-accent-strong disabled:cursor-not-allowed disabled:opacity-55"
            >
              {uploadMutation.isPending ? 'Subiendo…' : 'Subir documento'}
            </button>
          </form>
        </section>

        <section className="rounded-[2rem] border border-ink/10 bg-panel/85 p-6 shadow-soft sm:p-8">
          <p className="text-xs font-bold uppercase tracking-[0.2em] text-accent-text">Búsqueda semántica</p>
          <h2 className="mt-1 font-display text-2xl font-semibold tracking-tight">Encuentra ideas en tus documentos</h2>
          <form onSubmit={handleSearch} className="mt-5 flex flex-col gap-3 sm:flex-row">
            <label htmlFor="knowledge-query" className="sr-only">
              Consulta de búsqueda
            </label>
            <input
              id="knowledge-query"
              type="search"
              value={query}
              onChange={(event) => setQuery(event.target.value)}
              aria-invalid={searchFieldErrors.query ? true : undefined}
              aria-describedby={searchFieldErrors.query ? 'knowledge-query-error' : undefined}
              className="min-w-0 flex-1 rounded-2xl border border-ink/15 bg-paper/60 px-4 py-3 text-sm text-ink outline-none transition focus:border-accent"
              placeholder="¿Qué quieres recordar?"
            />
            <button
              type="submit"
              disabled={searchMutation.isPending}
              className="rounded-full bg-ink px-5 py-3 text-sm font-bold text-cream transition hover:bg-accent hover:text-white disabled:opacity-60"
            >
              {searchMutation.isPending ? 'Buscando…' : 'Buscar'}
            </button>
          </form>

          {searchFieldErrors.query || searchFieldErrors.limit ? (
            <p role="alert" className="mt-3 text-xs font-semibold text-danger">
              {searchFieldErrors.query?.[0] ?? searchFieldErrors.limit?.[0]}
            </p>
          ) : null}
          {searchGeneralError ? (
            <p role="alert" className="mt-3 rounded-2xl border border-danger/40 bg-danger/10 px-4 py-3 text-sm font-semibold text-ink">
              {searchGeneralError}
            </p>
          ) : null}

          <div className="mt-5">
            {searchMutation.isPending ? (
              <p className="text-sm text-ink-soft">Buscando fragmentos relevantes…</p>
            ) : searchMutation.isSuccess ? (
              searchMutation.data.results.length === 0 ? (
                <p role="status" className="rounded-2xl border border-ink/10 bg-paper/60 px-4 py-5 text-sm text-ink-soft">
                  No hay fragmentos que coincidan con «{searchMutation.data.query}». Sube un documento
                  listo o prueba otra consulta.
                </p>
              ) : (
                <ul className="space-y-3" aria-label="Resultados de búsqueda">
                  {searchMutation.data.results.map((result) => (
                    <li key={result.chunkId} className="rounded-2xl border border-ink/10 bg-paper/55 p-4">
                      <div className="flex flex-wrap items-center justify-between gap-2">
                        <p className="text-sm font-bold text-ink">{result.documentTitle}</p>
                        <span className="rounded-full bg-accent/10 px-2.5 py-0.5 text-[11px] font-bold text-accent-text">
                          Similitud {Math.round(result.score * 100)}%
                        </span>
                      </div>
                      <p className="mt-1 text-[11px] text-ink/55">
                        {result.originalFileName} · fragmento {result.chunkIndex + 1}
                      </p>
                      <p className="mt-2 text-sm leading-relaxed text-ink-soft">{result.content}</p>
                    </li>
                  ))}
                </ul>
              )
            ) : (
              <p className="rounded-2xl border border-dashed border-ink/15 px-4 py-5 text-sm text-ink-soft">
                Haz una pregunta sobre el contenido de tus documentos procesados.
              </p>
            )}
          </div>
        </section>
      </div>

      <section className="mt-8 rounded-[2rem] border border-ink/10 bg-panel/85 p-6 shadow-soft sm:p-8">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <p className="text-xs font-bold uppercase tracking-[0.2em] text-accent-text">Biblioteca privada</p>
            <h2 className="mt-1 font-display text-3xl font-semibold tracking-tight">Mis documentos</h2>
          </div>
          <span className="rounded-full border border-ink/10 bg-paper/70 px-3 py-1 text-xs font-bold text-ink/65">
            {documents.length} documentos · {readyCount} listos
          </span>
        </div>

        {deleteMutation.isError ? (
          <p role="alert" className="mt-4 rounded-2xl border border-danger/40 bg-danger/10 px-4 py-3 text-sm font-semibold text-ink">
            No se pudo eliminar el documento. Inténtalo de nuevo.
          </p>
        ) : null}
        {retryMutation.isError ? (
          <p role="alert" className="mt-4 rounded-2xl border border-danger/40 bg-danger/10 px-4 py-3 text-sm font-semibold text-ink">
            {retryMutation.error instanceof ApiError
              ? retryMutation.error.message
              : 'No se pudo reintentar el documento. Inténtalo de nuevo.'}
          </p>
        ) : null}

        {documentsQuery.isPending ? (
          <div className="mt-6 space-y-3" role="status" aria-live="polite">
            <p className="text-sm font-semibold text-ink-soft">Cargando tus documentos…</p>
            <div className="h-20 animate-pulse-soft rounded-2xl bg-ink/10" aria-hidden="true" />
            <div className="h-20 animate-pulse-soft rounded-2xl bg-ink/10" aria-hidden="true" />
          </div>
        ) : documentsQuery.isError ? (
          <div className="mt-6 rounded-2xl border border-danger/40 bg-danger/10 p-5" role="alert">
            <p className="text-sm font-semibold text-ink">No pudimos cargar tus documentos.</p>
            <button
              type="button"
              onClick={() => void documentsQuery.refetch()}
              className="mt-3 rounded-full bg-ink px-4 py-2 text-xs font-bold text-cream transition hover:bg-accent hover:text-white"
            >
              Reintentar
            </button>
          </div>
        ) : documents.length === 0 ? (
          <div className="mt-6 rounded-2xl border border-dashed border-ink/20 px-5 py-10 text-center">
            <p className="font-display text-2xl font-semibold tracking-tight">Tu biblioteca está vacía.</p>
            <p className="mx-auto mt-2 max-w-md text-sm leading-relaxed text-ink-soft">
              Sube tu primer apunte, artículo o PDF privado para empezar a construir tu conocimiento
              personal.
            </p>
          </div>
        ) : (
          <ul className="mt-6 space-y-3" aria-label="Documentos privados">
            {documents.map((document) => (
              <li
                key={document.id}
                className="flex flex-col gap-4 rounded-2xl border border-ink/10 bg-paper/55 p-4 sm:flex-row sm:items-center sm:justify-between sm:p-5"
              >
                <div className="min-w-0">
                  <div className="flex flex-wrap items-center gap-2">
                    <p className="break-words text-base font-bold text-ink">{document.title}</p>
                    <span
                      className={`rounded-full px-2.5 py-1 text-[11px] font-bold ${statusStyles[document.status]}`}
                    >
                      {statusLabels[document.status]}
                    </span>
                    <span className="rounded-full border border-ink/10 px-2.5 py-1 text-[10px] font-bold uppercase tracking-wide text-ink/55">
                      Privado
                    </span>
                  </div>
                  <p className="mt-1 break-all text-xs text-ink/60">
                    {document.originalFileName} · {formatSize(document.sizeBytes)} ·{' '}
                    {formatDate(document.createdAt)}
                  </p>
                  {document.status === 'ready' ? (
                    <p className="mt-1 text-xs text-ink/60">
                      {document.chunkCount} fragmentos · {document.extractedCharacterCount} caracteres ·{' '}
                      {document.embeddingModel}
                    </p>
                  ) : null}
                  {document.status === 'failed' && document.failureReason ? (
                    <p className="mt-2 text-xs font-semibold text-danger" role="alert">
                      {document.failureReason}
                    </p>
                  ) : null}
                </div>

                <div className="flex shrink-0 flex-wrap items-center gap-2 self-start sm:self-center">
                  {document.status === 'failed' ? (
                    <button
                      type="button"
                      onClick={() => retryMutation.mutate(document.id)}
                      disabled={retryMutation.isPending || deleteMutation.isPending}
                      aria-label={`Reintentar ${document.title}`}
                      className="rounded-full bg-ink px-4 py-2 text-xs font-bold text-cream transition hover:bg-accent hover:text-white disabled:opacity-50"
                    >
                      {retryMutation.isPending ? 'Reintentando…' : 'Reintentar'}
                    </button>
                  ) : null}
                  <button
                    type="button"
                    onClick={() => handleDelete(document)}
                    disabled={deleteMutation.isPending || retryMutation.isPending}
                    aria-label={`Eliminar ${document.title}`}
                    className="rounded-full border border-danger/40 px-4 py-2 text-xs font-bold text-ink transition hover:bg-danger/10 disabled:opacity-50"
                  >
                    Eliminar
                  </button>
                </div>
              </li>
            ))}
          </ul>
        )}
      </section>
    </section>
  );
}
