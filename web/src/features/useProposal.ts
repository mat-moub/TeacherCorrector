import { useState } from 'react'

/** Asks the server for a text to propose. `busy` says what is going on, and `error` why nothing came. */
export function useProposal() {
  const [busy, setBusy] = useState<string>()
  const [error, setError] = useState<string>()

  const propose = async <T>(message: string, ask: () => Promise<T>, onProposed: (proposal: T) => void) => {
    setBusy(message)
    setError(undefined)
    try {
      onProposed(await ask())
    } catch (e) {
      setError((e as Error).message)
    } finally {
      setBusy(undefined)
    }
  }
  return { busy, error, propose }
}
