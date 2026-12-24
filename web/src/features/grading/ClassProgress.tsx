import type { AssignmentDetail } from '../../api'
import { formatScore } from '../../format'
import { ApprovedScores } from '../ApprovedScores'

/** Where the class stands, from one copy to the next. In one line: the room is for the copy. */
export function ClassProgress({ detail: { assignment, results } }: { detail: AssignmentDetail }) {
  return (
    <section aria-label="Résultats de la classe" className="mb-3 lg:mb-6 lg:w-1/2 lg:pr-4">
      <ApprovedScores approved={results?.copies ?? 0} received={assignment.received}>
        {results && <p className="text-sm whitespace-nowrap text-pencil">Moyenne <b className="font-school text-base text-ink">{formatScore(results.average)} / {assignment.maxScore}</b></p>}
      </ApprovedScores>
    </section>
  )
}
