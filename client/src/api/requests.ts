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
