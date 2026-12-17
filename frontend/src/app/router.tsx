import { createBrowserRouter } from 'react-router';
import { AppLayout } from '../components/AppLayout';
import { RequireAuth } from '../features/auth/RequireAuth';
import { AiStudioPage } from '../pages/AiStudioPage';
import { AvatarEditorPage } from '../pages/AvatarEditorPage';
import { ComingSoonPage } from '../pages/ComingSoonPage';
import { ErrorPage } from '../pages/ErrorPage';
import { HomePage } from '../pages/HomePage';
import { KnowledgePage } from '../pages/KnowledgePage';
import { LoginPage } from '../pages/LoginPage';
import { NotFoundPage } from '../pages/NotFoundPage';
import { ProfilePage } from '../pages/ProfilePage';
import { RegisterPage } from '../pages/RegisterPage';

export const router = createBrowserRouter([
  {
    path: '/',
    element: <AppLayout />,
    errorElement: <ErrorPage />,
    children: [
      { index: true, element: <HomePage /> },
      { path: 'login', element: <LoginPage /> },
      { path: 'register', element: <RegisterPage /> },
      {
        path: 'perfil',
        element: (
          <RequireAuth>
            <ProfilePage />
          </RequireAuth>
        ),
      },
      {
        path: 'avatar',
        element: (
          <RequireAuth>
            <AvatarEditorPage />
          </RequireAuth>
        ),
      },
      {
        path: 'conocimiento',
        element: (
          <RequireAuth>
            <KnowledgePage />
          </RequireAuth>
        ),
      },
      {
        path: 'ia',
        element: (
          <RequireAuth>
            <AiStudioPage />
          </RequireAuth>
        ),
      },
      {
        path: 'explorar',
        element: (
          <ComingSoonPage
            title="Explorar conocimiento"
            description="Descubrir publicaciones, quizzes y fuentes autorizadas con controles de privacidad y procedencia."
            phase="Fases 3 y 5"
          />
        ),
      },
      {
        path: 'aprender',
        element: (
          <ComingSoonPage
            title="Aprender a tu ritmo"
            description="Rutas de aprendizaje, evaluaciones y repaso basados en evidencia real de tu progreso, no en suposiciones."
            phase="Fases 4 y 6"
          />
        ),
      },
      {
        path: 'comunidad',
        element: (
          <ComingSoonPage
            title="Comunidad"
            description="Contribuciones originales, colecciones y reputación construida con calidad y confianza."
            phase="Fase 7"
          />
        ),
      },
      {
        path: 'mensajes',
        element: (
          <ComingSoonPage
            title="Mensajes"
            description="Conversaciones con personas y personajes IA identificados como tales, con memoria controlada."
            phase="Fases 4 y 5"
          />
        ),
      },
      {
        path: 'marketplace',
        element: (
          <ComingSoonPage
            title="Marketplace"
            description="Objetos y personalización para avatares, con economía virtual y reglas que nunca compran ventajas académicas."
            phase="Fases 8 y 9"
          />
        ),
      },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
]);
