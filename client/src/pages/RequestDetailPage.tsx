import { useEffect, type ReactNode } from 'react'
import { Link, useLocation, useParams } from 'react-router'
import { ApiError } from '../api/client'
import { requestPaths, type RequestDetail } from '../api/requests'
import { useJson } from '../api/useJson'
import { useAuth } from '../auth/authContext'
import { StatusBadge } from '../components/StatusBadge'
import { formatDateTime, formatDateTimeRange } from '../format/dateTime'

const yesNo = (value: boolean) => (value ? 'Yes' : 'No')

/** One section of label/value rows. */
function SummaryList({ heading, id, rows }: { heading: string; id: string; rows: [string, ReactNode][] }) {
  return (
    <section aria-labelledby={id} className="mb-8">
      <h2 id={id} className="mb-3 text-xl font-bold">
        {heading}
      </h2>
      <dl className="divide-y divide-slate-200 border-y border-slate-200 bg-white">
        {rows.map(([label, value]) => (
          <div key={label} className="grid gap-1 px-3 py-3 sm:grid-cols-[14rem_1fr] sm:gap-6">
            <dt className="font-semibold">{label}</dt>
            <dd className="break-words">{value}</dd>
          </div>
        ))}
      </dl>
    </section>
  )
}

function NotFound() {
  return (
    <>
      <h1 className="mb-4 text-3xl font-bold">Request not found</h1>
      <p>This request does not exist, or you do not have permission to view it.</p>
    </>
  )
}

/**
 * Accept and reject, shown to admins so the page has its final shape. Disabled until decisions can be
 * recorded; the note says why, because a disabled button cannot be focused to find out.
 */
function DecisionActions() {
  const buttonClass = 'rounded px-5 py-2 font-semibold text-white disabled:cursor-not-allowed disabled:opacity-50'

  return (
    <section aria-labelledby="decision-heading" className="mb-8 rounded border border-slate-200 bg-white p-4">
      <h2 id="decision-heading" className="mb-2 text-xl font-bold">
        Decision
      </h2>
      <p id="decision-note" className="mb-4 text-slate-600">
        Accepting and rejecting requests is not available yet.
      </p>
      <div className="flex flex-wrap gap-3">
        <button type="button" disabled aria-describedby="decision-note" className={`${buttonClass} bg-nhs-green`}>
          Accept
        </button>
        <button type="button" disabled aria-describedby="decision-note" className={`${buttonClass} bg-nhs-red`}>
          Reject
        </button>
      </div>
    </section>
  )
}

function Detail({ request, admin }: { request: RequestDetail; admin: boolean }) {
  return (
    <>
      <h1 className="mb-2 text-3xl font-bold">Request #{request.id}</h1>
      <p className="mb-8 flex flex-wrap items-center gap-2">
        <span>Status:</span> <StatusBadge status={request.status} />
      </p>

      {admin && request.status === 'Submitted' && <DecisionActions />}

      <SummaryList
        heading="Requester"
        id="requester-heading"
        rows={[
          ['Name', request.requesterName],
          ['Email', request.requesterEmail],
          ['Submitted', formatDateTime(request.createdAt)],
          ...(request.updatedAt ? ([['Last updated', formatDateTime(request.updatedAt)]] as [string, ReactNode][]) : []),
        ]}
      />
      <SummaryList
        heading="Funding"
        id="funding-heading"
        rows={[
          ['Cost code', request.costCode],
          ['Budget holder name', request.budgetHolderName],
          ['Budget holder email address', request.budgetHolderEmail],
        ]}
      />
      <SummaryList
        heading="Space and time"
        id="space-heading"
        rows={[
          ['Region', request.regionName],
          ['Site', request.siteName],
          ['Building', request.buildingName],
          ['When', formatDateTimeRange(request.start, request.end)],
        ]}
      />
      <SummaryList
        heading="Facilities"
        id="facilities-heading"
        rows={[
          ['Sink needed', yesNo(request.sinkRequired)],
          ['Clinical couch needed', yesNo(request.clinicalCouchRequired)],
          [
            'Additional requirements',
            request.additionalRequirements ? (
              <span className="whitespace-pre-line">{request.additionalRequirements}</span>
            ) : (
              <span className="text-slate-600">None</span>
            ),
          ],
          ['Terms and conditions', `Accepted ${formatDateTime(request.termsAcceptedAt)}`],
        ]}
      />
    </>
  )
}

/** Loads and shows one request. Keyed by id by its parent, so state never carries over between requests. */
function RequestDetailContent({ id, admin }: { id: number; admin: boolean }) {
  const request = useJson<RequestDetail>(requestPaths.byId(id))
  const notFound = request.status === 'error' && request.error instanceof ApiError && request.error.status === 404

  useEffect(() => {
    if (request.status === 'ready') document.title = `Request #${id} - MPFT Clinic Space`
    else if (notFound) document.title = 'Request not found - MPFT Clinic Space'
  }, [request.status, notFound, id])

  if (request.status === 'loading') {
    return (
      <p role="status" aria-live="polite">
        Loading request…
      </p>
    )
  }

  if (notFound) return <NotFound />

  if (request.status === 'error') {
    return (
      <p role="alert" className="font-semibold text-nhs-red">
        This request could not be loaded. Refresh the page to try again.
      </p>
    )
  }

  return <Detail request={request.data} admin={admin} />
}

/**
 * One request. `admin` is the `/admin/requests/:id` view: it links back to all requests and shows the
 * decision buttons. Both views read the same endpoint, which decides what the user may see.
 */
export function RequestDetailPage({ admin = false }: { admin?: boolean }) {
  const params = useParams()
  const location = useLocation()
  const { state } = useAuth()
  const submitted = (location.state as { submitted?: boolean } | null)?.submitted === true
  const isRequester = state.status === 'authenticated' && state.user.role === 'Requester'

  // Only positive whole numbers are request ids; anything else cannot exist, so skip the API call.
  const id = /^[1-9]\d*$/.test(params.id ?? '') ? Number(params.id) : undefined

  return (
    <div className="max-w-3xl">
      {admin ? (
        <Link to="/admin/requests" className="mb-6 inline-block font-semibold text-nhs-blue underline">
          Back to all requests
        </Link>
      ) : (
        isRequester && (
          <Link to="/my-requests" className="mb-6 inline-block font-semibold text-nhs-blue underline">
            Back to my requests
          </Link>
        )
      )}

      {submitted && (
        <div role="status" className="mb-6 border-4 border-nhs-green bg-white p-4">
          <h2 className="mb-1 text-xl font-bold">Request submitted</h2>
          <p>Your request has been sent for review. Its status is Submitted.</p>
        </div>
      )}

      {id === undefined ? <NotFound /> : <RequestDetailContent key={id} id={id} admin={admin} />}
    </div>
  )
}
