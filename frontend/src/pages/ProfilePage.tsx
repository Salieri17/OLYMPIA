import { useState } from 'react';
import { Link } from 'react-router';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import type { AuthUser } from '../features/auth/auth-api';
import { SESSION_QUERY_KEY, useCurrentUser } from '../features/auth/auth-hooks';
import { getMyProfile, updateMyProfile } from '../features/profile/profile-api';
import type { Profile, UpdateProfileInput } from '../features/profile/profile-api';
import { ApiError } from '../lib/api-client';

function ProfileForm({ profile, user }: { profile: Profile; user: AuthUser }) {
  const [displayName, setDisplayName] = useState(profile.displayName);
  const [bio, setBio] = useState(profile.bio ?? '');
  const queryClient = useQueryClient();

  const mutation = useMutation({
    mutationFn: (input: UpdateProfileInput) => updateMyProfile(input),
    onSuccess: (updated) => {
      queryClient.setQueryData<Profile>(['profile', 'me'], updated);
      queryClient.setQueryData<AuthUser | null>(SESSION_QUERY_KEY, (current) =>
        current ? { ...current, displayName: updated.displayName } : current,
      );
    },
  });

  const fieldErrors = mutation.error instanceof ApiError ? mutation.error.fieldErrors : {};
  const generalError =
    mutation.error instanceof ApiError && Object.keys(mutation.error.fieldErrors).length === 0
      ? mutation.error.message
      : mutation.error && !(mutation.error instanceof ApiError)
        ? 'No se pudo guardar el perfil. Inténtalo de nuevo.'
        : null;

  function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    mutation.mutate({
      displayName,
      bio: bio.trim().length === 0 ? null : bio,
    });
  }

  return (
    <div className="grid gap-8 lg:grid-cols-[0.8fr_1.2fr]">
      <aside className="rounded-[2rem] border border-ink/10 bg-panel/80 p-6 shadow-card sm:p-7">
        <div
          aria-hidden="true"
          className="grid h-20 w-20 place-items-center rounded-[1.5rem] bg-accent/15 font-display text-3xl font-semibold text-accent-text"
        >
          {profile.displayName.trim().slice(0, 1).toUpperCase() || '?'}
        </div>
        <h2 className="mt-5 font-display text-2xl font-semibold tracking-tight">{profile.displayName}</h2>
        <p className="mt-1 break-all text-sm text-ink-soft">{user.email}</p>
        <div className="mt-5 flex flex-wrap gap-2">
          {user.roles.map((role) => (
            <span
              key={role}
              className="rounded-full border border-accent/25 bg-accent/10 px-2.5 py-1 text-[11px] font-bold uppercase tracking-wide text-accent-text"
            >
              {role === 'Admin' ? 'Administración' : role === 'Member' ? 'Miembro' : role}
            </span>
          ))}
        </div>
        <Link
          to="/avatar"
          className="mt-6 inline-flex w-full items-center justify-center rounded-full bg-accent px-5 py-3 text-sm font-bold text-white transition hover:bg-accent-strong"
        >
          Personalizar mi avatar
        </Link>
        <Link
          to="/conocimiento"
          className="mt-2 inline-flex w-full items-center justify-center rounded-full border border-ink/15 bg-paper/60 px-5 py-3 text-sm font-bold text-ink transition hover:border-ink/30"
        >
          Mis documentos privados
        </Link>
        <Link
          to="/ia"
          className="mt-2 inline-flex w-full items-center justify-center rounded-full bg-ink px-5 py-3 text-sm font-bold text-cream transition hover:bg-accent hover:text-white"
        >
          Abrir estudio de IA
        </Link>
        <p className="mt-3 text-xs leading-relaxed text-ink/60">
          Avatares, conocimiento personal y herramientas de IA ya están disponibles.
        </p>
      </aside>

      <div className="rounded-[2rem] border border-ink/10 bg-panel/85 p-6 shadow-soft sm:p-8">
        <p className="text-xs font-bold uppercase tracking-[0.2em] text-accent-text">Perfil</p>
        <h2 className="mt-2 font-display text-3xl font-semibold tracking-tight">Cómo te ve la comunidad</h2>
        <p className="mt-3 text-sm leading-relaxed text-ink-soft">
          Actualiza tu nombre visible y una biografía breve. Los cambios se guardan en el backend.
        </p>

        <form onSubmit={handleSubmit} noValidate className="mt-7 space-y-5">
          {generalError ? (
            <p
              role="alert"
              className="rounded-2xl border border-danger/40 bg-danger/10 px-4 py-3 text-sm font-semibold text-ink"
            >
              {generalError}
            </p>
          ) : null}

          {mutation.isSuccess ? (
            <p
              role="status"
              aria-live="polite"
              className="rounded-2xl border border-success/50 bg-success/15 px-4 py-3 text-sm font-semibold text-ink"
            >
              Perfil guardado correctamente.
            </p>
          ) : null}

          <div>
            <label htmlFor="profile-display-name" className="block text-sm font-bold text-ink">
              Nombre visible
            </label>
            <input
              id="profile-display-name"
              type="text"
              required
              minLength={2}
              maxLength={60}
              value={displayName}
              onChange={(event) => setDisplayName(event.target.value)}
              aria-invalid={fieldErrors.displayName ? true : undefined}
              aria-describedby={fieldErrors.displayName ? 'profile-display-name-error' : undefined}
              className="mt-2 w-full rounded-2xl border border-ink/15 bg-paper/60 px-4 py-3 text-sm text-ink outline-none transition focus:border-accent"
            />
            {fieldErrors.displayName ? (
              <p id="profile-display-name-error" role="alert" className="mt-2 text-xs font-semibold text-danger">
                {fieldErrors.displayName[0]}
              </p>
            ) : null}
          </div>

          <div>
            <div className="flex items-center justify-between gap-3">
              <label htmlFor="profile-bio" className="block text-sm font-bold text-ink">
                Biografía
              </label>
              <span className="text-xs text-ink/55" aria-live="polite">
                {bio.length}/280
              </span>
            </div>
            <textarea
              id="profile-bio"
              rows={4}
              maxLength={280}
              value={bio}
              onChange={(event) => setBio(event.target.value)}
              aria-invalid={fieldErrors.bio ? true : undefined}
              aria-describedby={fieldErrors.bio ? 'profile-bio-error' : undefined}
              className="mt-2 w-full resize-y rounded-2xl border border-ink/15 bg-paper/60 px-4 py-3 text-sm text-ink outline-none transition focus:border-accent"
              placeholder="Cuéntanos qué te gustaría aprender o compartir."
            />
            {fieldErrors.bio ? (
              <p id="profile-bio-error" role="alert" className="mt-2 text-xs font-semibold text-danger">
                {fieldErrors.bio[0]}
              </p>
            ) : null}
          </div>

          <button
            type="submit"
            disabled={mutation.isPending}
            className="rounded-full bg-accent px-6 py-3 text-sm font-bold text-white transition hover:bg-accent-strong disabled:cursor-not-allowed disabled:opacity-65"
          >
            {mutation.isPending ? 'Guardando…' : 'Guardar cambios'}
          </button>
        </form>
      </div>
    </div>
  );
}

