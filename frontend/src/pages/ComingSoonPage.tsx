import { Link } from 'react-router';

interface ComingSoonPageProps {
  title: string;
  description: string;
  phase: string;
}

export function ComingSoonPage({ title, description, phase }: ComingSoonPageProps) {
  return (
    <section className="mx-auto max-w-4xl px-5 py-14 sm:px-8 sm:py-20">
      <div className="rounded-[2rem] border border-ink/10 bg-panel/80 p-7 shadow-soft sm:p-10">
        <p className="inline-flex items-center gap-2 rounded-full border border-violet/20 bg-violet/10 px-3 py-1.5 text-[11px] font-bold uppercase tracking-[0.16em] text-violet">
          Próximamente · {phase}
        </p>
        <h1 className="mt-5 font-display text-4xl font-semibold tracking-tight text-balance sm:text-5xl">
          {title}
        </h1>
        <p className="mt-4 max-w-2xl text-base leading-relaxed text-ink-soft">{description}</p>
        <p className="mt-6 text-sm leading-relaxed text-ink/65">
          Esta sección todavía no forma parte de la fase actual. Preferimos mostrarla así antes que
          enseñar datos simulados o funcionalidades incompletas.
        </p>
        <Link
          to="/"
          className="mt-8 inline-flex rounded-full bg-ink px-6 py-3 text-sm font-bold text-cream transition hover:bg-violet"
        >
          Volver al inicio
        </Link>
      </div>
    </section>
  );
}
