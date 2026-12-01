import { Link } from 'react-router'
import { useAuth } from '../auth/authContext'
import { usePageTitle } from '../usePageTitle'

export function HomePage() {
  const { state } = useAuth()

  usePageTitle('Home')

  // Rendered under <RequireAuth>, so the user is always known here.
  if (state.status !== 'authenticated') return null
  const { user } = state

  return (
    <>
      <h1 className="page-title mb-4">Welcome, {user.fullName}</h1>
      <p className="mb-6 max-w-prose">
        {user.role === 'Admin'
          ? 'As an administrator you can review clinical space requests from all staff, and accept or reject them.'
          : 'You can request clinical space and track the status of your requests.'}
      </p>

      {user.role === 'Requester' && (
        <div className="flex flex-wrap gap-4">
          <Link to="/my-requests" className="btn btn-green">
            View my requests
          </Link>
          <Link to="/requests/new" className="btn btn-green">
            Request clinical space
          </Link>
        </div>
      )}

      {user.role === 'Admin' && (
        <Link to="/admin/requests" className="btn btn-green">
          View all requests
        </Link>
      )}
    </>
  )
}
