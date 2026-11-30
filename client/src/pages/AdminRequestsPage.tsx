import { useEffect } from 'react'
import { requestPaths, type AdminRequestSummary } from '../api/requests'
import { useJson } from '../api/useJson'
import { RequestsTable } from '../components/RequestsTable'

export function AdminRequestsPage() {
  const requests = useJson<AdminRequestSummary[]>(requestPaths.all)

  useEffect(() => {
    document.title = 'All requests - MPFT Clinic Space'
  }, [])

  return (
    <>
      <h1 className="mb-6 text-3xl font-bold">All requests</h1>

      {requests.status === 'loading' && (
        <p role="status" aria-live="polite">
          Loading requests…
        </p>
      )}

      {requests.status === 'error' && (
        <p role="alert" className="font-semibold text-nhs-red">
          Requests could not be loaded. Refresh the page to try again.
        </p>
      )}

      {requests.status === 'ready' && requests.data.length === 0 && (
        <section aria-labelledby="no-requests-heading" className="rounded border border-slate-200 bg-white p-6">
          <h2 id="no-requests-heading" className="mb-2 text-xl font-bold">
            There are no requests yet
          </h2>
          <p>When staff request clinical space, their requests will appear here.</p>
        </section>
      )}

      {requests.status === 'ready' && requests.data.length > 0 && (
        <RequestsTable
          requests={requests.data}
          showRequester
          caption="Clinical space requests from all staff, newest first"
          detailPath={(id) => `/admin/requests/${id}`}
        />
      )}
    </>
  )
}
