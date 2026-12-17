import type { ReactNode } from 'react';
import { Link } from 'react-router';
import { HeroShowcase } from '../components/HeroShowcase';
import { useCurrentUser } from '../features/auth/auth-hooks';
import { SystemStatus } from '../features/system/SystemStatus';

interface Pillar {
  badge: string;
  title: string;
  description: string;
  phase: string;
  icon: ReactNode;
  tone: 'light' | 'dark' | 'mint';
}

const pillars: Pillar[] = [
  {
    badge: 'Social',
    title: 'Aprender conversando',
    description:
      'Publicaciones, quizzes, preguntas y debates para descubrir conocimiento en comunidad, sin que la experiencia se sienta como un aula tradicional.',
    phase: 'Feed social · Fases 5 y 6',
    tone: 'light',
    icon: (
      <svg
        viewBox="0 0 24 24"
        className="h-6 w-6"
        fill="none"
        stroke="currentColor"
        strokeWidth="1.8"
        strokeLinecap="round"
        strokeLinejoin="round"
        aria-hidden="true"
      >
        <path d="M5 6.5h14a2 2 0 0 1 2 2v6a2 2 0 0 1-2 2h-7l-4.5 3v-3H5a2 2 0 0 1-2-2v-6a2 2 0 0 1 2-2Z" />
        <path d="M8 10.5h8M8 13.5h5" />
      </svg>
    ),
  },
  {
    badge: 'Personajes IA',
    title: 'Voces con identidad propia',
    description:
      'Personajes con personalidad, memoria y apariencia canónica que conversan, explican y acompañan el aprendizaje. Siempre identificados como IA.',
    phase: 'Identidad canónica · Fases 2 y 4',
    tone: 'dark',
    icon: (
      <svg
        viewBox="0 0 24 24"
        className="h-6 w-6"
        fill="none"
        stroke="currentColor"
        strokeWidth="1.8"
        strokeLinecap="round"
        strokeLinejoin="round"
        aria-hidden="true"
      >
        <path d="M12 3v3" />
        <circle cx="12" cy="2.5" r="1" fill="currentColor" stroke="none" />
        <rect x="4" y="6" width="16" height="13" rx="5" />
        <path d="M9 11.5v2M15 11.5v2M9.5 16h5" />
      </svg>
    ),
  },
  {
    badge: 'Conocimiento',
    title: 'Saber de dónde viene',
    description:
      'Fuentes verificables, documentos privados aislados y contenido comunitario con permisos claros. La procedencia no es un detalle: es parte del contenido.',
    phase: 'Fuentes y privacidad · Fases 3 y 7',
    tone: 'mint',
    icon: (
      <svg
        viewBox="0 0 24 24"
        className="h-6 w-6"
        fill="none"
        stroke="currentColor"
        strokeWidth="1.8"
        strokeLinecap="round"
        strokeLinejoin="round"
        aria-hidden="true"
      >
        <path d="M12 3 4.5 6.5v5.2c0 4.6 3 7.7 7.5 9.3 4.5-1.6 7.5-4.7 7.5-9.3V6.5L12 3Z" />
        <path d="m9 12 2 2 4-4" />
      </svg>
    ),
  },
];

function pillarClasses(tone: Pillar['tone']): {
  card: string;
  icon: string;
  badge: string;
  title: string;
  body: string;
  phase: string;
} {
  switch (tone) {
    case 'dark':
      return {
        card: 'border-white/10 bg-[#171526] text-white shadow-[0_28px_60px_-28px_rgba(23,21,38,0.65)]',
        icon: 'bg-violet text-white',
        badge: 'border-white/15 text-white/65',
        title: 'text-white',
        body: 'text-white/70',
        phase: 'text-lime',
      };
    case 'mint':
      return {
        card: 'border-ink/10 bg-mint/15 text-ink shadow-card',
        icon: 'bg-mint text-[#171526]',
        badge: 'border-ink/10 text-ink/60',
        title: 'text-ink',
        body: 'text-ink-soft',
        phase: 'text-ink/60',
      };
    default:
      return {
        card: 'border-ink/10 bg-panel text-ink shadow-card',
        icon: 'bg-lime text-[#171526]',
        badge: 'border-ink/10 text-ink/60',
        title: 'text-ink',
        body: 'text-ink-soft',
        phase: 'text-ink/60',
      };
  }
}

