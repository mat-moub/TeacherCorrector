import { Link } from 'react-router'
import type { ClassroomSummary } from '../../api'
import { AverageTrend } from '../../components/charts'
import { count } from '../../format'

/** Each class with where it is going: the averages of its last dictations. */
export function ClassroomCards({ title, classrooms, showsTeacher = false }: { title: string; classrooms: ClassroomSummary[]; showsTeacher?: boolean }) {
  if (classrooms.length === 0) return null
  return (
    <section className="mb-10">
      <div className="mb-1 flex flex-wrap items-center justify-between gap-x-4">
        <h2 className="text-2xl">{title}</h2>
        <Link to="/classes" className="inline-flex min-h-11 items-center font-semibold underline underline-offset-4">Toutes les classes</Link>
      </div>
      <ul className="grid gap-5 sm:grid-cols-2">
        {classrooms.map(c => (
          <li key={c.id} className="flex flex-wrap items-end justify-between gap-4 rounded-lg border border-rule p-5">
            <div className="min-w-24 flex-1 self-stretch">
              <Link to={`/classes/${c.id}`} className="font-school text-xl font-bold break-words underline-offset-4 hover:underline">{c.name}</Link>
              {showsTeacher && <p>{c.teacherName}</p>}
              <p className="text-pencil">{count(c.students, 'élève')}</p>
              {c.averages.length > 0 && <p className="mt-5 text-sm text-pencil">Moyenne de la classe<br /><span className="text-ink">{c.averages.at(-1)!.title}</span></p>}
            </div>
            {c.averages.length > 0
              ? <div className="w-38"><AverageTrend averages={c.averages} /><p className="pt-1.5 text-center text-xs text-pencil">{c.averages.length > 1 ? `${c.averages.length} dernières dictées, sur 20` : 'Dernière dictée, sur 20'}</p></div>
              : <p className="w-full text-sm text-pencil">La moyenne apparaîtra avec la première note validée.</p>}
          </li>
        ))}
      </ul>
    </section>
  )
}
