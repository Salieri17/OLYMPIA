export function HeroShowcase() {
  return (
    <div className="relative mx-auto w-full max-w-[34rem]">
      <div
        aria-hidden="true"
        className="absolute -left-6 top-10 hidden h-28 w-28 rounded-full bg-accent/15 blur-2xl sm:block"
      />
      <div
        aria-hidden="true"
        className="absolute -right-8 bottom-20 hidden h-36 w-36 rounded-full bg-slate-400/25 blur-3xl sm:block"
      />

      <div className="relative overflow-hidden rounded-[2.5rem] border border-white/10 bg-[#171b21] p-3 shadow-[0_40px_80px_-30px_rgba(15,23,42,0.45)] sm:p-4">
        <div className="relative aspect-[4/4.35] overflow-hidden rounded-[2rem] bg-[radial-gradient(circle_at_30%_20%,#2a3140_0%,#1b1f27_46%,#12151a_100%)]">
          <div
            aria-hidden="true"
            className="absolute inset-0 opacity-[0.14] [background-image:radial-gradient(rgba(255,255,255,0.6)_1px,transparent_1px)] [background-size:22px_22px]"
          />
          <div
            aria-hidden="true"
            className="absolute left-1/2 top-1/2 h-[72%] w-[72%] -translate-x-1/2 -translate-y-1/2 rounded-full border border-white/10"
          />
          <div
            aria-hidden="true"
            className="absolute left-1/2 top-1/2 h-[98%] w-[98%] -translate-x-1/2 -translate-y-1/2 rounded-full border border-dashed border-white/10"
          />

          <div className="absolute left-4 top-4 z-30 inline-flex items-center gap-2 rounded-full border border-white/15 bg-white/10 px-3 py-1.5 text-[10px] font-bold uppercase tracking-[0.18em] text-white/80 backdrop-blur sm:left-5 sm:top-5 sm:text-[11px]">
            <span className="h-1.5 w-1.5 rounded-full bg-blue-400" aria-hidden="true" />
            Vista conceptual
          </div>

          <div className="absolute left-1/2 top-[52%] z-10 flex -translate-x-1/2 -translate-y-1/2 flex-col items-center sm:top-[54%]">
            <div className="relative animate-float">
              <span className="absolute -right-2 -top-1 z-10 rounded-full bg-accent px-2 py-0.5 text-[10px] font-extrabold tracking-wide text-white shadow-lg sm:-right-3 sm:-top-2">
                IA
              </span>
              <svg
                viewBox="0 0 180 180"
                className="h-32 w-32 drop-shadow-[0_28px_30px_rgba(10,12,18,0.45)] sm:h-44 sm:w-44"
                role="img"
                aria-label="Personaje IA ilustrativo, pendiente de identidad canónica"
              >
                <defs>
                  <linearGradient id="character-gradient" x1="0" y1="0" x2="1" y2="1">
                    <stop offset="0%" stopColor="#93b4f5" />
                    <stop offset="52%" stopColor="#4b6baf" />
                    <stop offset="100%" stopColor="#24324d" />
                  </linearGradient>
                  <linearGradient id="character-shine" x1="0" y1="0" x2="0" y2="1">
                    <stop offset="0%" stopColor="#FFFFFF" stopOpacity="0.38" />
                    <stop offset="100%" stopColor="#FFFFFF" stopOpacity="0" />
                  </linearGradient>
                </defs>
                <path
                  d="M90 20c32 0 62 23 62 64 0 44-27 80-62 80s-62-36-62-80c0-41 30-64 62-64Z"
                  fill="url(#character-gradient)"
                />
                <path
                  d="M51 56c10-17 25-25 41-25 15 0 29 7 39 20-16-7-34-9-52-4-11 3-20 8-28 9Z"
                  fill="url(#character-shine)"
                />
                <rect x="43" y="68" width="94" height="48" rx="24" fill="#171b21" />
                <rect x="64" y="82" width="14" height="20" rx="7" fill="#F8FAFC" />
                <rect x="102" y="82" width="14" height="20" rx="7" fill="#F8FAFC" />
                <circle cx="58" cy="106" r="5" fill="#94A3B8" opacity="0.8" />
                <circle cx="122" cy="106" r="5" fill="#94A3B8" opacity="0.8" />
                <path
                  d="M90 22c0-10 6-16 15-17"
                  fill="none"
                  stroke="#93C5FD"
                  strokeWidth="5"
                  strokeLinecap="round"
                />
                <circle cx="108" cy="5" r="5" fill="#93C5FD" />
              </svg>
            </div>
            <div className="mt-1 hidden rounded-full border border-white/15 bg-black/45 px-3 py-1 text-[10px] font-medium tracking-wide text-white/75 backdrop-blur sm:block sm:text-[11px]">
              Identidad canónica · Fase 4
            </div>
          </div>

          <div className="absolute left-[4%] top-[11%] z-20 w-[44%] max-w-[13.5rem] animate-float-slow rounded-2xl border border-white/15 bg-white/95 p-3 text-slate-900 shadow-xl sm:top-[15%] sm:p-4">
            <div className="flex items-center gap-2 text-[9px] font-bold uppercase tracking-[0.16em] text-blue-700 sm:text-[10px]">
              <span
                className="grid h-5 w-5 place-items-center rounded-md bg-blue-600/10 font-sans"
                aria-hidden="true"
              >
                +
              </span>
              Concepto
            </div>
            <p className="mt-2 font-display text-sm font-semibold leading-tight sm:text-base">
              ¿Por qué el cielo es azul?
            </p>
            <div className="mt-2.5 flex gap-1" aria-hidden="true">
              <span className="h-1.5 w-8 rounded-full bg-blue-600/70" />
              <span className="h-1.5 w-4 rounded-full bg-blue-600/25" />
            </div>
          </div>

          <div className="absolute bottom-[10%] left-[4%] z-20 flex animate-float items-center gap-2 rounded-full border border-white/15 bg-white/10 px-2.5 py-2 text-[10px] font-semibold text-white/90 backdrop-blur sm:left-[5%] sm:px-3 sm:text-xs">
            <span className="flex -space-x-1.5" aria-hidden="true">
              <span className="h-5 w-5 rounded-full border-2 border-[#1b1f27] bg-slate-400" />
              <span className="h-5 w-5 rounded-full border-2 border-[#1b1f27] bg-slate-500" />
              <span className="h-5 w-5 rounded-full border-2 border-[#1b1f27] bg-slate-600" />
            </span>
            Comunidad
          </div>

          <div className="absolute bottom-[6%] right-[4%] z-20 w-[45%] max-w-[13.5rem] animate-float-slow rounded-2xl border border-white/10 bg-[#171b21]/90 p-3 text-white shadow-xl backdrop-blur [animation-delay:1.2s] sm:p-4">
            <div className="flex items-center justify-between gap-2">
              <span className="text-[9px] font-bold uppercase tracking-[0.16em] text-blue-300 sm:text-[10px]">
                Quiz
              </span>
              <span className="whitespace-nowrap rounded-full bg-white/10 px-2 py-0.5 text-[9px] text-white/70">
                3 preguntas
              </span>
            </div>
            <p className="mt-2 text-xs leading-snug text-white/85 sm:text-sm">
              Pon a prueba lo que acabas de descubrir.
            </p>
            <div className="mt-3 flex gap-1.5" aria-hidden="true">
              <span className="h-1.5 flex-1 rounded-full bg-blue-400" />
              <span className="h-1.5 flex-1 rounded-full bg-white/15" />
              <span className="h-1.5 flex-1 rounded-full bg-white/15" />
            </div>
          </div>
        </div>
      </div>

      <p className="mx-auto mt-4 max-w-md text-center text-xs leading-relaxed text-ink/60">
        Vista conceptual de Agora: conocimiento privado, personajes IA y feed de estudio.
      </p>
    </div>
  );
}
