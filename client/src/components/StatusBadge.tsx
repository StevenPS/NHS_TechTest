import type { RequestStatus } from '../api/requests'

/**
 * Colours for each status. The status name is always shown as text, so the colour is never the only
 * cue. Every pairing meets WCAG AA contrast. Typed as a full Record so a new status fails to compile
 * until it has a style.
 */
const styles: Record<RequestStatus, string> = {
  Submitted: 'badge-submitted',
  Accepted: 'badge-accepted',
  Rejected: 'badge-rejected',
}

export function StatusBadge({ status }: { status: RequestStatus }) {
  return <strong className={`badge ${styles[status]}`}>{status}</strong>
}
