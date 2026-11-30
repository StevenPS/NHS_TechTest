import { Link } from 'react-router'
import type { AdminRequestSummary, RequestSummary } from '../api/requests'
import { formatDateTime, formatDateTimeRange } from '../format/dateTime'
import { StatusBadge } from './StatusBadge'

type RequestsTableProps = {
  /** Read out by screen readers to describe the table. */
  caption: string
  /** Where each row's request link goes. */
  detailPath: (id: number) => string
} & (
  | { requests: readonly RequestSummary[]; showRequester?: false }
  /** Adds a Requester column, which only admins' rows carry. */
  | { requests: readonly AdminRequestSummary[]; showRequester: true }
)

const hasRequester = (request: RequestSummary): request is AdminRequestSummary => 'requesterName' in request

export function RequestsTable({ requests, caption, detailPath, showRequester = false }: RequestsTableProps) {
  return (
    // Scrolls sideways on narrow screens rather than squashing the columns.
    <div className="overflow-x-auto">
      <table className="w-full border-collapse bg-white text-left">
        <caption className="sr-only">{caption}</caption>
        <thead>
          <tr className="border-b-2 border-slate-600">
            <th scope="col" className="px-3 py-2">
              Request
            </th>
            {showRequester && (
              <th scope="col" className="px-3 py-2">
                Requester
              </th>
            )}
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
                <Link to={detailPath(request.id)} className="font-semibold text-nhs-blue underline">
                  <span className="sr-only">View request </span>#{request.id}
                </Link>
              </th>
              {showRequester && hasRequester(request) && (
                <td className="px-3 py-3">
                  <span className="font-semibold">{request.requesterName}</span>
                  <br />
                  <span className="break-all text-slate-600">{request.requesterEmail}</span>
                </td>
              )}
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
