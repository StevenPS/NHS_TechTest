const dateFormat = new Intl.DateTimeFormat('en-GB', { weekday: 'short', day: 'numeric', month: 'short', year: 'numeric' })
const timeFormat = new Intl.DateTimeFormat('en-GB', { hour: '2-digit', minute: '2-digit' })

/** "Tue 8 Dec 2026, 09:00", in the viewer's time zone. */
export function formatDateTime(iso: string): string {
  const date = new Date(iso)
  return `${dateFormat.format(date)}, ${timeFormat.format(date)}`
}

/**
 * A booking's span, in the viewer's time zone: "Tue 8 Dec 2026, 09:00 to 12:00" when it starts and
 * ends on the same day, otherwise both dates in full.
 */
export function formatDateTimeRange(startIso: string, endIso: string): string {
  const start = new Date(startIso)
  const end = new Date(endIso)
  return dateFormat.format(start) === dateFormat.format(end)
    ? `${formatDateTime(startIso)} to ${timeFormat.format(end)}`
    : `${formatDateTime(startIso)} to ${formatDateTime(endIso)}`
}
