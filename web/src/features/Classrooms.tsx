import { Plus } from '@phosphor-icons/react'
import { useState } from 'react'
import { Link } from 'react-router'
import { api } from '../api'
import type { Session } from '../api'
import { Button, Empty, ErrorNote, Loading, PageHead } from '../components/ui'
import { count } from '../format'
import { useLoad } from '../useLoad'
import { ClassroomForm } from './ClassroomForm'

export function Classrooms({ session }: { session: Session }) {
  const { data, error, reload } = useLoad(api.classrooms)
  const [adding, setAdding] = useState(false)
  const add = <Button tone="primary" onClick={() => setAdding(true)}><Plus size={20} aria-hidden />Créer une classe</Button>
  return (
    <>
      <PageHead title="Classes et élèves">{data && data.length > 0 && add}</PageHead>
      <ErrorNote>{error}</ErrorNote>
      {!data && !error && <Loading />}
      {data?.length === 0 && <Empty title="Aucune classe pour l'instant" action={add}>Créez votre classe, puis ajoutez ses élèves en collant la liste de noms.</Empty>}
      {data && data.length > 0 && (
        <ul className="border-t border-violet">
          {data.map(c => (
            <li key={c.id} className="border-b border-rule">
              <Link to={`/classes/${c.id}`} className="flex flex-wrap items-center gap-x-6 gap-y-1 px-2 py-4 hover:bg-blotter">
                <span className="min-w-40 flex-1"><span className="font-school text-lg font-bold">{c.name}</span>{c.isExample && <span className="block text-sm text-pencil">Élèves inventés, pour essayer</span>}</span>
                <span className="w-12">{c.level}</span>
                {session.isHead && <span className="text-pencil">{c.teacherName}</span>}
                <span className="text-pencil">{count(c.students, 'élève')}, {count(c.assignments, 'devoir')}</span>
              </Link>
            </li>
          ))}
        </ul>
      )}
      {adding && <ClassroomForm isHead={session.isHead} onSaved={reload} onClose={() => setAdding(false)} />}
    </>
  )
}
