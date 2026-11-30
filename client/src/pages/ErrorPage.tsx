import { useEffect } from 'react'
import { useRouteError } from 'react-router'
import { usePageTitle } from '../usePageTitle'

/**
 * Shown in place of a page that crashed while rendering, so the user gets a way forward instead of a
 * blank screen. The error itself goes to the console only: it may contain details users should not see.
 */
export function ErrorPage() {
  const error = useRouteError()

  usePageTitle('Sorry, there is a problem with the service')

  useEffect(() => {
    console.error(error)
  }, [error])

  return (
    <div className="max-w-prose">
      <h1 className="page-title mb-4">Sorry, there is a problem with the service</h1>
      <p className="mb-4">Try again later.</p>
      <p>
        {/* A full page load, not a router link: it starts the app again from a clean state. */}
        <a href="/" className="link">
          Go to the home page
        </a>
      </p>
    </div>
  )
}
