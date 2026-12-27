import { useCallback, useRef, useState } from 'react'

/** What the server answered last, and the teacher's changes sent one after the other. */
export function useSaves<T>(first: T) {
  const [current, setCurrent] = useState(first)
  const [error, setError] = useState<string>()
  const latest = useRef(first)
  // Each change starts from what the server answered to the one before.
  const saves = useRef<Promise<unknown>>(Promise.resolve())

  const show = useCallback((next: T) => {
    latest.current = next
    setCurrent(next)
  }, [])

  /** Tells whether the change was saved. */
  const send = (request: () => Promise<T>) => {
    const sent = saves.current.then(async () => {
      try {
        show(await request())
        setError(undefined)
        return true
      } catch (e) {
        setError(`Ce changement n'est pas enregistré. ${(e as Error).message}`)
        return false
      }
    })
    saves.current = sent
    return sent
  }

  return { current, latest, saves, error, setError, show, send }
}
