import { getJson } from './client'

/** A region, site or building as one choice in a select. */
export interface LocationOption {
  id: number
  name: string
}

export const locationPaths = {
  regions: '/api/locations/regions',
  sites: (regionId: number) => `/api/locations/regions/${regionId}/sites`,
  buildings: (siteId: number) => `/api/locations/sites/${siteId}/buildings`,
}

/** GET one level of the location hierarchy. Each list comes back ordered by name. */
export const getLocationOptions = (path: string, signal?: AbortSignal) => getJson<LocationOption[]>(path, signal)
