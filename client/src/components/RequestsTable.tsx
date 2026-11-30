import { Link } from 'react-router'
import type { AdminRequestSummary, RequestSummary } from '../api/requests'
import { formatDateTimeRange } from '../format/dateTime'
import { DateTime } from './DateTime'
import { StatusBadge } from './StatusBadge'

type RequestsTableProps = {
  /** Read out by screen readers to describe the table. */
  caption: string
  /** Where each row's request link goes. */
  detailPath: (id: number) => string
  /** Router state passed with each request link, e.g. so the detail page can link back to this list. */
  linkState?: unknown
} & (
  | { requests: readonly RequestSummary[]; showRequester?: false }
  /** Adds a Requester column, which only admins' rows carry. */
  | { requests: readonly AdminRequestSummary[]; showRequester: true }
)

const hasRequester = (request: RequestSummary): request is AdminRequestSummary => 'requesterName' in request

export function RequestsTable({
  requests,
  caption,
  detailPath,
  linkState,
  showRequester = false,
}: RequestsTableProps) {
  return (
    // Scrolls sideways on narrow screens rather than squashing the columns.
    <div className="overflow-x-auto">
      <table className="data-table">
        <caption className="sr-only">{caption}</caption>
        <thead>
          <tr className="border-b-2 border-slate-600">
            <th scope="col">Request</th>
            {showRequester && <th scope="col">Requester</th>}
            <th scope="col">Location</th>
            <th scope="col">When</th>
            <th scope="col">Status</th>
            <th scope="col">Submitted</th>
          </tr>
        </thead>
        <tbody>
          {requests.map((request) => (
            <tr key={request.id} className="border-b border-slate-200 align-top">
              <th scope="row" className="font-normal">
                <Link to={detailPath(request.id)} state={linkState} className="link">
                  <span className="sr-only">View request </span>#{request.id}
                </Link>
              </th>
              {showRequester && hasRequester(request) && (
                <td>
                  <span className="font-semibold">{request.requesterName}</span>
                  <br />
                  <span className="break-all text-slate-600">{request.requesterEmail}</span>
                </td>
              )}
              <td>
                <span className="font-semibold">{request.buildingName}</span>
                <br />
                <span className="text-slate-600">
                  {request.siteName}, {request.regionName}
                </span>
              </td>
              <td>{formatDateTimeRange(request.start, request.end)}</td>
              <td>
                <StatusBadge status={request.status} />
              </td>
              <td>
                <DateTime iso={request.createdAt} />
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
