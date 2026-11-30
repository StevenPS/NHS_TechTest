import { useState, type FormEvent } from 'react'
import { Navigate, useNavigate, useSearchParams } from 'react-router'
import { ApiError } from '../api/client'
import { useAuth } from '../auth/authContext'
import { safeReturnUrl } from '../auth/returnUrl'
import { ErrorSummary, type SummaryError } from '../components/ErrorSummary'
import { EMAIL_PATTERN } from '../forms/validation'
import { usePageTitle } from '../usePageTitle'

type Field = 'email' | 'password'
type FieldErrors = Partial<Record<Field, string>>

function validate(email: string, password: string): FieldErrors {
  const errors: FieldErrors = {}
  if (!email.trim()) errors.email = 'Enter your email address'
  else if (!EMAIL_PATTERN.test(email.trim())) errors.email = 'Enter an email address in the correct format, like name@example.nhs.uk'
  if (!password) errors.password = 'Enter your password'
  return errors
}

const inputClass = (hasError: boolean) => `input max-w-md${hasError ? ' input-error' : ''}`

export function SignInPage() {
  const { state, signIn } = useAuth()
  const navigate = useNavigate()
  const [searchParams] = useSearchParams()
  const returnUrl = safeReturnUrl(searchParams.get('returnUrl'))

  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({})
  const [formError, setFormError] = useState<string>()
  const [submitting, setSubmitting] = useState(false)
  // Bumped on every failed attempt so the error summary takes focus again.
  const [failedSubmits, setFailedSubmits] = useState(0)

  const hasErrors = formError !== undefined || Object.keys(fieldErrors).length > 0
  const sessionExpired = state.status === 'anonymous' && state.sessionExpired === true

  usePageTitle('Sign in', { error: hasErrors })

  if (state.status === 'authenticated' && !submitting) {
    return <Navigate to={returnUrl} replace />
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setFormError(undefined)

    const errors = validate(email, password)
    setFieldErrors(errors)
    if (Object.keys(errors).length > 0) {
      setFailedSubmits((n) => n + 1)
      return
    }

    setSubmitting(true)
    try {
      await signIn(email.trim(), password)
      navigate(returnUrl, { replace: true })
    } catch (error) {
      setPassword('')
      setFailedSubmits((n) => n + 1)
      if (error instanceof ApiError && error.status === 401) {
        setFormError(error.problem?.detail ?? 'Invalid email or password.')
      } else if (error instanceof ApiError && error.status === 400 && error.problem?.errors) {
        const serverErrors = error.problem.errors
        const errors: FieldErrors = {}
        if (serverErrors.Email?.[0]) errors.email = serverErrors.Email[0]
        if (serverErrors.Password?.[0]) errors.password = serverErrors.Password[0]
        setFieldErrors(errors)
        // A 400 the form has no field for still needs a message, or the summary would be empty.
        if (Object.keys(errors).length === 0) setFormError('Check your email address and password, then try again.')
      } else {
        setFormError('Sign-in is unavailable right now. Try again in a moment.')
      }
    } finally {
      setSubmitting(false)
    }
  }

  const summaryErrors: SummaryError[] = (['email', 'password'] as const).flatMap((field) => {
    const message = fieldErrors[field]
    return message ? [{ target: field, message }] : []
  })

  return (
    <div className="max-w-xl">
      {hasErrors && <ErrorSummary formError={formError} errors={summaryErrors} focusKey={failedSubmits} />}

      {sessionExpired && !hasErrors && (
        <div role="status" className="notice notice-error">
          <h2 className="section-title mb-1">You have been signed out</h2>
          <p>Your session has ended. Sign in again to carry on.</p>
        </div>
      )}

      <h1 className="page-title mb-2">Sign in</h1>
      <p className="mb-6">Sign in with your NHS email address and password.</p>

      <form noValidate onSubmit={handleSubmit} className="space-y-6">
        <div>
          <label htmlFor="email" className="label">
            Email address
          </label>
          {fieldErrors.email && (
            <p id="email-error" className="field-error">
              <span className="sr-only">Error:</span> {fieldErrors.email}
            </p>
          )}
          <input
            id="email"
            name="email"
            type="email"
            autoComplete="username"
            spellCheck={false}
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            aria-invalid={fieldErrors.email ? true : undefined}
            aria-describedby={fieldErrors.email ? 'email-error' : undefined}
            className={inputClass(fieldErrors.email !== undefined)}
          />
        </div>

        <div>
          <label htmlFor="password" className="label">
            Password
          </label>
          {fieldErrors.password && (
            <p id="password-error" className="field-error">
              <span className="sr-only">Error:</span> {fieldErrors.password}
            </p>
          )}
          <input
            id="password"
            name="password"
            type="password"
            autoComplete="current-password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            aria-invalid={fieldErrors.password ? true : undefined}
            aria-describedby={fieldErrors.password ? 'password-error' : undefined}
            className={inputClass(fieldErrors.password !== undefined)}
          />
        </div>

        <button
          type="submit"
          disabled={submitting}
          className="btn btn-green"
        >
          {submitting ? 'Signing in…' : 'Sign in'}
        </button>
      </form>
    </div>
  )
}
