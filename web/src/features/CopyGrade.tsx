import { Check, PencilSimple, SealCheck } from '@phosphor-icons/react'
import { Link } from 'react-router'
import type { Assignment, Copy } from '../api'
import { buttonClass } from '../components/buttonClass'
import { formatScore, fullName } from '../format'
import { isReadyToGrade } from './nextCopy'

/** The approved score of a copy, or the way to grade it. */
export function CopyGrade({ assignment, copy }: { assignment: Assignment; copy: Copy }) {
  if (!isReadyToGrade(assignment.kind)(copy)) return null
  const grading = `/devoirs/${assignment.id}/copies/${copy.studentId}/correction`
  const name = fullName(copy)
  const score = copy.score && `${formatScore(copy.score.value)} / ${assignment.maxScore}`
  if (copy.score?.isApproved) return <Link to={grading} className="inline-flex min-h-11 items-center gap-1.5 font-school text-lg font-bold text-done underline" aria-label={`Revoir la note validée de ${name}, ${score}`}><SealCheck size={22} aria-hidden />{score}</Link>
  return score === null
    ? <Link to={grading} className={buttonClass()} aria-label={`Corriger la copie de ${name}`}><PencilSimple size={20} aria-hidden />Corriger</Link>
    : <Link to={grading} className={buttonClass()} aria-label={`Valider la note de ${name}, ${score} proposé`}><Check size={20} aria-hidden />Valider {score}</Link>
}
