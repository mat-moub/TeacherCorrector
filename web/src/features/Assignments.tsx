import { Plus } from '@phosphor-icons/react'
import { useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { api, kindLabels } from '../api'
import { buttonClass } from '../components/buttonClass'
import { Button, Empty, ErrorNote, Loading, PageHead, Received } from '../components/ui'
import { formatDay } from '../format'
import { useLoad } from '../useLoad'
import { AssignmentForm } from './AssignmentForm'

export function Assignments() {
  const navigate = useNavigate()
  const { data, error } = useLoad(async () => {
    const [assignments, classrooms] = await Promise.all([api.assignments(), api.classrooms()])
    return { assignments, classrooms: classrooms.filter(c => !c.isExample) }
  })
  const [adding, setAdding] = useState(false)
  if (!data) return error ? <ErrorNote>{error}</ErrorNote> : <Loading />
  const add = <Button tone="primary" onClick={() => setAdding(true)}><Plus size={20} aria-hidden />Préparer un devoir</Button>
  return (
    <>
      <PageHead title="Devoirs">{data.assignments.length > 0 && data.classrooms.length > 0 && add}</PageHead>
      <ErrorNote>{error}</ErrorNote>
      {data.assignments.length === 0 && (data.classrooms.length === 0
        ? <Empty title="Commencez par une classe" action={<Link to="/classes" className={buttonClass('primary')}>Créer une classe</Link>}>Un devoir est donné à une classe. Créez-la d'abord, avec ses élèves.</Empty>
        : <Empty title="Aucun devoir pour l'instant" action={add}>Préparez une dictée ou un devoir de maths, puis envoyez les copies des élèves.</Empty>)}
      {data.assignments.length > 0 && (
        <ul className="border-t border-violet">
          {data.assignments.map(a => (
            <li key={a.id} className="border-b border-rule">
              <Link to={`/devoirs/${a.id}`} className="flex flex-wrap items-center gap-x-6 gap-y-3 px-2 py-4 hover:bg-blotter">
                <span className="min-w-52 flex-1">
                  <span className="block font-school text-lg font-bold">{a.title}</span>
                  <span className="text-pencil">{kindLabels[a.kind]}, {a.classroomName}, {formatDay(a.givenOn)}</span>
                </span>
                <Received received={a.received} students={a.students} />
              </Link>
            </li>
          ))}
        </ul>
      )}
      {adding && <AssignmentForm classrooms={data.classrooms} onSaved={id => navigate(`/devoirs/${id}`)} onClose={() => setAdding(false)} />}
    </>
  )
}
