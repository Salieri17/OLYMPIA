import { useState } from 'react';
import { Link, useLocation, useNavigate } from 'react-router';
import { ApiError } from '../lib/api-client';
import { useLogin } from '../features/auth/auth-hooks';

interface LoginLocationState {
  from?: string;
}

export function LoginPage() {
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const loginMutation = useLogin();
  const navigate = useNavigate();
  const location = useLocation();
  const from = (location.state as LoginLocationState | null)?.from ?? '/perfil';

  const fieldErrors = loginMutation.error instanceof ApiError ? loginMutation.error.fieldErrors : {};
  const generalError =
    loginMutation.error instanceof ApiError && Object.keys(loginMutation.error.fieldErrors).length === 0
      ? loginMutation.error.message
      : loginMutation.error && !(loginMutation.error instanceof ApiError)
        ? 'No se pudo iniciar sesión. Inténtalo de nuevo.'
        : null;

  function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    loginMutation.mutate(
      { email, password },
      {
        onSuccess: () => navigate(from, { replace: true }),
      },
    );
  }

  return (
    <section className="mx-auto grid max-w-5xl gap-10 px-5 py-12 sm:px-8 sm:py-16 lg:grid-cols-[0.9fr_1.1fr] lg:items-center">
      <div>
        <p className="text-xs font-bold uppercase tracking-[0.2em] text-violet">Bienvenido de nuevo</p>
        <h1 className="mt-3 font-display text-4xl font-semibold tracking-tight text-balance sm:text-5xl">
          Entra y sigue aprendiendo en comunidad.
        </h1>
        <p className="mt-4 max-w-md text-sm leading-relaxed text-ink-soft sm:text-base">
          Tu cuenta ya te permite gestionar tu perfil. Los avatares, el feed y las funciones de IA
          llegarán en las próximas fases.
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
            <label htmlFor="login-email" className="block text-sm font-bold text-ink">
              Correo electrónico
            </label>
            <input
              id="login-email"
              type="email"
              autoComplete="email"
              required
              value={email}
              onChange={(event) => setEmail(event.target.value)}
              aria-invalid={fieldErrors.email ? true : undefined}
              aria-describedby={fieldErrors.email ? 'login-email-error' : undefined}
              className="mt-2 w-full rounded-2xl border border-ink/15 bg-paper/60 px-4 py-3 text-sm text-ink outline-none transition placeholder:text-ink/40 focus:border-violet"
              placeholder="tu@correo.com"
            />
            {fieldErrors.email ? (
              <p id="login-email-error" role="alert" className="mt-2 text-xs font-semibold text-danger">
                {fieldErrors.email[0]}
              </p>
            ) : null}
          </div>

          <div>
            <label htmlFor="login-password" className="block text-sm font-bold text-ink">
              Contraseña
            </label>
            <input
              id="login-password"
              type="password"
              autoComplete="current-password"
              required
              value={password}
              onChange={(event) => setPassword(event.target.value)}
              aria-invalid={fieldErrors.password ? true : undefined}
              aria-describedby={fieldErrors.password ? 'login-password-error' : undefined}
              className="mt-2 w-full rounded-2xl border border-ink/15 bg-paper/60 px-4 py-3 text-sm text-ink outline-none transition placeholder:text-ink/40 focus:border-violet"
              placeholder="Tu contraseña"
            />
            {fieldErrors.password ? (
              <p id="login-password-error" role="alert" className="mt-2 text-xs font-semibold text-danger">
                {fieldErrors.password[0]}
              </p>
            ) : null}
          </div>

          <button
            type="submit"
            disabled={loginMutation.isPending}
            className="w-full rounded-full bg-violet px-6 py-3.5 text-sm font-bold text-white shadow-[0_14px_30px_-12px_rgba(108,77,246,0.8)] transition hover:bg-violet-dark disabled:cursor-not-allowed disabled:opacity-65"
          >
            {loginMutation.isPending ? 'Entrando…' : 'Iniciar sesión'}
          </button>

          <p className="text-center text-sm text-ink-soft">
            ¿Aún no tienes cuenta?{' '}
            <Link to="/register" className="font-bold text-violet underline-offset-4 hover:underline">
              Crear una cuenta
            </Link>
          </p>
        </form>
      </div>
    </section>
  );
}
