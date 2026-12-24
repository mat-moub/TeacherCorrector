import { ArrowRight } from '@phosphor-icons/react'
import type { ReactNode } from 'react'
import { Link } from 'react-router'
import { buttonClass } from '../../components/buttonClass'
import { Working } from '../../components/ui'

/** What the steps about the copies show, in a guide as in a trial. */
export const CopiesBeingRead = () => <p role="status" className="mt-4 font-semibold"><Working>Les copies sont en cours de lecture…</Working></p>

/** Goes to the copy that waits for this step. Without one, `studentId` null: to all the copies. */
export function NextCopy({ assignmentId, studentId, suffix = '', icon, action }:
  { assignmentId: number; studentId: number | null; suffix?: string; icon: ReactNode; action: string }) {
  return (
    <p className="mt-4">
      {studentId === null
        ? <Link to={`/devoirs/${assignmentId}`} className={buttonClass('primary')}>Voir les copies<ArrowRight size={20} aria-hidden /></Link>
        : <Link to={`/devoirs/${assignmentId}/copies/${studentId}${suffix}`} className={buttonClass('primary')}>{icon}{action}</Link>}
    </p>
  )
}
