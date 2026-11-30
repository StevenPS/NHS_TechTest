import { useEffect } from 'react'

const SERVICE_NAME = 'MPFT Clinic Space'

/**
 * Sets the browser tab title to "`title` - MPFT Clinic Space", so screen reader users hear which page
 * they are on after navigating. Pass `error` while a form shows errors to prefix the title with "Error: ".
 * Pass undefined to leave the title as it is (e.g. while the page is loading).
 */
export function usePageTitle(title: string | undefined, { error = false }: { error?: boolean } = {}) {
  useEffect(() => {
    if (title !== undefined) document.title = `${error ? 'Error: ' : ''}${title} - ${SERVICE_NAME}`
  }, [title, error])
}
