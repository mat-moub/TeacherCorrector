import { ArrowCounterClockwise, Check, LockOpen } from '@phosphor-icons/react'
import { useState } from 'react'
import { FormDialog } from '../../components/dialogs'
import { Button, Extra } from '../../components/ui'

interface Props {
  isApproved: boolean
  /** Why the score cannot be approved yet. */
  blocked?: string
  /** Tells whether it was saved, as `reopen` does. */
  approve: () => Promise<boolean>
  reopen: () => Promise<boolean>
  onApproved: () => Promise<void>
  /** The score no longer counts in the results of the class. */
  onReopened: () => Promise<void>
  /** Prepares the grading anew, without the teacher's changes. */
  onRestart: () => Promise<void>
  /** What a new start forgets. */
  restartNote: string
}

/** Makes the score final, opens it again, or starts the grading anew. */
export function GradingActions({ isApproved, blocked, approve, reopen, onApproved, onReopened, onRestart, restartNote }: Props) {
  const [busy, setBusy] = useState(false)
  const [restarting, setRestarting] = useState(false)
  const finish = async () => {
    setBusy(true)
    if (await approve()) await onApproved()
    setBusy(false)
  }
  const openAgain = async () => { if (await reopen()) await onReopened() }
  return (
    <>
      {blocked && !isApproved && <p className="mt-4 font-semibold text-alert">{blocked}</p>}
      <div className="mt-4 flex flex-wrap gap-2">
        {isApproved
          ? <Button onClick={() => void openAgain()}><LockOpen size={20} aria-hidden />Modifier la note</Button>
          : <Button tone="primary" className="max-sm:w-full" busy={busy} disabled={!!blocked} onClick={() => void finish()}><Check size={20} weight="bold" aria-hidden /><span>Valider <Extra>la note</Extra></span></Button>}
        {!isApproved && <Button className="max-sm:w-full" disabled={busy} onClick={() => setRestarting(true)}><ArrowCounterClockwise size={20} aria-hidden />Recommencer la correction</Button>}
      </div>
      {restarting && (
        <FormDialog title="Recommencer la correction ?" save="Recommencer" saveIcon={ArrowCounterClockwise} onSave={onRestart} onClose={() => setRestarting(false)}>
          <p className="text-pencil">{restartNote}</p>
        </FormDialog>
      )}
    </>
  )
}
