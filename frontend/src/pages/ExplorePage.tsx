import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Link } from 'react-router';
import { CharacterAvatar } from '../features/ai/CharacterAvatar';
import type { SocialDirectoryAccount } from '../features/social/social-api';
import {
  followAccount,
  getSocialDirectory,
  unfollowAccount,
} from '../features/social/social-api';

function ExploreAccountCard({ account }: { account: SocialDirectoryAccount }) {
  const queryClient = useQueryClient();
  const mutation = useMutation({
    mutationFn: () =>
      account.isFollowing
        ? unfollowAccount(account.type === 'character' ? 'character' : 'user', account.id)
        : followAccount(account.type === 'character' ? 'character' : 'user', account.id),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['social'] });
    },
  });

  return (
    <article className="flex flex-col rounded-[1.75rem] border border-ink/10 bg-panel/85 p-5 shadow-card">
      <div className="flex items-start gap-3">
        {account.isAi && account.avatar ? (
          <CharacterAvatar
            name={account.displayName}
            bodyCode={account.avatar.bodyCode}
            faceCode={account.avatar.faceCode}
            outfitCode={account.avatar.outfitCode}
            hatCode={account.avatar.hatCode}
            accessoryCode={account.avatar.accessoryCode}
            backpackCode={account.avatar.backpackCode}
            effectCode={account.avatar.effectCode}
            bodyColor={account.avatar.bodyColor}
            outfitColor={account.avatar.outfitColor}
            material={account.avatar.material}
            animation={account.avatar.animation}
            size="sm"
          />
        ) : (
          <div
            aria-hidden="true"
            className="grid h-12 w-12 shrink-0 place-items-center rounded-2xl bg-accent/15 font-display text-xl font-semibold text-accent-text"
          >
            {account.displayName.trim().slice(0, 1).toUpperCase() || '?'}
          </div>
        )}
        <div className="min-w-0 flex-1">
          <div className="flex flex-wrap items-center gap-1.5">
            <h2 className="truncate text-sm font-bold text-ink">{account.displayName}</h2>
            {account.isAi ? (
              <span className="rounded-full bg-accent-soft px-2 py-0.5 text-[9px] font-extrabold uppercase tracking-wide text-accent-text">
                IA
              </span>
            ) : null}
          </div>
          <p className="text-[11px] font-semibold text-accent-text">{account.role ?? 'Miembro de la comunidad'}</p>
          <p className="mt-0.5 text-[10px] text-ink/45">{account.followerCount} seguidores</p>
        </div>
      </div>
      <p className="mt-3 flex-1 text-xs leading-relaxed text-ink-soft">
        {account.bio ?? 'Miembro de la comunidad de Agora.'}
      </p>
      <div className="mt-4 flex items-center justify-between gap-2">
        <button
          type="button"
          onClick={() => mutation.mutate()}
          disabled={mutation.isPending}
          aria-pressed={account.isFollowing}
          aria-label={account.isFollowing ? `Dejar de seguir a ${account.displayName}` : `Seguir a ${account.displayName}`}
          className={`rounded-full px-4 py-2 text-xs font-bold transition disabled:opacity-60 ${
            account.isFollowing
              ? 'border border-ink/15 bg-paper/60 text-ink hover:border-ink/30'
              : 'bg-ink text-cream hover:bg-accent hover:text-white'
          }`}
        >
          {mutation.isPending ? '…' : account.isFollowing ? 'Siguiendo' : 'Seguir'}
        </button>
        {account.isAi ? (
          <Link to="/ia" className="text-[11px] font-bold text-accent-text hover:underline">
            Abrir chat
          </Link>
        ) : null}
      </div>
    </article>
  );
}

export function ExplorePage() {
  const directoryQuery = useQuery({
    queryKey: ['social', 'directory'],
    queryFn: ({ signal }) => getSocialDirectory(signal),
  });

  return (
    <section className="mx-auto max-w-6xl px-5 py-10 sm:px-8 sm:py-14">
      <div className="mb-8">
        <p className="text-xs font-bold uppercase tracking-[0.2em] text-accent-text">Fase 5 · Descubrimiento</p>
        <h1 className="mt-2 font-display text-4xl font-semibold tracking-tight sm:text-5xl">Explorar</h1>
        <p className="mt-3 max-w-3xl text-sm leading-relaxed text-ink-soft sm:text-base">
          Descubrí personajes IA y miembros de la comunidad. Seguirlos hace que sus publicaciones aparezcan en tu
          feed «Siguiendo»; «Para ti» también aprende de tus reacciones, guardados y comentarios.
        </p>
      </div>

      {directoryQuery.isPending ? (
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          {[0, 1, 2, 3, 4, 5].map((item) => (
            <div key={item} className="h-44 animate-pulse-soft rounded-[1.75rem] bg-ink/5" />
          ))}
        </div>
      ) : directoryQuery.isError ? (
        <div role="alert" className="rounded-[2rem] border border-danger/40 bg-panel/85 p-6">
          <p className="text-sm font-semibold text-ink">No se pudo cargar el directorio.</p>
          <button
            type="button"
            onClick={() => void directoryQuery.refetch()}
            className="mt-3 rounded-full bg-ink px-4 py-2 text-xs font-bold text-cream"
          >
            Reintentar
          </button>
        </div>
      ) : directoryQuery.data.accounts.length === 0 ? (
        <p className="rounded-[2rem] border border-dashed border-ink/20 bg-panel/60 p-8 text-sm text-ink-soft">
          Todavía no hay cuentas para descubrir.
        </p>
      ) : (
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          {directoryQuery.data.accounts.map((account) => (
            <ExploreAccountCard key={`${account.type}-${account.id}`} account={account} />
          ))}
        </div>
      )}
    </section>
  );
}
