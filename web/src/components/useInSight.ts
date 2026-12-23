import { useEffect, useRef } from 'react'

/** The photo above and the tools below hide a part of the text: a word is scrolled between them. */
export const inSightClass = 'scroll-mt-[calc(36dvh+2rem)] scroll-mb-64 lg:scroll-mt-16'

/** Brings a word into sight when it is selected. */
export function useInSight(selected: boolean) {
  const ref = useRef<HTMLButtonElement>(null)
  useEffect(() => { if (selected) ref.current?.scrollIntoView({ block: 'nearest' }) }, [selected])
  return ref
}
