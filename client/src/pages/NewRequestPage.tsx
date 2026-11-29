import { useEffect, useState, type FormEvent, type ReactNode } from 'react'
import { useNavigate } from 'react-router'
import { ApiError } from '../api/client'
import { createRequest, requestLimits, type CreateRequestBody } from '../api/requests'
import { useAuth } from '../auth/authContext'
import { ErrorSummary, type SummaryError } from '../components/ErrorSummary'
import { LocationPicker } from '../components/LocationPicker'
import { emptyLocation, firstUnchosenSelectId, type LocationSelection } from '../components/locationSelection'
import { isEmailAddress } from '../forms/validation'

const LOCATION_ID_PREFIX = 'location'

interface FormValues {
  costCode: string
  budgetHolderName: string
  budgetHolderEmail: string
  location: LocationSelection
  /** `datetime-local` values: local time, no offset. */
  start: string
  end: string
  sinkRequired: boolean | null
  clinicalCouchRequired: boolean | null
  additionalRequirements: string
  termsAccepted: boolean
}

type Field = keyof FormValues
type FieldErrors = Partial<Record<Field, string>>

const initialValues: FormValues = {
  costCode: '',
  budgetHolderName: '',
  budgetHolderEmail: '',
  location: emptyLocation,
  start: '',
  end: '',
  sinkRequired: null,
  clinicalCouchRequired: null,
  additionalRequirements: '',
  termsAccepted: false,
}

/** Order of fields on the page, so the error summary lists them top to bottom. */
const fieldOrder: Field[] = [
  'costCode',
  'budgetHolderName',
  'budgetHolderEmail',
  'location',
  'start',
  'end',
  'sinkRequired',
  'clinicalCouchRequired',
  'additionalRequirements',
  'termsAccepted',
]

/** Server field names that differ from the form's. */
const serverFieldMap: Record<string, Field> = { buildingId: 'location' }

/** Parses a `datetime-local` value as local time. Undefined when empty or invalid. */
function parseLocal(value: string): Date | undefined {
  if (!value) return undefined
  const date = new Date(value)
  return Number.isNaN(date.getTime()) ? undefined : date
}

function requiredText(value: string, label: string, maxLength: number): string | undefined {
  if (!value.trim()) return `Enter the ${label}`
  if (value.length > maxLength) return `The ${label} must be ${maxLength} characters or fewer`
  return undefined
}

/** The same rules the API applies, checked first so most mistakes are caught without a round trip. */
function validate(values: FormValues, now: Date): FieldErrors {
  const errors: FieldErrors = {}

  errors.costCode = requiredText(values.costCode, 'cost code', requestLimits.costCode)
  errors.budgetHolderName = requiredText(values.budgetHolderName, 'budget holder name', requestLimits.budgetHolderName)
  errors.budgetHolderEmail = requiredText(values.budgetHolderEmail, 'budget holder email address', requestLimits.budgetHolderEmail)
  if (!errors.budgetHolderEmail && !isEmailAddress(values.budgetHolderEmail.trim())) {
    errors.budgetHolderEmail = 'Enter the budget holder email address in the correct format, like name@example.nhs.uk'
  }

  if (values.location.buildingId === null) errors.location = 'Select a region, site and building'

  const start = parseLocal(values.start)
  const end = parseLocal(values.end)
  if (!start) errors.start = 'Enter a start date and time'
  else if (start < now) errors.start = 'The start must be in the future'
  if (!end) errors.end = 'Enter an end date and time'
  else if (start && end <= start) errors.end = 'The end must be after the start'

  if (values.sinkRequired === null) errors.sinkRequired = 'Select whether you need a sink'
  if (values.clinicalCouchRequired === null) errors.clinicalCouchRequired = 'Select whether you need a clinical couch'

  if (values.additionalRequirements.length > requestLimits.additionalRequirements) {
    errors.additionalRequirements = `Additional requirements must be ${requestLimits.additionalRequirements} characters or fewer`
  }

  if (!values.termsAccepted) errors.termsAccepted = 'Confirm that you accept the terms and conditions'

  return Object.fromEntries(Object.entries(errors).filter(([, message]) => message !== undefined))
}

