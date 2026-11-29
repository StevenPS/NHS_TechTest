import { Link, useLocation, useParams } from 'react-router'

/**
 * Placeholder until Step 4 adds `GET /api/requests/{id}` and the full detail view.
 * For now it confirms a submission, which is where the new request form redirects.
 */
export function RequestDetailPage() {
  const { id } = useParams()
  const location = useLocation()
  const submitted = (location.state as { submitted?: boolean } | null)?.submitted === true

  return (
    <div className="max-w-2xl">
      {submitted && (
        <div role="status" className="mb-6 border-4 border-nhs-green bg-white p-4">
          <h2 className="mb-1 text-xl font-bold">Request submitted</h2>
          <p>Your request has been sent for review. Its status is Submitted.</p>
        </div>
      )}
      <h1 className="mb-4 text-3xl font-bold">Request {id}</h1>
      <p className="mb-6">The full details of this request will be shown here.</p>
      <Link to="/requests/new" className="font-semibold text-nhs-blue underline">
        Make another request
      </Link>
    </div>
  )
}
