import type { ReactNode } from 'react';
import { Navigate, useLocation } from 'react-router';
import { useCurrentUser } from './auth-hooks';

export function RequireAuth({ children }: { children: ReactNode }) {
  const { data: user, isPending, isError, refetch } = useCurrentUser();
  const location = useLocation();

  if (isPending) {
    return (
      <div className="mx-auto max-w-3xl px-5 py-16 sm:px-8" role="status" aria-live="polite">
        <div className="rounded-[2rem] border border-ink/10 bg-panel/80 p-8 shadow-card">
          <p className="text-sm font-semibold text-ink-soft">Comprobando tu sesión…</p>
          <div className="mt-5 space-y-3" aria-hidden="true">
            <div className="h-4 w-1/2 animate-pulse-soft rounded-full bg-ink/10" />
            <div className="h-4 w-3/4 animate-pulse-soft rounded-full bg-ink/10" />
          </div>
        </div>
      </div>
    );
  }

  if (isError) {
    return (
      <div className="mx-auto max-w-3xl px-5 py-16 sm:px-8">
        <div className="rounded-[2rem] border border-danger/40 bg-panel/85 p-8 shadow-card" role="alert">
          <h1 className="font-display text-3xl font-semibold tracking-tight">
            No pudimos comprobar tu sesión.
          </h1>
          <p className="mt-3 text-sm leading-relaxed text-ink-soft">
            Revisa que la API esté disponible e inténtalo de nuevo.
          </p>
          <button
            type="button"
            onClick={() => void refetch()}
            className="mt-6 rounded-full bg-ink px-5 py-2.5 text-sm font-bold text-cream transition hover:bg-accent hover:text-white"
          >
            Reintentar
          </button>
        </div>
      </div>
    );
  }

  if (!user) {
    return <Navigate to="/login" replace state={{ from: location.pathname }} />;
  }

  return <>{children}</>;
}