export function ProfilePage() {
  const { data: user } = useCurrentUser();
  const {
    data: profile,
    isPending,
    isError,
    refetch,
  } = useQuery({
    queryKey: ['profile', 'me'],
    queryFn: ({ signal }) => getMyProfile(signal),
    enabled: Boolean(user),
  });

  if (!user) {
    return null;
  }

  return (
    <section className="mx-auto max-w-6xl px-5 py-10 sm:px-8 sm:py-14">
      <div className="mb-8">
        <p className="text-xs font-bold uppercase tracking-[0.2em] text-accent-text">Mi cuenta</p>
        <h1 className="mt-2 font-display text-4xl font-semibold tracking-tight sm:text-5xl">Tu perfil</h1>
      </div>

      {isPending ? (
        <div className="rounded-[2rem] border border-ink/10 bg-panel/80 p-8 shadow-card" role="status" aria-live="polite">
          <p className="text-sm font-semibold text-ink-soft">Cargando tu perfil…</p>
          <div className="mt-5 space-y-3" aria-hidden="true">
            <div className="h-4 w-1/3 animate-pulse-soft rounded-full bg-ink/10" />
            <div className="h-4 w-2/3 animate-pulse-soft rounded-full bg-ink/10" />
            <div className="h-24 animate-pulse-soft rounded-2xl bg-ink/10" />
          </div>
        </div>
      ) : isError || !profile ? (
        <div className="rounded-[2rem] border border-danger/40 bg-panel/85 p-8 shadow-card" role="alert">
          <h2 className="font-display text-3xl font-semibold tracking-tight">No pudimos cargar tu perfil.</h2>
          <p className="mt-3 text-sm leading-relaxed text-ink-soft">
            Comprueba la conexión con la API e inténtalo de nuevo.
          </p>
          <button
            type="button"
            onClick={() => void refetch()}
            className="mt-6 rounded-full bg-ink px-5 py-2.5 text-sm font-bold text-cream transition hover:bg-accent hover:text-white"
          >
            Reintentar
          </button>
        </div>
      ) : (
        <ProfileForm profile={profile} user={user} />
      )}
    </section>
  );
}
