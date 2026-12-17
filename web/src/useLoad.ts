import { useCallback, useEffect, useRef, useState } from 'react'

const REFRESH_MS = 5000

/** Refreshes the screen regularly while the server is still working on what it shows. */
export function useRefresh(active: boolean, reload: () => Promise<void>) {
  useEffect(() => {
    if (!active) return
    const timer = setInterval(() => void reload(), REFRESH_MS)
    return () => clearInterval(timer)
  }, [active, reload])
}

/** Loads data for a screen. `key` names what is loaded: a new key loads again; `reload` refreshes without emptying the screen. */
export function useLoad<T>(load: () => Promise<T>, key = '') {
  const [state, setState] = useState<{ key: string; data?: T; error?: string }>({ key })
  const latest = useRef(load)
  const current = useRef(0)
  useEffect(() => { latest.current = load })

  const reload = useCallback(async () => {
    const call = ++current.current
    try {
      const data = await latest.current()
      if (call === current.current) setState({ key, data })
    } catch (e) {
      if (call === current.current) setState(s => ({ key, data: s.key === key ? s.data : undefined, error: (e as Error).message }))
    }
  }, [key])

  useEffect(() => {
    const calls = current
    void reload()
    // An answer that arrives after the screen moved on is ignored.
    return () => { calls.current++ }
  }, [reload])

  return { data: state.key === key ? state.data : undefined, error: state.key === key ? state.error : undefined, reload }
}
