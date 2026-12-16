import { useSystemHealth } from './use-system-health';

type ServiceState = 'checking' | 'online' | 'offline' | 'unknown';

const dotStyles: Record<ServiceState, string> = {
  checking: 'animate-pulse-soft bg-ink/25',
  online: 'bg-emerald-500',
  offline: 'bg-coral',
  unknown: 'bg-amber-400',
};

const badgeStyles: Record<ServiceState, string> = {
  checking: 'bg-ink/5 text-ink/65',
  online: 'bg-emerald-50 text-emerald-700',
  offline: 'bg-rose-50 text-rose-700',
  unknown: 'bg-amber-50 text-amber-800',
};

interface StatusTileProps {
  label: string;
  detail: string;
  state: ServiceState;
  statusText: string;
}

function StatusTile({ label, detail, state, statusText }: StatusTileProps) {
  return (
    <div className="rounded-2xl border border-ink/10 bg-cream/80 p-4 sm:p-5">
      <div className="flex items-center justify-between gap-3">
        <p className="text-sm font-bold text-ink">{label}</p>
        <span
          className={`inline-flex shrink-0 items-center gap-1.5 rounded-full px-2.5 py-1 text-[11px] font-bold ${badgeStyles[state]}`}
        >
          <span className={`h-1.5 w-1.5 rounded-full ${dotStyles[state]}`} aria-hidden="true" />
          {statusText}
        </span>
      </div>
      <p className="mt-2 text-xs leading-relaxed text-ink/65">{detail}</p>
    </div>
  );
}

function formatTimestamp(value: string): string | null {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return null;
  }

  return new Intl.DateTimeFormat('es', {
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
  }).format(date);
}

export function SystemStatus() {
  const { data, isError, isFetching, isPending, refetch } = useSystemHealth();

  const apiState: ServiceState = isPending ? 'checking' : isError ? 'offline' : 'online';
  const postgresCheck = data?.checks.postgres;
  const dbState: ServiceState = isPending
    ? 'checking'
    : isError
      ? 'unknown'
      : postgresCheck === 'healthy'
        ? 'online'
        : 'offline';

  const apiStatusText =
    apiState === 'checking' ? 'Comprobando' : apiState === 'online' ? 'Conectada' : 'Sin conexión';
  const dbStatusText =
    dbState === 'checking'
      ? 'Comprobando'
      : dbState === 'online'
        ? 'Lista'
        : dbState === 'offline'
          ? 'No disponible'
          : 'Sin datos';

  const lastChecked = data ? formatTimestamp(data.timestamp) : null;

  let message = 'Consultando el estado de la API y de PostgreSQL…';
  if (apiState === 'offline') {
    message =
      'No se pudo contactar con la API. Arranca el backend en http://localhost:5080 o levanta el stack con Docker Compose.';
  } else if (dbState === 'offline') {
    message =
      'La API responde, pero PostgreSQL no está disponible. Levanta la base de datos con Docker Compose.';
  } else if (apiState === 'online' && dbState === 'online') {
    message = 'API y base de datos responden correctamente. La base técnica está lista.';
  }

  const summaryDot =
    dbState === 'online'
      ? 'bg-emerald-500'
      : apiState === 'checking' || dbState === 'checking'
        ? dotStyles.checking
        : 'bg-coral';

  return (
    <section id="sistema" aria-labelledby="system-title" className="scroll-mt-6">
      <div className="relative overflow-hidden rounded-[2rem] border border-ink/10 bg-white/80 p-6 shadow-soft backdrop-blur sm:p-9 lg:p-10">
        <div
          aria-hidden="true"
          className="pointer-events-none absolute -right-20 -top-24 h-64 w-64 rounded-full bg-violet/10 blur-3xl"
        />

        <div className="relative grid gap-8 lg:grid-cols-[0.9fr_1.1fr] lg:items-center lg:gap-12">
          <div>
            <p className="text-xs font-bold uppercase tracking-[0.2em] text-violet">
              Estado del sistema
            </p>
            <h2
              id="system-title"
              className="mt-3 font-display text-3xl font-semibold tracking-tight text-balance sm:text-4xl"
            >
              La base ya está en pie.
            </h2>
            <p className="mt-4 max-w-md text-sm leading-relaxed text-ink-soft sm:text-base">
              Esta tarjeta consulta en tiempo real la readiness de la API y su conexión con
              PostgreSQL. Es la primera prueba de que frontend y backend se hablan.
            </p>

            <div className="mt-6 flex flex-wrap items-center gap-3">
              <button
                type="button"
                onClick={() => void refetch()}
                disabled={isFetching}
                className="inline-flex items-center gap-2 rounded-full bg-ink px-5 py-2.5 text-sm font-bold text-cream transition hover:bg-violet disabled:cursor-not-allowed disabled:opacity-65"
              >
                <svg
                  viewBox="0 0 20 20"
                  className={`h-4 w-4 ${isFetching ? 'animate-spin' : ''}`}
                  fill="none"
                  stroke="currentColor"
                  strokeWidth="1.8"
                  strokeLinecap="round"
                  strokeLinejoin="round"
                  aria-hidden="true"
                >
                  <path d="M16.5 10a6.5 6.5 0 1 1-2-4.7" />
                  <path d="M16.5 3.5v4h-4" />
                </svg>
                {isFetching ? 'Comprobando…' : 'Volver a comprobar'}
              </button>
              {lastChecked ? (
                <span className="text-xs font-medium text-ink/65">
                  Última respuesta: {lastChecked}
                </span>
              ) : null}
            </div>
          </div>

          <div>
            <div className="grid gap-3 sm:grid-cols-2">
              <StatusTile
                label="API .NET"
                detail="ASP.NET Core · /api/health/ready"
                state={apiState}
                statusText={apiStatusText}
              />
              <StatusTile
                label="PostgreSQL"
                detail="pgvector · conexión EF Core"
                state={dbState}
                statusText={dbStatusText}
              />
            </div>

            <p
              role="status"
              aria-live="polite"
              className="mt-4 flex items-start gap-2.5 rounded-2xl bg-paper/80 px-4 py-3 text-xs leading-relaxed text-ink-soft sm:text-sm"
            >
              <span
                aria-hidden="true"
                className={`mt-1.5 h-1.5 w-1.5 shrink-0 rounded-full ${summaryDot}`}
              />
              {message}
            </p>
          </div>
        </div>
      </div>
    </section>
  );
}
