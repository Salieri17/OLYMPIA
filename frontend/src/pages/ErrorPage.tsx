import { Link, useRouteError } from 'react-router';
import { BrandMark } from '../components/BrandMark';

export function ErrorPage() {
  const error = useRouteError();
  const isDevelopment = import.meta.env.DEV;
  const detail =
    isDevelopment && error instanceof Error ? error.message : 'Ha ocurrido un problema inesperado.';

  return (
    <main className="grid min-h-screen place-items-center bg-paper px-5 py-12 text-ink">
      <div className="w-full max-w-md rounded-[2rem] border border-ink/10 bg-panel/85 p-8 text-center shadow-soft backdrop-blur sm:p-10">
        <BrandMark className="mx-auto h-12 w-12" />
        <p className="mt-6 text-xs font-bold uppercase tracking-[0.2em] text-accent-text">Algo se torció</p>
        <h1 className="mt-3 font-display text-4xl font-semibold tracking-tight">
          No pudimos mostrar esta página.
        </h1>
        <p className="mt-4 text-sm leading-relaxed text-ink-soft">{detail}</p>
        <Link
          to="/"
          className="mt-7 inline-flex items-center justify-center rounded-full bg-ink px-6 py-3 text-sm font-bold text-cream transition hover:bg-accent hover:text-white"
        >
          Volver al inicio
        </Link>
      </div>
    </main>
  );
}
