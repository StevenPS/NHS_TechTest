import { createBrowserRouter, Navigate, Outlet, RouterProvider } from 'react-router'
import { AuthProvider } from './auth/AuthProvider'
import { RequireAuth, RequireRole } from './auth/guards'
import { Layout } from './components/Layout'
import { AdminRequestsPage } from './pages/AdminRequestsPage'
import { ErrorPage } from './pages/ErrorPage'
import { HomePage } from './pages/HomePage'
import { MyRequestsPage } from './pages/MyRequestsPage'
import { NewRequestPage } from './pages/NewRequestPage'
import { NotFoundPage } from './pages/NotFoundPage'
import { RequestDetailPage } from './pages/RequestDetailPage'
import { SignInPage } from './pages/SignInPage'

const router = createBrowserRouter([
  {
    element: <Layout />,
    children: [
      {
        // A page that crashes while rendering is replaced by <ErrorPage>, inside the header and footer.
        errorElement: <ErrorPage />,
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
              {
                path: 'my-requests',
                element: (
                  <RequireRole roles={['Requester']}>
                    <MyRequestsPage />
                  </RequireRole>
                ),
              },
              // Requesters and admins: the API only returns requests the user may see.
              { path: 'requests/:id', element: <RequestDetailPage /> },
              {
                path: 'admin',
                element: (
                  <RequireRole roles={['Admin']}>
                    <Outlet />
                  </RequireRole>
                ),
                children: [
                  { index: true, element: <Navigate to="requests" replace /> },
                  { path: 'requests', element: <AdminRequestsPage /> },
                  { path: 'requests/:id', element: <RequestDetailPage admin /> },
                ],
              },
            ],
          },
          // Any other address, signed in or not.
          { path: '*', element: <NotFoundPage /> },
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
