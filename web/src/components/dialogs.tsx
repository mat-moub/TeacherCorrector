import { Check, Trash, X } from '@phosphor-icons/react'
import type { Icon } from '@phosphor-icons/react'
import { useEffect, useId, useRef, useState } from 'react'
import type { ReactNode } from 'react'
import { Button, ErrorNote, IconButton } from './ui'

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
    <dialog ref={ref} aria-labelledby={titleId} onCancel={e => { e.preventDefault(); e.stopPropagation(); onClose() }}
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
export function FormDialog({ title, save, saveIcon: SaveIcon = Check, onSave, onClose, children }:
  { title: string; save: string; saveIcon?: Icon; onSave: () => Promise<void>; onClose: () => void; children: ReactNode }) {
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
          <Button type="submit" tone="primary" busy={busy}><SaveIcon size={20} aria-hidden />{save}</Button>
        </div>
      </form>
    </Dialog>
  )
}

/** Asks before a deletion, which cannot be undone. */
export const ConfirmDialog = ({ title, confirm, onConfirm, onClose, children }:
  { title: string; confirm: string; onConfirm: () => Promise<void>; onClose: () => void; children: ReactNode }) =>
  <FormDialog title={title} save={confirm} saveIcon={Trash} onSave={onConfirm} onClose={onClose}><p className="text-pencil">{children}</p></FormDialog>
