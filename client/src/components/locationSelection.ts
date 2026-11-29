/** The chosen region, site and building. A child is always null while its parent is. */
export interface LocationSelection {
  regionId: number | null
  siteId: number | null
  buildingId: number | null
}

export const emptyLocation: LocationSelection = { regionId: null, siteId: null, buildingId: null }
