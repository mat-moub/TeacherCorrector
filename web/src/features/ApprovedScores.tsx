import type { ReactNode } from 'react'
import { ShareBar } from '../components/ui'
import { count } from '../format'

/** How far the grading of an assignment is, in words and as a bar. `children` sits at the end of the words. */
export function ApprovedScores({ approved, received, children }: { approved: number; received: number; children?: ReactNode }) {
  return (
    <div>
      <div className="flex flex-wrap items-baseline justify-between gap-x-3">
        <p className={`text-sm font-semibold ${approved >= received ? 'text-done' : ''}`}>{count(approved, 'note validée', 'notes validées')} sur {received}</p>
        {children}
      </div>
      <ShareBar done={approved} total={received} />
    </div>
  )
}
