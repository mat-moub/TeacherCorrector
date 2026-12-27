import { ArrowClockwise, CheckCircle, Eye, HourglassMedium, WarningCircle } from '@phosphor-icons/react'
import { useState } from 'react'
import { Link } from 'react-router'
import { api } from '../api'
import type { Assignment, Copy } from '../api'
import { buttonClass } from '../components/buttonClass'
import { Button, ErrorNote, Extra, Working } from '../components/ui'
import { fullName } from '../format'
import { CancelReading } from './CancelReading'
import { isReadyToGrade } from './nextCopy'

/** Where the automatic reading of a copy stands, with a way to stop it, and another try when it failed. */
export function CopyReading({ assignment, copy, paused, onChanged }: { assignment: Assignment; copy: Copy; paused: boolean; onChanged: () => Promise<void> }) {
  const [retrying, setRetrying] = useState(false)
  const [error, setError] = useState<string>()
  const retry = async () => {
    setRetrying(true)
    setError(undefined)
    try {
      await api.retryReading(assignment.id, copy.studentId)
      await onChanged()
    } catch (e) {
      setError((e as Error).message)
    } finally {
      setRetrying(false)
    }
  }
  const name = fullName(copy)
  const checking = `/devoirs/${assignment.id}/copies/${copy.studentId}`
  if (copy.reading === 'Pending') return paused
    ? <span className="flex items-center gap-1.5 text-sm text-pencil"><HourglassMedium size={18} aria-hidden />En attente de crédits</span>
    : (
      <>
        <Working className="text-sm text-pencil">Lecture en cours…</Working>
        {copy.copyId !== null && <CancelReading copyId={copy.copyId} owner={`de la copie de ${name}`} onCancelled={onChanged} />}
      </>
    )
  if (copy.reading === 'Done' && isReadyToGrade(assignment.kind)(copy)) return <Link to={checking} className="inline-flex min-h-11 items-center gap-1.5 text-pencil underline" aria-label={`Voir la lecture de la copie de ${name}`}><Eye size={20} aria-hidden />Lecture</Link>
  if (copy.reading === 'Done') return <Link to={checking} className={buttonClass()} aria-label={`Vérifier la lecture de la copie de ${name}`}><Eye size={20} aria-hidden /><span>Vérifier <Extra>la lecture</Extra></span></Link>
  if (copy.reading === 'Checked') return <Link to={checking} className="inline-flex min-h-11 items-center gap-1.5 font-semibold text-done underline" aria-label={`Revoir la lecture de la copie de ${name}`}><CheckCircle size={20} aria-hidden /><span><Extra>Lecture</Extra> <span className="inline-block max-sm:first-letter:uppercase">vérifiée</span></span></Link>
  if (copy.reading !== 'Failed') return null
  return (
    <>
      <span className="flex items-center gap-1.5 rounded bg-margin-soft px-2 py-0.5 text-sm font-semibold text-alert"><WarningCircle size={18} aria-hidden />Copie non lue</span>
      <Button busy={retrying} aria-label={`Relancer la lecture de la copie de ${name}`} onClick={() => void retry()}><ArrowClockwise size={20} aria-hidden />Relancer</Button>
      <ErrorNote>{error}</ErrorNote>
    </>
  )
}
