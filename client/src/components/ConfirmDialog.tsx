import { useEffect, useRef, type ReactNode } from 'react'

interface ConfirmDialogProps {
  open: boolean
  title: string
  children: ReactNode
  confirmLabel: string
  /** Tailwind classes for the confirm button's colour. */
  confirmClassName: string
  /** True while the action runs: both buttons are disabled and Escape does nothing. */
  busy?: boolean
  /** Shown inside the dialog, e.g. when the action failed and can be retried. */
  error?: string
  onConfirm: () => void
  onCancel: () => void
}

/**
 * A modal "are you sure?" built on the native `<dialog>`, which traps focus, closes on Escape and
 * returns focus to the opener. Focus starts on Cancel, so pressing Enter straight away does nothing harmful.
 */
export function ConfirmDialog({
  open,
  title,
  children,
  confirmLabel,
  confirmClassName,
  busy = false,
  error,
  onConfirm,
  onCancel,
}: ConfirmDialogProps) {
  const dialogRef = useRef<HTMLDialogElement>(null)
  const cancelRef = useRef<HTMLButtonElement>(null)

  useEffect(() => {
    const dialog = dialogRef.current
    if (!dialog) return
    if (open && !dialog.open) {
      dialog.showModal()
      cancelRef.current?.focus()
    } else if (!open && dialog.open) {
      dialog.close()
    }
  }, [open])

  const buttonClass = 'rounded px-5 py-2 font-semibold disabled:cursor-not-allowed disabled:opacity-50'

  return (
    <dialog
      ref={dialogRef}
      aria-labelledby="confirm-dialog-title"
      aria-describedby="confirm-dialog-body"
      onCancel={(event) => {
        // Escape: let the parent close it, or keep it open while the action runs.
        event.preventDefault()
        if (!busy) onCancel()
      }}
      className="m-auto w-[min(32rem,calc(100%-2rem))] rounded border-4 border-slate-800 bg-white p-6 text-slate-900 backdrop:bg-black/50"
    >
      <h2 id="confirm-dialog-title" className="mb-3 text-2xl font-bold">
        {title}
      </h2>
      <div id="confirm-dialog-body" className="mb-6 space-y-2">
        {children}
      </div>
      {error && (
        <p role="alert" className="mb-4 font-semibold text-nhs-red">
          {error}
        </p>
      )}
      <div className="flex flex-wrap gap-3">
        <button
          type="button"
          onClick={onConfirm}
          disabled={busy}
          className={`${buttonClass} text-white ${confirmClassName}`}
        >
          {busy ? 'Saving…' : confirmLabel}
        </button>
        <button
          ref={cancelRef}
          type="button"
          onClick={onCancel}
          disabled={busy}
          className={`${buttonClass} border-2 border-slate-700 bg-white text-slate-900`}
        >
          Cancel
        </button>
      </div>
    </dialog>
  )
}
