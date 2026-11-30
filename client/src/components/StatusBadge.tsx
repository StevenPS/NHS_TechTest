import type { RequestStatus } from '../api/requests'

/**
 * Colours for each status. The status name is always shown as text, so the colour is never the only
 * cue. Every pairing meets WCAG AA contrast. Typed as a full Record so a new status fails to compile
 * until it has a style.
 */
const styles: Record<RequestStatus, string> = {
  Submitted: 'border-nhs-blue bg-[#e8f1fa] text-nhs-dark-blue',
  Accepted: 'border-nhs-green bg-[#e6f4ec] text-[#00401e]',
  Rejected: 'border-nhs-red bg-[#fbe9e7] text-[#6b130c]',
}

export function StatusBadge({ status }: { status: RequestStatus }) {
  return (
    <strong className={['inline-block rounded border-2 px-2 py-0.5 text-sm font-semibold', styles[status]].join(' ')}>
      {status}
    </strong>
  )
}
