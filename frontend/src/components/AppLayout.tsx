import { Link, NavLink, Outlet, useNavigate } from 'react-router';
import { BrandMark } from './BrandMark';
import { useCurrentUser, useLogout } from '../features/auth/auth-hooks';
import { ThemeToggle } from '../features/theme/ThemeToggle';

const navigationItems = [
  { to: '/', label: 'Inicio', end: true },
  { to: '/explorar', label: 'Explorar' },
  { to: '/aprender', label: 'Aprender' },
  { to: '/comunidad', label: 'Comunidad' },
  { to: '/mensajes', label: 'Mensajes' },
  { to: '/marketplace', label: 'Marketplace' },
];

function navLinkClass({ isActive }: { isActive: boolean }): string {
  return [
    'rounded-full px-3 py-2 text-sm font-semibold transition',
    isActive ? 'bg-ink text-cream' : 'text-ink/70 hover:bg-ink/5 hover:text-ink',
  ].join(' ');
}

function mobileNavLinkClass({ isActive }: { isActive: boolean }): string {
  return [
    'flex min-w-0 flex-col items-center justify-center rounded-xl px-1 py-2 text-[10px] font-bold transition',
    isActive ? 'bg-ink text-cream' : 'text-ink/65 hover:bg-ink/5 hover:text-ink',
  ].join(' ');
}

export function AppLayout() {
  const { data: user, isPending } = useCurrentUser();
  const logoutMutation = useLogout();
  const navigate = useNavigate();

  function handleLogout() {
    logoutMutation.mutate(undefined, {
      onSuccess: () => navigate('/'),
    });
  }

  return (
    <div className="min-h-screen bg-paper text-ink">
      <a
        href="#contenido"
        className="sr-only focus:not-sr-only focus:fixed focus:left-4 focus:top-4 focus:z-50 focus:rounded-full focus:bg-ink focus:px-4 focus:py-2 focus:text-sm focus:font-bold focus:text-cream"
      >
        Saltar al contenido
      </a>

      <header className="sticky top-0 z-40 border-b border-ink/10 bg-paper/85 backdrop-blur">
        <div className="mx-auto flex max-w-7xl items-center justify-between gap-3 px-4 py-3 sm:px-6 lg:px-8">
          <Link to="/" className="inline-flex shrink-0 items-center gap-2.5 rounded-2xl" aria-label="Agora, inicio">
            <BrandMark className="h-9 w-9" />
            <span className="flex flex-col leading-none">
              <span className="font-display text-xl font-semibold tracking-tight">Agora</span>
              <span className="mt-1 hidden text-[9px] font-bold uppercase tracking-[0.18em] text-ink/55 sm:block">
                Aprender es social
              </span>
            </span>
          </Link>

          <nav aria-label="Navegación principal" className="hidden items-center gap-1 lg:flex">
            {navigationItems.map((item) => (
              <NavLink key={item.to} to={item.to} end={item.end} className={navLinkClass}>
                {item.label}
              </NavLink>
            ))}
          </nav>

          <div className="flex shrink-0 items-center gap-2">
            <ThemeToggle />

            {isPending ? (
              <span
                aria-label="Cargando sesión"
                className="h-9 w-20 animate-pulse-soft rounded-full bg-ink/10"
              />
            ) : user ? (
              <div className="flex items-center gap-2">
                <Link
                  to="/perfil"
                  className="hidden max-w-36 truncate rounded-full border border-ink/15 bg-panel/70 px-3.5 py-2 text-xs font-bold text-ink transition hover:border-ink/30 sm:inline-flex"
                  title={`Perfil de ${user.displayName}`}
                >
                  {user.displayName}
                </Link>
                <button
                  type="button"
                  onClick={handleLogout}
                  disabled={logoutMutation.isPending}
                  className="rounded-full bg-ink px-3.5 py-2 text-xs font-bold text-cream transition hover:bg-accent hover:text-white disabled:opacity-60 sm:text-sm"
                >
                  {logoutMutation.isPending ? 'Saliendo…' : 'Salir'}
                </button>
              </div>
            ) : (
              <div className="flex items-center gap-1.5 sm:gap-2">
                <Link
                  to="/login"
                  className="rounded-full border border-ink/15 bg-panel/70 px-3 py-2 text-xs font-bold text-ink transition hover:border-ink/30 sm:px-4 sm:text-sm"
                >
                  Entrar
                </Link>
                <Link
                  to="/register"
                  className="rounded-full bg-accent px-3 py-2 text-xs font-bold text-white transition hover:bg-accent-strong sm:px-4 sm:text-sm"
                >
                  Crear cuenta
                </Link>
              </div>
            )}
          </div>
        </div>
      </header>

      <main id="contenido" className="pb-24 lg:pb-0">
        <Outlet />
      </main>

      <footer className="border-t border-ink/10 pb-24 lg:pb-0">
        <div className="mx-auto flex max-w-7xl flex-col gap-2 px-5 py-7 text-xs text-ink/65 sm:flex-row sm:items-center sm:justify-between sm:px-8">
          <p className="font-semibold text-ink/75">Agora · Fase 5: feed social e interacciones IA</p>
          <p>Nombre provisional · La documentación vive en docs/</p>
        </div>
      </footer>

      <nav
        aria-label="Navegación móvil"
        className="fixed inset-x-0 bottom-0 z-40 border-t border-ink/10 bg-paper/95 px-2 pb-[max(0.4rem,env(safe-area-inset-bottom))] pt-1.5 backdrop-blur lg:hidden"
      >
        <div className="mx-auto grid max-w-2xl grid-cols-6 gap-1">
          {navigationItems.map((item) => (
            <NavLink key={item.to} to={item.to} end={item.end} className={mobileNavLinkClass}>
              {item.label}
            </NavLink>
          ))}
        </div>
      </nav>
    </div>
  );
}
