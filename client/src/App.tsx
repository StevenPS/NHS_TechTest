import { createBrowserRouter, RouterProvider } from 'react-router'
import { AuthProvider } from './auth/AuthProvider'
import { RequireAuth, RequireRole } from './auth/guards'
import { Layout } from './components/Layout'
import { HomePage } from './pages/HomePage'
import { NewRequestPage } from './pages/NewRequestPage'
import { RequestDetailPage } from './pages/RequestDetailPage'
import { SignInPage } from './pages/SignInPage'

const router = createBrowserRouter([
  {
    element: <Layout />,
    children: [
      { path: 'sign-in', element: <SignInPage /> },
      {
        // Everything else needs a signed-in user. Role-only pages also wrap themselves in <RequireRole>.
        element: <RequireAuth />,
        children: [
          { index: true, element: <HomePage /> },
          {
            path: 'requests/new',
            element: (
              <RequireRole roles={['Requester']}>
                <NewRequestPage />
              </RequireRole>
            ),
          },
          { path: 'requests/:id', element: <RequestDetailPage /> },
        ],
      },
    ],
  },
])

export default function App() {
  return (
    <AuthProvider>
      <RouterProvider router={router} />
    </AuthProvider>
  )
}
