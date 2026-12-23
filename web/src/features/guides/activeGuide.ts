import { useSyncExternalStore } from 'react'
import type { GuideName } from '../../api'

const KEY = 'teachercorrector:guide'
const listeners = new Set<() => void>()
const read = () => sessionStorage.getItem(KEY) as GuideName | null
const listen = (listener: () => void) => { listeners.add(listener); return () => { listeners.delete(listener) } }

/** The guide being followed goes along on the other screens, until the teacher leaves it or closes the tab. */
export function followGuide(guide: GuideName | null) {
  if (guide === read()) return
  if (guide) sessionStorage.setItem(KEY, guide)
  else sessionStorage.removeItem(KEY)
  listeners.forEach(listener => listener())
}

export const useActiveGuide = () => useSyncExternalStore(listen, read)
