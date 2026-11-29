/** The chosen region, site and building. A child is always null while its parent is. */
export interface LocationSelection {
  regionId: number | null
  siteId: number | null
  buildingId: number | null
}

export const emptyLocation: LocationSelection = { regionId: null, siteId: null, buildingId: null }

/**
 * The id of the first `LocationPicker` select still to choose, for focusing it from an error summary.
 * Later selects are disabled until their parent is chosen, so they cannot take focus.
 */
export function firstUnchosenSelectId(value: LocationSelection, idPrefix = 'location'): string {
  if (value.regionId === null) return `${idPrefix}-region`
  if (value.siteId === null) return `${idPrefix}-site`
  return `${idPrefix}-building`
}
