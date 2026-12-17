import { X } from '@phosphor-icons/react'
import { useEffect, useId, useRef, useState } from 'react'
import type { ButtonHTMLAttributes, ComponentProps, ReactNode } from 'react'
import { buttonClass } from './buttonClass'
import type { Tone } from './buttonClass'

export function Button({ tone = 'plain', className = '', ...props }: ButtonHTMLAttributes<HTMLButtonElement> & { tone?: Tone }) {
  return <button type="button" {...props} className={`${buttonClass(tone)} ${className}`} />
}

/** A square button holding only an icon; its label is read aloud and shown on hover. */
export function IconButton({ label, className = '', ...props }: ButtonHTMLAttributes<HTMLButtonElement> & { label: string }) {
  return <button type="button" aria-label={label} title={label} {...props}
    className={`grid size-11 shrink-0 place-items-center rounded-md text-pencil hover:bg-blotter hover:text-ink ${className}`} />
}

const control = 'w-full min-h-11 rounded-md border border-pencil/60 bg-paper px-3 py-2 text-ink placeholder:text-pencil focus:border-ink'

function Labelled({ label, hint, children }: { label: string; hint?: string; children: (ids: { id: string; hintId?: string }) => ReactNode }) {
  const id = useId()
  return (
    <div className="grid gap-1.5">
      <label htmlFor={id} className="font-semibold">{label}</label>
      {children({ id, hintId: hint ? `${id}-hint` : undefined })}
      {hint && <p id={`${id}-hint`} className="text-sm text-pencil">{hint}</p>}
    </div>
  )
}
type FieldProps = { label: string; hint?: string }
export const Field = ({ label, hint, ...props }: FieldProps & ComponentProps<'input'>) =>
  <Labelled label={label} hint={hint}>{({ id, hintId }) => <input id={id} aria-describedby={hintId} className={control} {...props} />}</Labelled>
export const TextArea = ({ label, hint, ...props }: FieldProps & ComponentProps<'textarea'>) =>
  <Labelled label={label} hint={hint}>{({ id, hintId }) => <textarea id={id} aria-describedby={hintId} rows={6} className={control} {...props} />}</Labelled>
export const Select = ({ label, hint, ...props }: FieldProps & ComponentProps<'select'>) =>
  <Labelled label={label} hint={hint}>{({ id, hintId }) => <select id={id} aria-describedby={hintId} className={control} {...props} />}</Labelled>

export const ErrorNote = ({ children }: { children?: ReactNode }) =>
  children ? <p role="alert" className="rounded-md bg-margin-soft px-4 py-3 text-[#9c1638]">{children}</p> : null

export const Loading = () => <output className="block py-10 text-pencil">Chargement…</output>

export function Empty({ title, children, action }: { title: string; children: ReactNode; action?: ReactNode }) {
  return (
    <div className="rounded-lg bg-blotter px-6 py-10">
      <h2 className="text-xl">{title}</h2>
      <p className="mt-2 mb-5 max-w-prose text-pencil">{children}</p>
      {action}
    </div>
  )
}

export function PageHead({ title, note, children }: { title: string; note?: ReactNode; children?: ReactNode }) {
  return (
    <header className="mb-8 flex flex-wrap items-end justify-between gap-x-8 gap-y-4">
      <div>
        <h1 className="text-3xl leading-tight sm:text-4xl">{title}</h1>
        {note && <p className="mt-1 text-pencil">{note}</p>}
      </div>
      {children && <div className="flex flex-wrap gap-2">{children}</div>}
    </header>
  )
}

export function Dialog({ title, onClose, wide = false, children }: { title: string; onClose: () => void; wide?: boolean; children: ReactNode }) {
  const ref = useRef<HTMLDialogElement>(null)
  const titleId = useId()
  useEffect(() => {
    const dialog = ref.current
    if (!dialog || dialog.open) return
    dialog.showModal()
    // Otherwise the close button, first in the page, takes the focus.
    dialog.querySelector<HTMLElement>('input, select, textarea')?.focus()
  }, [])
  return (
    <dialog ref={ref} aria-labelledby={titleId} onCancel={e => { e.preventDefault(); onClose() }}
      className={`m-auto max-h-[92dvh] w-[calc(100vw-2rem)] overflow-y-auto rounded-lg bg-paper p-6 text-ink ${wide ? 'max-w-4xl' : 'max-w-lg'}`}>
      <div className="mb-5 flex items-start justify-between gap-4">
        <h2 id={titleId} className="text-2xl leading-tight">{title}</h2>
        <IconButton label="Fermer" onClick={onClose} className="-mt-2 -mr-2"><X size={20} aria-hidden /></IconButton>
      </div>
      {children}
    </dialog>
  )
}

/** A form in a dialog: closes once saved, stays open with the reason when it could not be. */
export function FormDialog({ title, save, onSave, onClose, children }:
  { title: string; save: string; onSave: () => Promise<void>; onClose: () => void; children: ReactNode }) {
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  return (
    <Dialog title={title} onClose={onClose}>
      <form className="grid gap-5" onSubmit={async e => {
        e.preventDefault()
        setBusy(true)
        setError('')
        try {
          await onSave()
          onClose()
        } catch (problem) {
          setError((problem as Error).message)
          setBusy(false)
        }
      }}>
        {children}
        <ErrorNote>{error}</ErrorNote>
        <div className="flex flex-wrap justify-end gap-2">
          <Button onClick={onClose}>Annuler</Button>
          <Button type="submit" tone="primary" disabled={busy}>{save}</Button>
        </div>
      </form>
    </Dialog>
  )
}

/** Asks before something that cannot be undone. */
export const ConfirmDialog = ({ title, confirm, onConfirm, onClose, children }:
  { title: string; confirm: string; onConfirm: () => Promise<void>; onClose: () => void; children: ReactNode }) =>
  <FormDialog title={title} save={confirm} onSave={onConfirm} onClose={onClose}><p className="text-pencil">{children}</p></FormDialog>

/** How many copies have arrived, as a bar and in words. */
export function Received({ received, students }: { received: number; students: number }) {
  const complete = students > 0 && received === students
  return (
    <div className="w-full max-w-56">
      <p className={`text-sm font-semibold ${complete ? 'text-done' : ''}`}>
        {complete ? 'Toutes les copies sont reçues' : `${received} ${received < 2 ? 'copie reçue' : 'copies reçues'} sur ${students}`}
      </p>
      <div aria-hidden className="mt-1.5 h-2 rounded-full bg-rule">
        <div className="h-full rounded-full bg-done" style={{ width: `${students ? Math.min(100, received / students * 100) : 0}%` }} />
      </div>
    </div>
  )
}
