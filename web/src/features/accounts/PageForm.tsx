import { useState } from 'react'
import type { ReactNode } from 'react'
import { Button, ErrorNote } from '../../components/ui'

/** A form that fills the page: says why it was refused, and stays blocked once done, as another screen takes its place. */
export function PageForm({ action, onSubmit, children }: { action: string; onSubmit: () => Promise<void>; children: ReactNode }) {
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  return (
    <form className="grid gap-5" onSubmit={async e => {
      e.preventDefault()
      setBusy(true)
      setError('')
      try {
        await onSubmit()
      } catch (problem) {
        setError((problem as Error).message)
        setBusy(false)
      }
    }}>
      {children}
      <ErrorNote>{error}</ErrorNote>
      <Button type="submit" tone="primary" disabled={busy}>{action}</Button>
    </form>
  )
}
