import { useEffect } from 'react'
import { Link } from 'react-router'
import { requestPaths, type RequestSummary } from '../api/requests'
import { useJson } from '../api/useJson'
import { StatusBadge } from '../components/StatusBadge'
import { formatDateTime, formatDateTimeRange } from '../format/dateTime'

const newRequestButtonClass =
  'inline-block rounded bg-nhs-green px-5 py-2 font-semibold text-white no-underline shadow-[0_4px_0_#00401e] hover:bg-[#00662f]'

function RequestsTable({ requests }: { requests: RequestSummary[] }) {
  return (
    // Scrolls sideways on narrow screens rather than squashing the columns.
    <div className="overflow-x-auto">
      <table className="w-full border-collapse bg-white text-left">
        <caption className="sr-only">Your clinical space requests, newest first</caption>
        <thead>
          <tr className="border-b-2 border-slate-600">
            <th scope="col" className="px-3 py-2">
              Request
            </th>
            <th scope="col" className="px-3 py-2">
              Location
            </th>
            <th scope="col" className="px-3 py-2">
              When
            </th>
            <th scope="col" className="px-3 py-2">
              Status
            </th>
            <th scope="col" className="px-3 py-2">
              Submitted
            </th>
          </tr>
        </thead>
        <tbody>
          {requests.map((request) => (
            <tr key={request.id} className="border-b border-slate-200 align-top">
              <th scope="row" className="px-3 py-3 font-normal">
                <Link to={`/requests/${request.id}`} className="font-semibold text-nhs-blue underline">
                  <span className="sr-only">View request </span>#{request.id}
                </Link>
              </th>
              <td className="px-3 py-3">
                <span className="font-semibold">{request.buildingName}</span>
                <br />
                <span className="text-slate-600">
                  {request.siteName}, {request.regionName}
                </span>
              </td>
              <td className="px-3 py-3">{formatDateTimeRange(request.start, request.end)}</td>
              <td className="px-3 py-3">
                <StatusBadge status={request.status} />
              </td>
              <td className="px-3 py-3">{formatDateTime(request.createdAt)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

export function MyRequestsPage() {
  const requests = useJson<RequestSummary[]>(requestPaths.mine)

  useEffect(() => {
    document.title = 'My requests - MPFT Clinic Space'
  }, [])

  return (
    <>
      <div className="mb-6 flex flex-wrap items-center justify-between gap-4">
        <h1 className="text-3xl font-bold">My requests</h1>
        {requests.status === 'ready' && requests.data.length > 0 && (
          <Link to="/requests/new" className={newRequestButtonClass}>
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
        <p role="alert" className="font-semibold text-nhs-red">
          Your requests could not be loaded. Refresh the page to try again.
        </p>
      )}

      {requests.status === 'ready' && requests.data.length === 0 && (
        <section aria-labelledby="no-requests-heading" className="rounded border border-slate-200 bg-white p-6">
          <h2 id="no-requests-heading" className="mb-2 text-xl font-bold">
            You have not made any requests yet
          </h2>
          <p className="mb-4">When you request clinical space, it will appear here with its status.</p>
          <Link to="/requests/new" className={newRequestButtonClass}>
            Request clinical space
          </Link>
        </section>
      )}

      {requests.status === 'ready' && requests.data.length > 0 && <RequestsTable requests={requests.data} />}
    </>
  )
}
