import { useEffect, useState } from 'react'
import { getJson } from './client'

export type JsonState<T> = { status: 'loading' } | { status: 'ready'; data: T } | { status: 'error'; error: unknown }

type Settled<T> = { path: string } & ({ ok: true; data: T } | { ok: false; error: unknown })

/**
 * GETs `path` and tracks the result. The result is stored with the path it came from, so when the
 * path changes the hook reports loading again instead of showing the previous resource.
 */
export function useJson<T>(path: string): JsonState<T> {
  const [settled, setSettled] = useState<Settled<T>>()

  useEffect(() => {
    const controller = new AbortController()

    getJson<T>(path, controller.signal)
      .then((data) => setSettled({ path, ok: true, data }))
      .catch((error: unknown) => {
        if (!controller.signal.aborted) setSettled({ path, ok: false, error })
      })

    return () => controller.abort()
  }, [path])

  if (settled?.path !== path) return { status: 'loading' }
  return settled.ok ? { status: 'ready', data: settled.data } : { status: 'error', error: settled.error }
}
