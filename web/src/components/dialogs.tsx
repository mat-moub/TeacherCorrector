import { Check, Trash, X } from '@phosphor-icons/react'
import type { Icon } from '@phosphor-icons/react'
import { createContext, useContext, useEffect, useId, useLayoutEffect, useMemo, useRef, useState } from 'react'
import type { ReactNode } from 'react'
import { createPortal } from 'react-dom'
import { Button, ErrorNote, IconButton } from './ui'

interface Step { title: string; wide: boolean; onClose: () => void }
/** What a dialog offers to a step shown inside it: a place, and its heading. */
const DialogHost = createContext<{ place: HTMLElement | null; setStep: (step?: Step) => void } | null>(null)

export function Dialog({ title, onClose, wide = false, children }: { title: string; onClose: () => void; wide?: boolean; children: ReactNode }) {
  const ref = useRef<HTMLDialogElement>(null)
  const titleId = useId()
  const [step, setStep] = useState<Step>()
  const [place, setPlace] = useState<HTMLElement | null>(null)
  const shown = step ?? { title, wide, onClose }
  useEffect(() => {
    const dialog = ref.current
    if (!dialog || dialog.open) return
    dialog.showModal()
    // Otherwise the close button, first in the page, takes the focus.
    dialog.querySelector<HTMLElement>('input, select, textarea')?.focus()
  }, [])
  const host = useMemo(() => ({ place, setStep }), [place])

  // A step starts at the top of the dialog; leaving it goes back to where the teacher was.
  const inStep = step !== undefined
  useLayoutEffect(() => {
    const dialog = ref.current
    if (!dialog || !inStep) return
    const left = dialog.scrollTop
    dialog.scrollTop = 0
    // What had the focus is now hidden.
    dialog.focus()
    return () => { dialog.scrollTop = left }
  }, [inStep])
  return (
    <dialog ref={ref} aria-labelledby={titleId} tabIndex={-1} onCancel={e => { e.preventDefault(); shown.onClose() }}
      className={`m-auto max-h-[92dvh] outline-none w-[calc(100vw-2rem)] overflow-y-auto rounded-lg bg-paper p-5 sm:p-6 text-ink ${shown.wide ? 'max-w-4xl' : 'max-w-lg'}`}>
      <div className="mb-5 flex items-start justify-between gap-4">
        <h2 id={titleId} className="text-2xl leading-tight">{shown.title}</h2>
        <IconButton label="Fermer" onClick={shown.onClose} className="-mt-2 -mr-2"><X size={20} aria-hidden /></IconButton>
      </div>
      {/* Hidden rather than removed: what was typed is there when the step ends. */}
      <DialogHost value={host}><div hidden={!!step}>{children}</div></DialogHost>
      <div ref={setPlace} />
    </dialog>
  )
}

/** A step of what is being done: it takes the place of the content of the open dialog, so that dialogs never pile up. Outside one, it opens its own. */
export function DialogStep({ title, onClose, wide = false, children }: { title: string; onClose: () => void; wide?: boolean; children: ReactNode }) {
  const host = useContext(DialogHost)
  const setStep = host?.setStep
  const close = useRef(onClose)
  useEffect(() => { close.current = onClose })
  useEffect(() => {
    setStep?.({ title, wide, onClose: () => close.current() })
    return () => setStep?.(undefined)
  }, [setStep, title, wide])
  if (!host) return <Dialog title={title} onClose={onClose} wide={wide}>{children}</Dialog>
  return host.place && createPortal(children, host.place)
}

/** The way out and the action of a step, always side by side: on a narrow phone, their words wrap rather than the buttons. */
export const DialogActions = ({ onClose, children }: { onClose: () => void; children: ReactNode }) => (
  <div className="flex justify-end gap-2">
    <Button onClick={onClose}>Annuler</Button>
    {children}
  </div>
)

/** A form in a dialog, or in place of the one it is opened from: closes once saved, stays open with the reason when it could not be. `ready`: whether it can be saved. */
export function FormDialog({ title, wide, save, saveIcon: SaveIcon = Check, ready = true, onSave, onClose, children }:
  { title: string; wide?: boolean; save: string; saveIcon?: Icon; ready?: boolean; onSave: () => Promise<void>; onClose: () => void; children: ReactNode }) {
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  return (
    <DialogStep title={title} wide={wide} onClose={onClose}>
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
        <DialogActions onClose={onClose}>
          <Button type="submit" tone="primary" busy={busy} disabled={!ready}><SaveIcon size={20} aria-hidden />{save}</Button>
        </DialogActions>
      </form>
    </DialogStep>
  )
}

/** Asks before a deletion, which cannot be undone. */
export const ConfirmDialog = ({ title, confirm, onConfirm, onClose, children }:
  { title: string; confirm: string; onConfirm: () => Promise<void>; onClose: () => void; children: ReactNode }) =>
  <FormDialog title={title} save={confirm} saveIcon={Trash} onSave={onConfirm} onClose={onClose}><p className="text-pencil">{children}</p></FormDialog>
