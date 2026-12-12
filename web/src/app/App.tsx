import { lazy, Suspense } from 'react'
import { Navigate, Route, Routes } from 'react-router'
import { LoginPage } from '@/auth/LoginPage'
import { RequireAdmin } from '@/auth/components/RequireAdmin'
import { RequireSession } from '@/auth/components/RequireSession'
import { ChatPage } from '@/chat/ChatPage'
import { DocumentsPage } from '@/documents/DocumentsPage'
import { es } from '@/i18n/es'
import { AppLayout } from './layout/AppLayout'
import { PlaceholderPage } from './layout/PlaceholderPage'

// Development only: the import is removed from the production build.
const UiPreviewPage = import.meta.env.DEV
  ? lazy(() => import('@/shared/dev/UiPreviewPage').then((module) => ({ default: module.UiPreviewPage })))
  : null

export function App() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route element={<RequireSession />}>
        <Route element={<AppLayout />}>
          <Route path="/chat/:conversationId?" element={<ChatPage />} />
          <Route element={<RequireAdmin />}>
            <Route path="/admin/documents" element={<DocumentsPage />} />
            <Route path="/admin/users" element={<PlaceholderPage title={es.pages.users} />} />
          </Route>
          {UiPreviewPage ? (
            <Route
              path="/dev/ui"
              element={
                <Suspense>
                  <UiPreviewPage />
                </Suspense>
              }
            />
          ) : null}
        </Route>
      </Route>
      <Route path="*" element={<Navigate to="/chat" replace />} />
    </Routes>
  )
}
