import { X } from '@phosphor-icons/react'
import { useState } from 'react'
import { api } from '../api'
import { Button, ErrorNote } from '../components/ui'

/** Stops a reading that takes too long. The copy and its photos stay. `owner` completes the label: "de Zoé Bernard". */
export function CancelReading({ copyId, owner, onCancelled }: { copyId: number; owner: string; onCancelled: () => Promise<void> }) {
  const [cancelling, setCancelling] = useState(false)
  const [error, setError] = useState<string>()
  const cancel = async () => {
    setCancelling(true)
    setError(undefined)
    try {
      await api.cancelReading(copyId)
      await onCancelled()
    } catch (e) {
      setError((e as Error).message)
    } finally {
      setCancelling(false)
    }
  }
  return (
    <>
      <Button busy={cancelling} aria-label={`Annuler la lecture ${owner}`} onClick={() => void cancel()}><X size={20} aria-hidden />Annuler</Button>
      <ErrorNote>{error}</ErrorNote>
    </>
  )
}