function toBody(values: FormValues): CreateRequestBody {
  const additional = values.additionalRequirements.trim()
  return {
    costCode: values.costCode.trim(),
    budgetHolderName: values.budgetHolderName.trim(),
    budgetHolderEmail: values.budgetHolderEmail.trim(),
    buildingId: values.location.buildingId ?? 0,
    start: parseLocal(values.start)!.toISOString(),
    end: parseLocal(values.end)!.toISOString(),
    sinkRequired: values.sinkRequired ?? false,
    clinicalCouchRequired: values.clinicalCouchRequired ?? false,
    additionalRequirements: additional === '' ? null : additional,
    termsAccepted: values.termsAccepted,
  }
}

/** Splits a 400's errors into field errors and anything the form has no field for. */
function mapServerErrors(serverErrors: Record<string, string[]>): { fields: FieldErrors; other: string[] } {
  const fields: FieldErrors = {}
  const other: string[] = []
  for (const [key, messages] of Object.entries(serverErrors)) {
    const field = serverFieldMap[key] ?? (fieldOrder.includes(key as Field) ? (key as Field) : undefined)
    if (field && messages[0]) fields[field] = messages[0]
    else other.push(...messages)
  }
  return { fields, other }
}

const inputClass = (hasError: boolean, width = 'max-w-md') =>
  ['block w-full rounded border-2 px-3 py-2', width, hasError ? 'border-nhs-red' : 'border-slate-600'].join(' ')

function FieldError({ id, message }: { id: string; message?: string }) {
  if (!message) return null
  return (
    <p id={id} className="mb-1 font-semibold text-nhs-red">
      <span className="sr-only">Error:</span> {message}
    </p>
  )
}

interface FormGroupProps {
  id: string
  label: string
  hint?: string
  error?: string
  children: (describedBy: string | undefined) => ReactNode
}

/** Label, optional hint and error message, then the control, wired together with aria-describedby. */
function FormGroup({ id, label, hint, error, children }: FormGroupProps) {
  const describedBy = [hint && `${id}-hint`, error && `${id}-error`].filter(Boolean).join(' ') || undefined
  return (
    <div className={error ? 'border-l-4 border-nhs-red pl-4' : undefined}>
      <label htmlFor={id} className="mb-1 block font-semibold">
        {label}
      </label>
      {hint && (
        <p id={`${id}-hint`} className="mb-1 text-slate-600">
          {hint}
        </p>
      )}
      <FieldError id={`${id}-error`} message={error} />
      {children(describedBy)}
    </div>
  )
}

interface YesNoProps {
  name: 'sinkRequired' | 'clinicalCouchRequired'
  legend: string
  value: boolean | null
  error?: string
  onChange: (value: boolean) => void
}

function YesNo({ name, legend, value, error, onChange }: YesNoProps) {
  const errorId = `${name}-error`
  return (
    <fieldset
      aria-describedby={error ? errorId : undefined}
      className={error ? 'border-l-4 border-nhs-red pl-4' : undefined}
    >
      <legend className="mb-1 font-semibold">{legend}</legend>
      <FieldError id={errorId} message={error} />
      <div className="flex gap-6">
        {[
          { label: 'Yes', option: true, id: `${name}-yes` },
          { label: 'No', option: false, id: `${name}-no` },
        ].map(({ label, option, id }) => (
          <div key={id} className="flex items-center gap-2">
            <input
              id={id}
              type="radio"
              name={name}
              checked={value === option}
              onChange={() => onChange(option)}
              className="size-5 accent-nhs-blue"
            />
            <label htmlFor={id}>{label}</label>
          </div>
        ))}
      </div>
    </fieldset>
  )
}

/** Where the error summary link for a field sends focus. */
function focusTarget(field: Field, values: FormValues): string {
  switch (field) {
    case 'location':
      return firstUnchosenSelectId(values.location, LOCATION_ID_PREFIX)
    case 'sinkRequired':
    case 'clinicalCouchRequired':
      return `${field}-yes`
    default:
      return field
  }
}

