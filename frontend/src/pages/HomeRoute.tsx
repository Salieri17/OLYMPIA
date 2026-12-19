import { useCurrentUser } from '../features/auth/auth-hooks';
import { FeedPage } from './FeedPage';
import { HomePage } from './HomePage';

/**
 * Los visitantes ven la portada pública; los usuarios con sesión entran
 * directamente a su feed social (Inicio).
 */
export function HomeRoute() {
  const { data: user, isPending } = useCurrentUser();

  if (isPending) {
    return (
      <section className="mx-auto max-w-7xl px-5 py-10 sm:px-8 sm:py-14" aria-label="Cargando inicio">
        <div className="h-4 w-28 animate-pulse-soft rounded-full bg-ink/10" />
        <div className="mt-3 h-10 w-56 animate-pulse-soft rounded-full bg-ink/10" />
        <div className="mt-8 grid gap-6 lg:grid-cols-[minmax(0,1fr)_20rem]">
          <div className="h-64 animate-pulse-soft rounded-[2rem] bg-ink/5" />
          <div className="h-64 animate-pulse-soft rounded-[2rem] bg-ink/5" />
        </div>
      </section>
    );
  }

  return user ? <FeedPage /> : <HomePage />;
}
