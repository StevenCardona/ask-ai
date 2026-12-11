import { lazy, Suspense } from 'react'
import { Navigate, Route, Routes } from 'react-router'
import { es } from '@/i18n/es'
import { AppLayout } from '@/shared/layout/AppLayout'
import { PlaceholderPage } from '@/shared/layout/PlaceholderPage'

// Development only: the import is removed from the production build.
const UiPreviewPage = import.meta.env.DEV
  ? lazy(() => import('@/shared/dev/UiPreviewPage').then((module) => ({ default: module.UiPreviewPage })))
  : null

export function App() {
  return (
    <Routes>
      <Route path="/login" element={<PlaceholderPage title={es.pages.login} />} />
      <Route element={<AppLayout />}>
        <Route path="/chat" element={<PlaceholderPage title={es.pages.chat} />} />
        <Route path="/admin/documents" element={<PlaceholderPage title={es.pages.documents} />} />
        <Route path="/admin/users" element={<PlaceholderPage title={es.pages.users} />} />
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
      <Route path="*" element={<Navigate to="/chat" replace />} />
    </Routes>
  )
}
