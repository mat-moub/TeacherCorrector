import { PencilSimple } from '@phosphor-icons/react'
import { useState } from 'react'
import type { StudentResult } from '../../api'
import { shortLabel } from '../../components/categories'
import { IconButton } from '../../components/ui'
import { formatScore, fullName } from '../../format'
import { StudentForm } from './StudentForm'

const sorts = { name: 'Nom', average: 'Moyenne', latest: 'Dernière note' }
type Sort = keyof typeof sorts

/** The best first, and those without a score last. The names keep the order of the server. */
const sorted = (students: StudentResult[], sort: Sort) =>
  sort === 'name' ? students : students.toSorted((a, b) => (b[sort] ?? -1) - (a[sort] ?? -1))

/** The pupils of the class, with their results once a score is approved. */
export function StudentResults({ students, hasResults, onChanged }: { students: StudentResult[]; hasResults: boolean; onChanged: () => Promise<void> }) {
  const [sort, setSort] = useState<Sort>('name')
  const [editing, setEditing] = useState<StudentResult>()
  return (
    <section>
      <div className="mb-2 flex min-h-11 flex-wrap items-center justify-between gap-x-3">
        <h2 className="text-xl">Élèves</h2>
        {hasResults && (
          <label className="flex items-center gap-2 text-sm text-pencil">
            Trier par
            <select className="min-h-11 rounded-md border border-pencil/60 bg-paper px-2 text-ink" value={sort} onChange={e => setSort(e.target.value as Sort)}>
              {Object.entries(sorts).map(([key, label]) => <option key={key} value={key}>{label}</option>)}
            </select>
          </label>
        )}
      </div>
      <table className="w-full border-t border-violet text-left">
        <thead className={hasResults ? '' : 'sr-only'}>
          <tr className="border-b border-rule align-bottom text-sm text-pencil">
            <th scope="col" className="py-2 font-normal">Élève</th>
            {hasResults && (
              <>
                <th scope="col" className="w-16 py-2 text-right font-normal sm:w-28">Dernière note</th>
                <th scope="col" className="w-20 py-2 pl-2 text-right font-normal sm:w-28">Moyenne</th>
                <th scope="col" className="w-56 py-2 pl-12 font-normal max-sm:hidden">Erreur la plus fréquente</th>
              </>
            )}
            <th scope="col" className="w-11"><span className="sr-only">Modifier</span></th>
          </tr>
        </thead>
        <tbody>
          {sorted(students, sort).map(s => (
            <tr key={s.id} className="border-b border-rule">
              <th scope="row" className="py-2 pr-2 font-normal">
                <span className="font-school text-lg break-words"><b>{s.lastName}</b> {s.firstName}</span>
                {/* The column of the mistake has no room on a phone. */}
                {s.frequentMistake && <span className="block text-sm text-pencil sm:hidden">{shortLabel(s.frequentMistake)}</span>}
              </th>
              {hasResults && (
                <>
                  <td className="py-2 text-right tabular-nums">{s.latest === null ? <span className="text-sm text-pencil">Pas de note</span> : formatScore(s.latest)}</td>
                  <td className="py-2 text-right font-semibold tabular-nums">{s.average !== null && formatScore(s.average)}</td>
                  <td className="py-2 pl-12 max-sm:hidden">{s.frequentMistake && shortLabel(s.frequentMistake)}</td>
                </>
              )}
              <td className="py-1"><IconButton label={`Modifier ${fullName(s)}`} onClick={() => setEditing(s)}><PencilSimple size={20} aria-hidden /></IconButton></td>
            </tr>
          ))}
        </tbody>
      </table>
      {!hasResults && <p className="mt-4 text-pencil">Les moyennes et les erreurs fréquentes apparaîtront ici avec la première note validée.</p>}
      {editing && <StudentForm student={editing} onSaved={onChanged} onClose={() => setEditing(undefined)} />}
    </section>
  )
}
