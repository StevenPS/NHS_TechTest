import { Link } from 'react-router'
import { usePageTitle } from '../usePageTitle'

/** Any address the app has no page for. */
export function NotFoundPage() {
  usePageTitle('Page not found')

  return (
    <div className="max-w-prose">
      <h1 className="page-title mb-4">Page not found</h1>
      <p className="mb-4">If you typed the web address, check it is correct.</p>
      <p className="mb-4">If you pasted the web address, check you copied the entire address.</p>
      <p>
        <Link to="/" className="link">
          Go to the home page
        </Link>
      </p>
    </div>
  )
}
