import { useState } from 'react';
import { Link, useNavigate } from 'react-router';
import { ApiError } from '../lib/api-client';
import { useRegister } from '../features/auth/auth-hooks';

export function RegisterPage() {
  const [displayName, setDisplayName] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const registerMutation = useRegister();
  const navigate = useNavigate();

  const fieldErrors = registerMutation.error instanceof ApiError ? registerMutation.error.fieldErrors : {};
  const generalError =
    registerMutation.error instanceof ApiError && Object.keys(registerMutation.error.fieldErrors).length === 0
      ? registerMutation.error.message
      : registerMutation.error && !(registerMutation.error instanceof ApiError)
        ? 'No se pudo crear la cuenta. Inténtalo de nuevo.'
        : null;

  function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    registerMutation.mutate(
      { displayName, email, password },
      {
        onSuccess: () => navigate('/perfil', { replace: true }),
      },
    );
  }

  return (
    <section className="mx-auto grid max-w-5xl gap-10 px-5 py-12 sm:px-8 sm:py-16 lg:grid-cols-[0.9fr_1.1fr] lg:items-center">
      <div>
        <p className="text-xs font-bold uppercase tracking-[0.2em] text-violet">Fase 1 · Cuentas</p>
        <h1 className="mt-3 font-display text-4xl font-semibold tracking-tight text-balance sm:text-5xl">
          Crea tu cuenta y empieza a construir tu espacio.
        </h1>
        <p className="mt-4 max-w-md text-sm leading-relaxed text-ink-soft sm:text-base">
          Elige un nombre visible y una contraseña segura. Podrás cambiar tu perfil cuando quieras
          y, más adelante, personalizar tu avatar.
        </p>
      </div>

      <div className="rounded-[2rem] border border-ink/10 bg-panel/85 p-6 shadow-soft sm:p-8">
        <form onSubmit={handleSubmit} noValidate className="space-y-5">
          {generalError ? (
            <p
              role="alert"
              className="rounded-2xl border border-coral/40 bg-coral/10 px-4 py-3 text-sm font-semibold text-ink"
            >
              {generalError}
            </p>
          ) : null}

          <div>
            <label htmlFor="register-display-name" className="block text-sm font-bold text-ink">
              Nombre visible
            </label>
            <input
              id="register-display-name"
              type="text"
              autoComplete="nickname"
              required
              minLength={2}
              maxLength={60}
              value={displayName}
              onChange={(event) => setDisplayName(event.target.value)}
              aria-invalid={fieldErrors.displayName ? true : undefined}
              aria-describedby={fieldErrors.displayName ? 'register-display-name-error' : undefined}
              className="mt-2 w-full rounded-2xl border border-ink/15 bg-paper/60 px-4 py-3 text-sm text-ink outline-none transition placeholder:text-ink/40 focus:border-violet"
              placeholder="Cómo quieres que te vean"
            />
            {fieldErrors.displayName ? (
              <p id="register-display-name-error" role="alert" className="mt-2 text-xs font-semibold text-danger">
                {fieldErrors.displayName[0]}
              </p>
            ) : null}
          </div>

          <div>
            <label htmlFor="register-email" className="block text-sm font-bold text-ink">
              Correo electrónico
            </label>
            <input
              id="register-email"
              type="email"
              autoComplete="email"
              required
              value={email}
              onChange={(event) => setEmail(event.target.value)}
              aria-invalid={fieldErrors.email ? true : undefined}
              aria-describedby={fieldErrors.email ? 'register-email-error' : undefined}
              className="mt-2 w-full rounded-2xl border border-ink/15 bg-paper/60 px-4 py-3 text-sm text-ink outline-none transition placeholder:text-ink/40 focus:border-violet"
              placeholder="tu@correo.com"
            />
            {fieldErrors.email ? (
              <p id="register-email-error" role="alert" className="mt-2 text-xs font-semibold text-danger">
                {fieldErrors.email[0]}
              </p>
            ) : null}
          </div>

          <div>
            <label htmlFor="register-password" className="block text-sm font-bold text-ink">
              Contraseña
            </label>
            <input
              id="register-password"
              type="password"
              autoComplete="new-password"
              required
              minLength={8}
              maxLength={128}
              value={password}
              onChange={(event) => setPassword(event.target.value)}
              aria-invalid={fieldErrors.password ? true : undefined}
              aria-describedby={fieldErrors.password ? 'register-password-error' : 'register-password-hint'}
              className="mt-2 w-full rounded-2xl border border-ink/15 bg-paper/60 px-4 py-3 text-sm text-ink outline-none transition placeholder:text-ink/40 focus:border-violet"
              placeholder="Mínimo 8 caracteres"
            />
            {fieldErrors.password ? (
              <p id="register-password-error" role="alert" className="mt-2 text-xs font-semibold text-danger">
                {fieldErrors.password[0]}
              </p>
            ) : (
              <p id="register-password-hint" className="mt-2 text-xs text-ink/60">
                Entre 8 y 128 caracteres, con al menos una letra y un número.
              </p>
            )}
          </div>

          <button
            type="submit"
            disabled={registerMutation.isPending}
            className="w-full rounded-full bg-violet px-6 py-3.5 text-sm font-bold text-white shadow-[0_14px_30px_-12px_rgba(108,77,246,0.8)] transition hover:bg-violet-dark disabled:cursor-not-allowed disabled:opacity-65"
          >
            {registerMutation.isPending ? 'Creando cuenta…' : 'Crear mi cuenta'}
          </button>

          <p className="text-center text-sm text-ink-soft">
            ¿Ya tienes cuenta?{' '}
            <Link to="/login" className="font-bold text-violet underline-offset-4 hover:underline">
              Iniciar sesión
            </Link>
          </p>
        </form>
      </div>
    </section>
  );
}
