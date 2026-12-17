import { Link } from 'react-router'
import type { Assignment, Copy } from '../api'
import { buttonClass } from '../components/buttonClass'
import { formatScore } from '../format'

/** The approved score of a checked copy, or the way to grade it. */
export function CopyGrade({ assignment, copy }: { assignment: Assignment; copy: Copy }) {
  if (copy.reading !== 'Checked') return null
  const grading = `/devoirs/${assignment.id}/copies/${copy.studentId}/correction`
  const name = `${copy.firstName} ${copy.lastName}`
  const score = copy.score && `${formatScore(copy.score.value)} / ${assignment.maxScore}`
  if (copy.score?.isApproved) return <Link to={grading} className="inline-flex min-h-11 items-center font-school text-lg font-bold text-done underline" aria-label={`Revoir la note validée de ${name}, ${score}`}>{score}</Link>
  return score === null
    ? <Link to={grading} className={buttonClass()} aria-label={`Corriger la copie de ${name}`}>Corriger</Link>
    : <Link to={grading} className={buttonClass()} aria-label={`Valider la note de ${name}, ${score} proposé`}>Valider {score}</Link>
}
