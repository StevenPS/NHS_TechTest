import { formatDateTime } from '../format/dateTime'

/** A timestamp as readable text, in the viewer's time zone, with the exact instant in a `<time>` element. */
export function DateTime({ iso }: { iso: string }) {
  return <time dateTime={iso}>{formatDateTime(iso)}</time>
}