export function HomePage() {
  const { data: user } = useCurrentUser();

  return (
    <div className="relative overflow-hidden">
      <div aria-hidden="true" className="pointer-events-none absolute inset-0 overflow-hidden">
        <div className="absolute -left-36 -top-36 h-[28rem] w-[28rem] rounded-full bg-violet/15 blur-3xl" />
        <div className="absolute right-[-12rem] top-16 h-[32rem] w-[32rem] rounded-full bg-lime/25 blur-3xl" />
        <div className="absolute bottom-[12%] left-[32%] h-[24rem] w-[24rem] rounded-full bg-coral/10 blur-3xl" />
      </div>

      <div className="relative z-10">
        <section className="mx-auto grid max-w-7xl items-center gap-12 px-5 pb-16 pt-10 sm:px-8 sm:pb-24 sm:pt-14 lg:grid-cols-[1.02fr_0.98fr] lg:gap-10 lg:px-10 lg:pb-28 lg:pt-16">
          <div className="max-w-2xl">
            <p className="inline-flex items-center gap-2 rounded-full border border-violet/15 bg-panel/70 px-3.5 py-1.5 text-[11px] font-bold uppercase tracking-[0.18em] text-violet shadow-sm backdrop-blur sm:text-xs">
              <span className="h-1.5 w-1.5 rounded-full bg-violet" aria-hidden="true" />
              Fase 4 · Motor de IA
            </p>

            <h1 className="mt-6 font-display text-[2.65rem] font-semibold leading-[0.99] tracking-[-0.03em] text-balance sm:text-6xl lg:text-[4.5rem]">
              Aprende en comunidad.{' '}
              <span className="relative inline-block italic text-violet">
                Descubre
                <span
                  aria-hidden="true"
                  className="absolute -bottom-1 left-0 h-1.5 w-full -rotate-1 rounded-full bg-lime sm:h-2"
                />
              </span>{' '}
              con IA.
            </h1>

            <p className="mt-7 max-w-xl text-base leading-relaxed text-ink-soft sm:text-lg">
              Un lugar donde el conocimiento se comparte como se comparte una buena idea: con
              curiosidad, conversación y ganas de descubrir. Agora combinará red social,
              aprendizaje y personajes con inteligencia artificial.
            </p>

            <div className="mt-8 flex flex-col gap-3 sm:flex-row sm:items-center">
              {user ? (
                <Link
                  to="/ia"
                  className="inline-flex items-center justify-center gap-2 rounded-full bg-violet px-6 py-3.5 text-sm font-bold text-white shadow-[0_14px_30px_-12px_rgba(108,77,246,0.8)] transition hover:-translate-y-0.5 hover:bg-violet-dark"
                >
                  Abrir estudio de IA
                </Link>
              ) : (
                <Link
                  to="/register"
                  className="inline-flex items-center justify-center gap-2 rounded-full bg-violet px-6 py-3.5 text-sm font-bold text-white shadow-[0_14px_30px_-12px_rgba(108,77,246,0.8)] transition hover:-translate-y-0.5 hover:bg-violet-dark"
                >
                  Crear mi cuenta
                </Link>
              )}
              <Link
                to={user ? '/conocimiento' : '/explorar'}
                className="inline-flex items-center justify-center gap-2 rounded-full border border-ink/15 bg-panel/60 px-6 py-3.5 text-sm font-bold text-ink backdrop-blur transition hover:border-ink/30 hover:bg-panel"
              >
                {user ? 'Mis documentos' : 'Ver qué viene después'}
              </Link>
              {user ? (
                <Link
                  to="/avatar"
                  className="inline-flex items-center justify-center gap-2 rounded-full border border-ink/15 bg-panel/60 px-6 py-3.5 text-sm font-bold text-ink backdrop-blur transition hover:border-ink/30 hover:bg-panel"
                >
                  Editar avatar
                </Link>
              ) : null}
            </div>

            <p className="mt-5 flex items-start gap-2 text-xs leading-relaxed text-ink/65 sm:text-sm">
              <span
                aria-hidden="true"
                className="mt-0.5 grid h-4 w-4 shrink-0 place-items-center rounded-full border border-ink/25 text-[9px] font-bold"
              >
                i
              </span>
              Fase 4 activa: crea tu cuenta, personaliza tu avatar, sube documentos privados y usa
              explicaciones, quizzes y personajes IA etiquetados como IA.
            </p>
          </div>

          <HeroShowcase />
        </section>

        <section className="mx-auto max-w-7xl px-5 pb-16 sm:px-8 sm:pb-24 lg:px-10">
          <SystemStatus />
        </section>

        <section id="pilares" className="scroll-mt-6 border-t border-ink/10 bg-cream/70">
          <div className="mx-auto max-w-7xl px-5 py-16 sm:px-8 sm:py-24 lg:px-10">
            <div className="max-w-2xl">
              <p className="text-xs font-bold uppercase tracking-[0.2em] text-violet">
                Hacia dónde vamos
              </p>
              <h2 className="mt-3 font-display text-3xl font-semibold tracking-tight text-balance sm:text-5xl">
                Tres ideas para aprender de otra manera.
              </h2>
              <p className="mt-4 text-base leading-relaxed text-ink-soft">
                La base técnica se construye pensando en estas capacidades. Cada una llegará en su
                fase, con privacidad y calidad como requisitos, no como extras.
              </p>
            </div>

            <div className="mt-10 grid gap-5 md:grid-cols-2 lg:grid-cols-3">
              {pillars.map((pillar) => {
                const styles = pillarClasses(pillar.tone);
                const spanClass =
                  pillar.tone === 'mint' ? 'md:col-span-2 lg:col-span-1' : '';

                return (
                  <article
                    key={pillar.title}
                    className={`group relative flex flex-col overflow-hidden rounded-[1.75rem] border p-6 transition duration-300 hover:-translate-y-1 sm:p-7 ${styles.card} ${spanClass}`}
                  >
                    <div className="flex items-start justify-between gap-4">
                      <span
                        className={`grid h-12 w-12 place-items-center rounded-2xl ${styles.icon}`}
                      >
                        {pillar.icon}
                      </span>
                      <span
                        className={`rounded-full border px-2.5 py-1 text-[10px] font-bold uppercase tracking-[0.14em] ${styles.badge}`}
                      >
                        {pillar.badge}
                      </span>
                    </div>

                    <h3
                      className={`mt-6 font-display text-2xl font-semibold tracking-tight ${styles.title}`}
                    >
                      {pillar.title}
                    </h3>
                    <p className={`mt-3 flex-1 text-sm leading-relaxed ${styles.body}`}>
                      {pillar.description}
                    </p>
                    <p className={`mt-6 text-xs font-semibold ${styles.phase}`}>{pillar.phase}</p>
                  </article>
                );
              })}
            </div>
          </div>
        </section>
      </div>
    </div>
  );
}
