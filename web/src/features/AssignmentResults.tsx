import { useState } from 'react'
import type { Assignment, AssignmentResults as Results } from '../api'
import { MistakeKinds } from '../components/charts'
import { formatScore } from '../format'
import { ApprovedScores } from './ApprovedScores'

/** More would push the copies, which are the work to do, off the screen of a phone. */
const MAIN_KINDS = 3

/** What the scores approved so far say about an assignment. It fills up as the teacher approves them. */
export function AssignmentResults({ assignment, results }: { assignment: Assignment; results: Results }) {
  const [showsAll, setShowsAll] = useState(false)
  const { average, copies, mistakes } = results
  return (
    <section aria-labelledby="resultats" className="mb-8 rounded-lg border border-rule p-4 sm:p-5">
      <h2 id="resultats" className="text-xl">Résultats de la classe</h2>
      <div className="mt-3 grid gap-x-12 gap-y-5 md:grid-cols-2">
        <div className="grid content-start gap-2">
          <p>
            <span className="block text-sm text-pencil">{copies < assignment.received ? 'Moyenne provisoire' : 'Moyenne'}</span>
            <b className="font-school text-3xl whitespace-nowrap">{formatScore(average)} / {assignment.maxScore}</b>
          </p>
          <ApprovedScores approved={copies} received={assignment.received} />
        </div>
        {assignment.kind === 'Dictation' && <div>
          <h3 className="mb-3">Erreurs les plus fréquentes</h3>
          {mistakes.length > 0 ? <MistakeKinds mistakes={showsAll ? mistakes : mistakes.slice(0, MAIN_KINDS)} /> : <p>Aucune erreur classée.</p>}
          {mistakes.length > MAIN_KINDS && (
            <button type="button" aria-expanded={showsAll} onClick={() => setShowsAll(!showsAll)} className="mt-1 -mb-2 min-h-11 font-semibold underline underline-offset-4">
              {showsAll ? 'Voir moins' : `Voir les ${mistakes.length} types d’erreurs`}
            </button>
          )}
        </div>}
      </div>
    </section>
  )
}
