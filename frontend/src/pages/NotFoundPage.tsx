import { Link } from 'react-router';
import { BrandMark } from '../components/BrandMark';

export function NotFoundPage() {
  return (
    <section className="mx-auto grid max-w-3xl place-items-center px-5 py-16 sm:px-8 sm:py-24">
      <div className="w-full rounded-[2rem] border border-ink/10 bg-panel/85 p-8 text-center shadow-soft backdrop-blur sm:p-10">
        <BrandMark className="mx-auto h-12 w-12" />
        <p className="mt-6 text-xs font-bold uppercase tracking-[0.2em] text-accent-text">Error 404</p>
        <h1 className="mt-3 font-display text-4xl font-semibold tracking-tight">
          Esta página aún no existe.
        </h1>
        <p className="mt-4 text-sm leading-relaxed text-ink-soft">
          Puede que el enlace haya cambiado o que esta sección llegue en una fase posterior.
        </p>
        <Link
          to="/"
          className="mt-7 inline-flex items-center justify-center rounded-full bg-ink px-6 py-3 text-sm font-bold text-cream transition hover:bg-accent hover:text-white"
        >
          Volver al inicio
        </Link>
      </div>
    </section>
  );
}
