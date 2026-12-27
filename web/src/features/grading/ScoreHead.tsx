import { HourglassMedium, SealCheck } from '@phosphor-icons/react'
import type { ReactNode } from 'react'
import { formatScore } from '../../format'

interface Props {
  grading: { score: number; maxScore: number; isApproved: boolean }
  /** Shown beside the score. */
  aside?: ReactNode
  /** What the score rests on. */
  children: ReactNode
}

/** The score of a copy, and whether the teacher made it final. */
export function ScoreHead({ grading: { score, maxScore, isApproved }, aside, children }: Props) {
  return (
    <div className="mb-4 border-b border-violet pb-3">
      <div className="flex flex-wrap items-center justify-between gap-x-4">
        <p aria-live="polite"><b className="font-school text-3xl">{formatScore(score)} / {maxScore}</b>{aside}</p>
        <p className={`flex items-center gap-1.5 font-semibold ${isApproved ? 'text-done' : 'text-pencil'}`}>{isApproved ? <><SealCheck size={22} aria-hidden />Note validée</> : <><HourglassMedium size={20} aria-hidden />À valider</>}</p>
      </div>
      {children}
    </div>
  )
}