export function NewRequestPage() {
  const { state } = useAuth()
  const navigate = useNavigate()
  const [values, setValues] = useState<FormValues>(initialValues)
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({})
  const [formError, setFormError] = useState<string>()
  const [failedSubmits, setFailedSubmits] = useState(0)
  const [submitting, setSubmitting] = useState(false)

  const hasErrors = formError !== undefined || Object.keys(fieldErrors).length > 0

  useEffect(() => {
    document.title = `${hasErrors ? 'Error: ' : ''}New request - MPFT Clinic Space`
  }, [hasErrors])

  // Rendered under <RequireAuth>, so the user is always known here.
  if (state.status !== 'authenticated') return null
  const { user } = state

  function set<K extends keyof FormValues>(field: K, value: FormValues[K]) {
    setValues((current) => ({ ...current, [field]: value }))
  }

  function fail(fields: FieldErrors, form?: string) {
    setFieldErrors(fields)
    setFormError(form)
    setFailedSubmits((n) => n + 1)
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()

    const errors = validate(values, new Date())
    if (Object.keys(errors).length > 0) {
      fail(errors)
      return
    }

    setSubmitting(true)
    try {
      const { id } = await createRequest(toBody(values))
      navigate(`/requests/${id}`, { state: { submitted: true } })
    } catch (error) {
      if (error instanceof ApiError && error.status === 400 && error.problem?.errors) {
        const { fields, other } = mapServerErrors(error.problem.errors)
        fail(fields, other.length > 0 ? other.join(' ') : undefined)
      } else if (error instanceof ApiError && error.status === 403) {
        fail({}, 'Only requesters can submit clinical space requests.')
      } else {
        fail({}, 'Your request could not be submitted right now. Try again in a moment.')
      }
    } finally {
      setSubmitting(false)
    }
  }

  const summaryErrors: SummaryError[] = fieldOrder.flatMap((field) => {
    const message = fieldErrors[field]
    return message ? [{ target: focusTarget(field, values), message }] : []
  })

  return (
    <div className="max-w-2xl">
      {hasErrors && <ErrorSummary formError={formError} errors={summaryErrors} focusKey={failedSubmits} />}

      <h1 className="mb-2 text-3xl font-bold">Request clinical space</h1>
      <p className="mb-6">All fields are required unless marked optional.</p>

      <form noValidate onSubmit={handleSubmit} className="space-y-8">
        <section aria-labelledby="requester-heading" className="rounded border border-slate-200 bg-white p-4">
          <h2 id="requester-heading" className="mb-2 text-lg font-semibold">
            Your details
          </h2>
          <dl className="grid grid-cols-[auto_1fr] gap-x-6 gap-y-1">
            <dt className="font-semibold">Name</dt>
            <dd>{user.fullName}</dd>
            <dt className="font-semibold">Email</dt>
            <dd>{user.email}</dd>
          </dl>
        </section>

        <section aria-labelledby="funding-heading" className="space-y-6">
          <h2 id="funding-heading" className="text-xl font-bold">
            Funding
          </h2>
          <FormGroup id="costCode" label="Cost code" error={fieldErrors.costCode}>
            {(describedBy) => (
              <input
                id="costCode"
                type="text"
                spellCheck={false}
                value={values.costCode}
                onChange={(e) => set('costCode', e.target.value)}
                aria-invalid={fieldErrors.costCode ? true : undefined}
                aria-describedby={describedBy}
                className={inputClass(fieldErrors.costCode !== undefined, 'max-w-xs')}
              />
            )}
          </FormGroup>
          <FormGroup id="budgetHolderName" label="Budget holder name" error={fieldErrors.budgetHolderName}>
            {(describedBy) => (
              <input
                id="budgetHolderName"
                type="text"
                autoComplete="off"
                value={values.budgetHolderName}
                onChange={(e) => set('budgetHolderName', e.target.value)}
                aria-invalid={fieldErrors.budgetHolderName ? true : undefined}
                aria-describedby={describedBy}
                className={inputClass(fieldErrors.budgetHolderName !== undefined)}
              />
            )}
          </FormGroup>
          <FormGroup id="budgetHolderEmail" label="Budget holder email address" error={fieldErrors.budgetHolderEmail}>
            {(describedBy) => (
              <input
                id="budgetHolderEmail"
                type="email"
                autoComplete="off"
                spellCheck={false}
                value={values.budgetHolderEmail}
                onChange={(e) => set('budgetHolderEmail', e.target.value)}
                aria-invalid={fieldErrors.budgetHolderEmail ? true : undefined}
                aria-describedby={describedBy}
                className={inputClass(fieldErrors.budgetHolderEmail !== undefined)}
              />
            )}
          </FormGroup>
        </section>

        <section aria-labelledby="space-heading" className="space-y-6">
          <h2 id="space-heading" className="text-xl font-bold">
            Space and time
          </h2>
          <LocationPicker
            value={values.location}
            onChange={(location) => set('location', location)}
            idPrefix={LOCATION_ID_PREFIX}
            showLegend
            error={fieldErrors.location}
          />
          <FormGroup id="start" label="Start" hint="For example, 9:00am on the day you need the space" error={fieldErrors.start}>
            {(describedBy) => (
              <input
                id="start"
                type="datetime-local"
                value={values.start}
                onChange={(e) => set('start', e.target.value)}
                aria-invalid={fieldErrors.start ? true : undefined}
                aria-describedby={describedBy}
                className={inputClass(fieldErrors.start !== undefined, 'max-w-xs')}
              />
            )}
          </FormGroup>
          <FormGroup id="end" label="End" error={fieldErrors.end}>
            {(describedBy) => (
              <input
                id="end"
                type="datetime-local"
                value={values.end}
                min={values.start || undefined}
                onChange={(e) => set('end', e.target.value)}
                aria-invalid={fieldErrors.end ? true : undefined}
                aria-describedby={describedBy}
                className={inputClass(fieldErrors.end !== undefined, 'max-w-xs')}
              />
            )}
          </FormGroup>
        </section>

        <section aria-labelledby="facilities-heading" className="space-y-6">
          <h2 id="facilities-heading" className="text-xl font-bold">
            Facilities
          </h2>
          <YesNo
            name="sinkRequired"
            legend="Do you need a sink?"
            value={values.sinkRequired}
            error={fieldErrors.sinkRequired}
            onChange={(value) => set('sinkRequired', value)}
          />
          <YesNo
            name="clinicalCouchRequired"
            legend="Do you need a clinical couch?"
            value={values.clinicalCouchRequired}
            error={fieldErrors.clinicalCouchRequired}
            onChange={(value) => set('clinicalCouchRequired', value)}
          />
          <FormGroup
            id="additionalRequirements"
            label="Additional requirements (optional)"
            hint={`For example, wheelchair access or specialist equipment. Up to ${requestLimits.additionalRequirements} characters.`}
            error={fieldErrors.additionalRequirements}
          >
            {(describedBy) => (
              <textarea
                id="additionalRequirements"
                rows={4}
                value={values.additionalRequirements}
                onChange={(e) => set('additionalRequirements', e.target.value)}
                aria-invalid={fieldErrors.additionalRequirements ? true : undefined}
                aria-describedby={describedBy}
                className={inputClass(fieldErrors.additionalRequirements !== undefined, 'max-w-xl')}
              />
            )}
          </FormGroup>
        </section>

        <section aria-labelledby="terms-heading" className="space-y-3">
          <h2 id="terms-heading" className="text-xl font-bold">
            Terms and conditions
          </h2>
          {/* Placeholder wording until the Trust supplies the real terms. */}
          <p className="max-w-prose">
            By submitting this request you agree to leave the space clean and tidy, to use it only for the clinical
            purpose requested, and that the cost will be charged to the cost code above.
          </p>
          <div className={fieldErrors.termsAccepted ? 'border-l-4 border-nhs-red pl-4' : undefined}>
            <FieldError id="termsAccepted-error" message={fieldErrors.termsAccepted} />
            <div className="flex items-center gap-2">
              <input
                id="termsAccepted"
                type="checkbox"
                checked={values.termsAccepted}
                onChange={(e) => set('termsAccepted', e.target.checked)}
                aria-invalid={fieldErrors.termsAccepted ? true : undefined}
                aria-describedby={fieldErrors.termsAccepted ? 'termsAccepted-error' : undefined}
                className="size-5 accent-nhs-blue"
              />
              <label htmlFor="termsAccepted">I accept the terms and conditions</label>
            </div>
          </div>
        </section>

        <button
          type="submit"
          disabled={submitting}
          className="rounded bg-nhs-green px-5 py-2 font-semibold text-white shadow-[0_4px_0_#00401e] hover:bg-[#00662f] disabled:opacity-60"
        >
          {submitting ? 'Submitting…' : 'Submit request'}
        </button>
      </form>
    </div>
  )
}
