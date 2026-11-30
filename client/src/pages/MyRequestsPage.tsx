import { useEffect } from 'react'
import { Link } from 'react-router'
import { requestPaths, type RequestSummary } from '../api/requests'
import { useJson } from '../api/useJson'
import { RequestsTable } from '../components/RequestsTable'

export function MyRequestsPage() {
  const requests = useJson<RequestSummary[]>(requestPaths.mine)

  useEffect(() => {
    document.title = 'My requests - MPFT Clinic Space'
  }, [])

  return (
    <>
      <div className="mb-6 flex flex-wrap items-center justify-between gap-4">
        <h1 className="page-title">My requests</h1>
        {requests.status === 'ready' && requests.data.length > 0 && (
          <Link to="/requests/new" className="btn btn-green">
            Request clinical space
          </Link>
        )}
      </div>

      {requests.status === 'loading' && (
        <p role="status" aria-live="polite">
          Loading your requests…
        </p>
      )}

      {requests.status === 'error' && (
        <p role="alert" className="alert-text">
          Your requests could not be loaded. Refresh the page to try again.
        </p>
      )}

      {requests.status === 'ready' && requests.data.length === 0 && (
        <section aria-labelledby="no-requests-heading" className="panel p-6">
          <h2 id="no-requests-heading" className="section-title mb-2">
            You have not made any requests yet
          </h2>
          <p className="mb-4">When you request clinical space, it will appear here with its status.</p>
          <Link to="/requests/new" className="btn btn-green">
            Request clinical space
          </Link>
        </section>
      )}

      {requests.status === 'ready' && requests.data.length > 0 && (
        <RequestsTable
          requests={requests.data}
          caption="Your clinical space requests, newest first"
          detailPath={(id) => `/requests/${id}`}
        />
      )}
    </>
  )
}
