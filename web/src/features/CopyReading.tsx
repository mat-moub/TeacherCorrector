import { ArrowClockwise, CheckCircle, Eye, HourglassMedium, WarningCircle } from '@phosphor-icons/react'
import { useState } from 'react'
import { Link } from 'react-router'
import { api } from '../api'
import type { Copy } from '../api'
import { buttonClass } from '../components/buttonClass'
import { Button, ErrorNote, Extra, Working } from '../components/ui'
import { fullName } from '../format'

/** Where the automatic reading of a copy stands, with another try when it failed. */
export function CopyReading({ assignmentId, copy, paused, onRetried }: { assignmentId: number; copy: Copy; paused: boolean; onRetried: () => Promise<void> }) {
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
  if (copy.reading === 'Pending') return paused
    ? <span className="flex items-center gap-1.5 text-sm text-pencil"><HourglassMedium size={18} aria-hidden />En attente de crédits</span>
    : <Working className="text-sm text-pencil">Lecture en cours…</Working>
  if (copy.reading === 'Done') return <Link to={checking} className={buttonClass()} aria-label={`Vérifier la lecture de la copie de ${name}`}><Eye size={20} aria-hidden /><span>Vérifier <Extra>la lecture</Extra></span></Link>
  if (copy.reading === 'Checked') return <Link to={checking} className="inline-flex min-h-11 items-center gap-1.5 font-semibold text-done underline" aria-label={`Revoir la lecture de la copie de ${name}`}><CheckCircle size={20} aria-hidden /><span><Extra>Lecture</Extra> <span className="inline-block max-sm:first-letter:uppercase">vérifiée</span></span></Link>
  if (copy.reading !== 'Failed') return null
  return (
    <>
      <span className="flex items-center gap-1.5 rounded bg-margin-soft px-2 py-0.5 text-sm font-semibold text-[#9c1638]"><WarningCircle size={18} aria-hidden />Lecture impossible</span>
      <Button busy={retrying} aria-label={`Relancer la lecture de la copie de ${name}`} onClick={() => void retry()}><ArrowClockwise size={20} aria-hidden />Relancer</Button>
      <ErrorNote>{error}</ErrorNote>
    </>
  )
}
