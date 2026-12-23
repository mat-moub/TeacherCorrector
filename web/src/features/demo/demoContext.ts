import { createContext, useContext } from 'react'
import type { Demo } from '../../api'

export interface OpenDemo extends Demo { reload: () => Promise<void> }

export const DemoContext = createContext<OpenDemo | null>(null)

/** The trial under way, or null for a teacher: the screens they share hide what a trial cannot do. */
export const useDemo = () => useContext(DemoContext)
