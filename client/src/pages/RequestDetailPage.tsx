import { useEffect, useRef, useState, type ReactNode } from 'react'
import { Link, useLocation, useParams } from 'react-router'
import { ApiError, getJson } from '../api/client'
import { decideRequest, requestPaths, type RequestDecision, type RequestDetail } from '../api/requests'
import { useJson } from '../api/useJson'
import { useAuth } from '../auth/authContext'
import { ConfirmDialog } from '../components/ConfirmDialog'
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

const decisionText = {
  accept: { verb: 'Accept', past: 'accepted', button: 'bg-nhs-green' },
  reject: { verb: 'Reject', past: 'rejected', button: 'bg-nhs-red' },
} as const satisfies Record<RequestDecision, unknown>

/** What happened to the last decision the admin tried, shown at the top of the page. */
type Notice = { kind: 'decided'; decision: RequestDecision; requesterName: string } | { kind: 'conflict' }

/**
 * Accept and reject buttons for a submitted request. Each asks for confirmation first, because the
 * requester is emailed straight away and the decision cannot be changed.
 */
function DecisionActions({ request, onSettled }: { request: RequestDetail; onSettled: (notice: Notice) => void }) {
  const [pending, setPending] = useState<RequestDecision>()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string>()

  const close = () => {
    setPending(undefined)
    setError(undefined)
  }

  const confirm = async () => {
    if (!pending) return
    setBusy(true)
    setError(undefined)
    try {
      await decideRequest(request.id, pending, request.concurrencyStamp)
      close()
      onSettled({ kind: 'decided', decision: pending, requesterName: request.requesterName })
    } catch (caught) {
      if (caught instanceof ApiError && caught.status === 409) {
        close()
        onSettled({ kind: 'conflict' })
      } else {
        setError('The decision could not be saved. Try again.')
      }
    } finally {
      setBusy(false)
    }
  }

  const buttonClass = 'rounded px-5 py-2 font-semibold text-white'
  const text = pending && decisionText[pending]

  return (
    <section aria-labelledby="decision-heading" className="mb-8 rounded border border-slate-200 bg-white p-4">
      <h2 id="decision-heading" className="mb-2 text-xl font-bold">
        Decision
      </h2>
      <p className="mb-4 text-slate-600">The requester is emailed as soon as you accept or reject.</p>
      <div className="flex flex-wrap gap-3">
        {(['accept', 'reject'] as const).map((decision) => (
          <button
            key={decision}
            type="button"
            onClick={() => setPending(decision)}
            className={`${buttonClass} ${decisionText[decision].button}`}
          >
            {decisionText[decision].verb}
          </button>
        ))}
      </div>

      <ConfirmDialog
        open={pending !== undefined}
        title={text ? `${text.verb} request #${request.id}?` : ''}
        confirmLabel={text ? `Yes, ${text.verb.toLowerCase()} request` : ''}
        confirmClassName={text?.button ?? ''}
        busy={busy}
        error={error}
        onConfirm={() => void confirm()}
        onCancel={close}
      >
        <p>
          {request.requesterName} will be emailed that their request for {request.buildingName},{' '}
          {formatDateTimeRange(request.start, request.end)} has been {text?.past}.
        </p>
        <p>You cannot change a decision once it is made.</p>
      </ConfirmDialog>
    </section>
  )
}

/** The outcome of the admin's last decision. Takes focus so screen reader users hear it. */
function NoticeBanner({ notice }: { notice: Notice }) {
  const ref = useRef<HTMLDivElement>(null)

  useEffect(() => {
    ref.current?.focus()
  }, [notice])

  if (notice.kind === 'conflict') {
    return (
      <div ref={ref} tabIndex={-1} role="alert" className="mb-6 border-4 border-nhs-red bg-white p-4 focus:outline-none">
        <h2 className="mb-1 text-xl font-bold">Nothing was changed</h2>
        <p>Someone else has already decided or changed this request. The page now shows its current status.</p>
      </div>
    )
  }

  return (
    <div ref={ref} tabIndex={-1} role="status" className="mb-6 border-4 border-nhs-green bg-white p-4 focus:outline-none">
      <h2 className="mb-1 text-xl font-bold">Request {decisionText[notice.decision].past}</h2>
      <p>{notice.requesterName} has been emailed the decision.</p>
    </div>
  )
}

function Detail({
  request,
  admin,
  onSettled,
}: {
  request: RequestDetail
  admin: boolean
  onSettled: (notice: Notice) => void
}) {
  return (
    <>
      <h1 className="mb-2 text-3xl font-bold">Request #{request.id}</h1>
      <p className="mb-8 flex flex-wrap items-center gap-2">
        <span>Status:</span> <StatusBadge status={request.status} />
      </p>

      {admin && request.status === 'Submitted' && <DecisionActions request={request} onSettled={onSettled} />}

      {request.decidedAt && (
        <SummaryList
          heading="Decision"
          id="decision-details-heading"
          rows={[
            ['Outcome', request.status],
            ['Decided by', request.decidedByName ?? 'Unknown'],
            ['Decided on', formatDateTime(request.decidedAt)],
          ]}
        />
      )}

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
  // After a decision the request is fetched again and shown in place, without a loading flash.
  const [latest, setLatest] = useState<RequestDetail>()
  const [notice, setNotice] = useState<Notice>()
  const notFound = request.status === 'error' && request.error instanceof ApiError && request.error.status === 404

  const onSettled = async (next: Notice) => {
    try {
      setLatest(await getJson<RequestDetail>(requestPaths.byId(id)))
      setNotice(next)
    } catch {
      // The decision itself succeeded or conflicted; only the refresh failed.
      window.location.reload()
    }
  }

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

  return (
    <>
      {notice && <NoticeBanner notice={notice} />}
      <Detail request={latest ?? request.data} admin={admin} onSettled={(next) => void onSettled(next)} />
    </>
  )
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
