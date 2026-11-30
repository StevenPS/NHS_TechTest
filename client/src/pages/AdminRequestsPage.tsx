import { useEffect } from 'react'
import { useSearchParams } from 'react-router'
import {
  adminRequestSorts,
  defaultAdminRequestSort,
  requestPaths,
  requestStatuses,
  type AdminRequestQuery,
  type AdminRequestSort,
  type AdminRequestSummary,
  type RequestStatus,
} from '../api/requests'
import { useJson } from '../api/useJson'
import { RequestsTable } from '../components/RequestsTable'

const isStatus = (value: string | null): value is RequestStatus =>
  requestStatuses.some((status) => status === value)

const isSort = (value: string | null): value is AdminRequestSort => adminRequestSorts.some((sort) => sort.value === value)

/** Reads the filters from the page URL, ignoring values the API would reject. */
function readQuery(searchParams: URLSearchParams): AdminRequestQuery & { sort: AdminRequestSort } {
  const status = searchParams.get('status')
  const sort = searchParams.get('sort')
  return {
    status: isStatus(status) ? status : undefined,
    sort: isSort(sort) ? sort : defaultAdminRequestSort,
  }
}

export function AdminRequestsPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const { status, sort } = readQuery(searchParams)
  const requests = useJson<AdminRequestSummary[]>(
    requestPaths.all({ status, sort: sort === defaultAdminRequestSort ? undefined : sort }),
  )

  useEffect(() => {
    document.title = 'All requests - MPFT Clinic Space'
  }, [])

  /** Puts a filter in the page URL (so it survives a refresh) without adding a history entry per change. */
  const setParam = (name: 'status' | 'sort', value: string, defaultValue: string) => {
    setSearchParams(
      (current) => {
        const next = new URLSearchParams(current)
        if (value === defaultValue) next.delete(name)
        else next.set(name, value)
        return next
      },
      { replace: true },
    )
  }

  const statusText = status ? status.toLowerCase() : ''
  const sortLabel = adminRequestSorts.find((option) => option.value === sort)?.label ?? ''

  return (
    <>
      <h1 className="page-title mb-6">All requests</h1>

      <form
        aria-label="Filter and sort requests"
        className="panel mb-6 flex flex-wrap gap-6"
        onSubmit={(event) => event.preventDefault()}
      >
        <div className="w-full sm:w-56">
          <label htmlFor="status-filter" className="label">
            Status
          </label>
          <select
            id="status-filter"
            className="input"
            value={status ?? ''}
            onChange={(event) => setParam('status', event.target.value, '')}
          >
            <option value="">All statuses</option>
            {requestStatuses.map((value) => (
              <option key={value} value={value}>
                {value}
              </option>
            ))}
          </select>
        </div>

        <div className="w-full sm:w-72">
          <label htmlFor="sort-order" className="label">
            Sort by
          </label>
          <select
            id="sort-order"
            className="input"
            value={sort}
            onChange={(event) => setParam('sort', event.target.value, defaultAdminRequestSort)}
          >
            {adminRequestSorts.map((option) => (
              <option key={option.value} value={option.value}>
                {option.label}
              </option>
            ))}
          </select>
        </div>
      </form>

      {/* Announces each new result, since changing a filter reloads the list without moving focus. */}
      <p role="status" aria-live="polite" className="mb-4">
        {requests.status === 'loading' && 'Loading requests…'}
        {requests.status === 'ready' &&
          requests.data.length > 0 &&
          ['Showing', requests.data.length, statusText, requests.data.length === 1 ? 'request' : 'requests']
            .filter(Boolean)
            .join(' ')}
      </p>

      {requests.status === 'error' && (
        <p role="alert" className="alert-text">
          Requests could not be loaded. Refresh the page to try again.
        </p>
      )}

      {requests.status === 'ready' && requests.data.length === 0 && !status && (
        <section aria-labelledby="no-requests-heading" className="panel p-6">
          <h2 id="no-requests-heading" className="section-title mb-2">
            There are no requests yet
          </h2>
          <p>When staff request clinical space, their requests will appear here.</p>
        </section>
      )}

      {requests.status === 'ready' && requests.data.length === 0 && status && (
        <section aria-labelledby="no-requests-heading" className="panel p-6">
          <h2 id="no-requests-heading" className="section-title mb-2">
            There are no {statusText} requests
          </h2>
          <p>
            <button type="button" className="link" onClick={() => setParam('status', '', '')}>
              Show requests with any status
            </button>
          </p>
        </section>
      )}

      {requests.status === 'ready' && requests.data.length > 0 && (
        <RequestsTable
          requests={requests.data}
          showRequester
          caption={`Clinical space requests from all staff${status ? `, ${statusText} only` : ''}, ${sortLabel.toLowerCase()}`}
          detailPath={(id) => `/admin/requests/${id}`}
          linkState={{ listSearch: searchParams.toString() }}
        />
      )}
    </>
  )
}
