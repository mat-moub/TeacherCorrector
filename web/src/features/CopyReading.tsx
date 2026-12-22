import { useState } from 'react'
import { Link } from 'react-router'
import { api } from '../api'
import type { Copy } from '../api'
import { buttonClass } from '../components/buttonClass'
import { Button, ErrorNote } from '../components/ui'
import { fullName } from '../format'

/** Where the automatic reading of a copy stands, with another try when it failed. */
export function CopyReading({ assignmentId, copy, onRetried }: { assignmentId: number; copy: Copy; onRetried: () => Promise<void> }) {
  const [retrying, setRetrying] = useState(false)
  const [error, setError] = useState<string>()
  const retry = async () => {
    setRetrying(true)
    setError(undefined)
    try {
      await api.retryReading(assignmentId, copy.studentId)
      await onRetried()
    } catch (e) {
      setError((e as Error).message)
    } finally {
      setRetrying(false)
    }
  }
  const name = fullName(copy)
  const checking = `/devoirs/${assignmentId}/copies/${copy.studentId}`
  if (copy.reading === 'Pending') return <span className="text-sm text-pencil">Lecture en cours…</span>
  if (copy.reading === 'Done') return <Link to={checking} className={buttonClass()} aria-label={`Vérifier la lecture de la copie de ${name}`}>Vérifier la lecture</Link>
  if (copy.reading === 'Checked') return <Link to={checking} className="inline-flex min-h-11 items-center font-semibold text-done underline" aria-label={`Revoir la lecture de la copie de ${name}`}>Lecture vérifiée</Link>
  if (copy.reading !== 'Failed') return null
  return (
    <>
      <span className="rounded bg-margin-soft px-2 py-0.5 text-sm font-semibold text-[#9c1638]">Lecture impossible</span>
      <Button disabled={retrying} aria-label={`Relancer la lecture de la copie de ${name}`} onClick={() => void retry()}>Relancer</Button>
      <ErrorNote>{error}</ErrorNote>
    </>
  )
}
