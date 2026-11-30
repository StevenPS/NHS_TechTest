import { useEffect, useRef } from 'react'

export interface SummaryError {
  /** Id of the control the link moves focus to. */
  target: string
  message: string
}

interface ErrorSummaryProps {
  /** A problem that belongs to no single field. */
  formError?: string
  errors: SummaryError[]
  /** Increase on every failed submit; the summary takes focus each time it changes. */
  focusKey: number
}

/** The "There is a problem" box at the top of a form, linking each message to its field. */
export function ErrorSummary({ formError, errors, focusKey }: ErrorSummaryProps) {
  const ref = useRef<HTMLDivElement>(null)

  // Move focus here so screen reader and keyboard users hear what went wrong.
  useEffect(() => {
    ref.current?.focus()
  }, [focusKey])

  return (
    <div
      ref={ref}
      tabIndex={-1}
      role="alert"
      aria-labelledby="error-summary-title"
      className="notice notice-error"
    >
      <h2 id="error-summary-title" className="section-title mb-2">
        There is a problem
      </h2>
      <ul className="list-none space-y-1">
        {formError && <li className="alert-text">{formError}</li>}
        {errors.map(({ target, message }) => (
          <li key={target}>
            <a
              href={`#${target}`}
              onClick={(event) => {
                // Focus the control itself, not just scroll to it.
                event.preventDefault()
                document.getElementById(target)?.focus()
              }}
              className="alert-text underline"
            >
              {message}
            </a>
          </li>
        ))}
      </ul>
    </div>
  )
}
