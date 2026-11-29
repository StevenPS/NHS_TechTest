import { useEffect, useState, type ChangeEvent } from 'react'
import { getLocationOptions, locationPaths, type LocationOption } from '../api/locations'
import type { LocationSelection } from './locationSelection'

type OptionsState =
  | { status: 'idle' }
  | { status: 'loading' }
  | { status: 'ready'; items: LocationOption[] }
  | { status: 'error' }

/**
 * Loads the options at `path`, or stays idle while `path` is null (the parent is not chosen yet).
 * The result is stored with the path it came from, so a stale list is never shown for a new parent.
 */
function useOptions(path: string | null): OptionsState {
  const [result, setResult] = useState<{ path: string; items?: LocationOption[] }>()

  useEffect(() => {
    if (path === null) return
    const controller = new AbortController()

    getLocationOptions(path, controller.signal)
      .then((items) => setResult({ path, items }))
      .catch(() => {
        if (!controller.signal.aborted) setResult({ path })
      })

    return () => controller.abort()
  }, [path])

  if (path === null) return { status: 'idle' }
  if (result?.path !== path) return { status: 'loading' }
  return result.items ? { status: 'ready', items: result.items } : { status: 'error' }
}

interface LocationSelectProps {
  id: string
  label: string
  /** A noun for the placeholder and messages, e.g. "site". */
  noun: string
  parentNoun?: string
  options: OptionsState
  value: number | null
  onChange: (value: number | null) => void
}

function LocationSelect({ id, label, noun, parentNoun, options, value, onChange }: LocationSelectProps) {
  const hintId = `${id}-hint`
  const hint =
    options.status === 'idle' && parentNoun
      ? `Select a ${parentNoun} first`
      : options.status === 'loading'
        ? `Loading ${noun}s…`
        : options.status === 'error'
          ? `The ${noun}s could not be loaded. Refresh the page to try again.`
          : options.status === 'ready' && options.items.length === 0
            ? `There are no ${noun}s here.`
            : undefined
  const items = options.status === 'ready' ? options.items : []

  function handleChange(event: ChangeEvent<HTMLSelectElement>) {
    onChange(event.target.value === '' ? null : Number(event.target.value))
  }

  return (
    <div>
      <label htmlFor={id} className="mb-1 block font-semibold">
        {label}
      </label>
      {hint && (
        <p id={hintId} className={['mb-1', options.status === 'error' ? 'font-semibold text-nhs-red' : 'text-slate-600'].join(' ')}>
          {hint}
        </p>
      )}
      <select
        id={id}
        value={value ?? ''}
        onChange={handleChange}
        disabled={items.length === 0}
        aria-describedby={hint ? hintId : undefined}
        className="block w-full max-w-md rounded border-2 border-slate-600 bg-white px-3 py-2 disabled:cursor-not-allowed disabled:border-slate-300 disabled:bg-slate-100 disabled:text-slate-500"
      >
        <option value="">Select a {noun}</option>
        {items.map((item) => (
          <option key={item.id} value={item.id}>
            {item.name}
          </option>
        ))}
      </select>
    </div>
  )
}

interface LocationPickerProps {
  value: LocationSelection
  onChange: (value: LocationSelection) => void
  /** Prefix for the select ids, so a page can hold more than one picker. */
  idPrefix?: string
  /** Shows the legend instead of keeping it for screen readers only. */
  showLegend?: boolean
  /** A validation message for the location as a whole, shown above the selects. */
  error?: string
}

/**
 * Three dependent selects: Region → Site → Building. Choosing a parent clears its children;
 * a child stays disabled until its parent is chosen and its options have loaded.
 */
export function LocationPicker({ value, onChange, idPrefix = 'location', showLegend = false, error }: LocationPickerProps) {
  const regions = useOptions(locationPaths.regions)
  const sites = useOptions(value.regionId === null ? null : locationPaths.sites(value.regionId))
  const buildings = useOptions(value.siteId === null ? null : locationPaths.buildings(value.siteId))
  const errorId = `${idPrefix}-error`

  return (
    <fieldset
      aria-describedby={error ? errorId : undefined}
      className={['space-y-4', error ? 'border-l-4 border-nhs-red pl-4' : ''].join(' ')}
    >
      <legend className={showLegend ? 'mb-2 text-lg font-semibold' : 'sr-only'}>Location</legend>
      {error && (
        <p id={errorId} className="font-semibold text-nhs-red">
          <span className="sr-only">Error:</span> {error}
        </p>
      )}
      <LocationSelect
        id={`${idPrefix}-region`}
        label="Region"
        noun="region"
        options={regions}
        value={value.regionId}
        onChange={(regionId) => onChange({ regionId, siteId: null, buildingId: null })}
      />
      <LocationSelect
        id={`${idPrefix}-site`}
        label="Site"
        noun="site"
        parentNoun="region"
        options={sites}
        value={value.siteId}
        onChange={(siteId) => onChange({ ...value, siteId, buildingId: null })}
      />
      <LocationSelect
        id={`${idPrefix}-building`}
        label="Building"
        noun="building"
        parentNoun="site"
        options={buildings}
        value={value.buildingId}
        onChange={(buildingId) => onChange({ ...value, buildingId })}
      />
    </fieldset>
  )
}
