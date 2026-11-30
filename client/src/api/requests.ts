import { sendJson } from './client'

/** Body of `POST /api/requests`. Start and end are ISO 8601 instants (UTC). */
export interface CreateRequestBody {
  costCode: string
  budgetHolderName: string
  budgetHolderEmail: string
  buildingId: number
  start: string
  end: string
  sinkRequired: boolean
  clinicalCouchRequired: boolean
  additionalRequirements: string | null
  termsAccepted: boolean
}

/** Maximum lengths, matching the API's limits. */
export const requestLimits = {
  costCode: 50,
  budgetHolderName: 200,
  budgetHolderEmail: 256,
  additionalRequirements: 2000,
} as const

/**
 * Submits a request for the signed-in requester. A 400 {@link ApiError} carries field errors keyed by
 * the body's field names (`costCode`, `buildingId`, ...).
 */
export const createRequest = (body: CreateRequestBody) => sendJson<{ id: number }>('POST', '/api/requests', body)

/** Where a request is in its lifecycle, as the API names it. */
export type RequestStatus = 'Submitted' | 'Accepted' | 'Rejected'

export const requestStatuses: readonly RequestStatus[] = ['Submitted', 'Accepted', 'Rejected']

/** Orders for `GET /api/admin/requests?sort=`. A leading `-` is descending. */
export type AdminRequestSort = '-submitted' | 'submitted' | 'start' | '-start'

/** Every sort order, the default first, with how it reads to a user. */
export const adminRequestSorts: readonly { value: AdminRequestSort; label: string }[] = [
  { value: '-submitted', label: 'Newest submitted first' },
  { value: 'submitted', label: 'Oldest submitted first' },
  { value: 'start', label: 'Start date, soonest first' },
  { value: '-start', label: 'Start date, latest first' },
]

export const defaultAdminRequestSort: AdminRequestSort = '-submitted'

/** Filters for the admin request list. Omitted values use the API's defaults (every status, newest first). */
export interface AdminRequestQuery {
  status?: RequestStatus
  sort?: AdminRequestSort
}

/** One row of `GET /api/requests/mine`. Dates are ISO 8601 strings with an offset. */
export interface RequestSummary {
  id: number
  regionName: string
  siteName: string
  buildingName: string
  start: string
  end: string
  status: RequestStatus
  createdAt: string
}

/** One row of `GET /api/admin/requests`: a summary plus who made the request. */
export interface AdminRequestSummary extends RequestSummary {
  requesterName: string
  requesterEmail: string
}

/** `GET /api/requests/{id}`. `concurrencyStamp` is sent back when the request is accepted or rejected. */
export interface RequestDetail {
  id: number
  requesterName: string
  requesterEmail: string
  costCode: string
  budgetHolderName: string
  budgetHolderEmail: string
  regionName: string
  siteName: string
  buildingName: string
  start: string
  end: string
  sinkRequired: boolean
  clinicalCouchRequired: boolean
  additionalRequirements: string | null
  status: RequestStatus
  termsAcceptedAt: string
  createdAt: string
  updatedAt: string | null
  /** The admin who accepted or rejected the request; null until decided. */
  decidedByName: string | null
  /** When the request was accepted or rejected; null until decided. */
  decidedAt: string | null
  concurrencyStamp: string
}

/** What an admin can decide about a submitted request. */
export type RequestDecision = 'accept' | 'reject'

/**
 * Accepts or rejects a submitted request (admins only) and emails the requester. `concurrencyStamp` is
 * the one from the request the admin was shown: a 409 {@link ApiError} means the request was already
 * decided or changed since.
 */
export const decideRequest = (id: number, decision: RequestDecision, concurrencyStamp: string) =>
  sendJson('POST', `/api/admin/requests/${id}/${decision}`, { concurrencyStamp })

export const requestPaths = {
  /** The signed-in requester's requests, newest first. */
  mine: '/api/requests/mine',
  /** Every requester's requests, optionally filtered by status and sorted. Admins only. */
  all: ({ status, sort }: AdminRequestQuery = {}) => {
    const params = new URLSearchParams()
    if (status) params.set('status', status)
    if (sort) params.set('sort', sort)
    const query = params.toString()
    return query ? `/api/admin/requests?${query}` : '/api/admin/requests'
  },
  /** One request; a 404 when it does not exist or the user may not see it. */
  byId: (id: number) => `/api/requests/${id}`,
}
