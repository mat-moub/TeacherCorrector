import { MapPin, Plus } from '@phosphor-icons/react'
import { Link } from 'react-router'
import { api } from '../../api'
import type { Home as HomeData, Session } from '../../api'
import { buttonClass } from '../../components/buttonClass'
import { ErrorNote, Loading } from '../../components/ui'
import { count } from '../../format'
import { useLoad, useRefresh } from '../../useLoad'
import { CreditLine } from '../CreditMeter'
import { ClassroomCards } from './ClassroomCards'
import { DayHeader } from './DayHeader'
import { Tasks } from './Tasks'

/** What is waiting for the teacher comes first, then the classes. */
export function Home({ session }: { session: Session }) {
  const { data, error, reload } = useLoad(async () => {
    const [home, teachers] = await Promise.all([api.home(), session.isHead ? api.schoolTeachers() : Promise.resolve([])])
    return { home, hasTeachers: teachers.some(t => t.id !== session.id) }
  })
  useRefresh((data?.home.copiesBeingRead ?? 0) > 0, reload)
  if (!data) return error ? <ErrorNote>{error}</ErrorNote> : <Loading />
  const { home, hasTeachers } = data
  const mine = home.classrooms.filter(c => c.isMine)
  return (
    <>
      <DayHeader title={`Bonjour ${session.isAdministrator ? '' : session.firstName}`.trim()} />
      <ErrorNote>{error}</ErrorNote>
      <section className="mb-10">
        <h2 className="mb-3 text-2xl">À faire</h2>
        {home.tasks.length > 0 ? <Tasks tasks={home.tasks} /> : <NothingToDo home={home} />}
        {home.copiesBeingRead > 0 && <p className="mt-3 text-pencil">{count(home.copiesBeingRead, 'copie')} en cours de lecture…</p>}
      </section>
      {session.isHead && !hasTeachers && (
        <section className="mb-10 flex flex-wrap items-center gap-x-6 gap-y-3 rounded-lg bg-blotter px-5 py-4">
          <MapPin size={24} aria-hidden className="shrink-0 text-pencil max-sm:hidden" />
          <p className="min-w-60 flex-1"><b>Personne n’a encore rejoint votre école.</b> <span className="text-pencil">Donnez son code aux enseignants : ils s’y rattachent depuis leur compte.</span></p>
          <Link to="/enseignants" className={buttonClass()}>Voir le code</Link>
        </section>
      )}
      <ClassroomCards title="Mes classes" classrooms={mine} />
      <ClassroomCards title="Classes de l’école" classrooms={home.classrooms.filter(c => !c.isMine)} showsTeacher />
      <CreditLine />
    </>
  )
}

/** Nothing waits: says what comes next. */
function NothingToDo({ home }: { home: HomeData }) {
  const mine = home.classrooms.filter(c => c.isMine)
  const empty = mine.find(c => c.students === 0)
  const [text, to, action] = mine.length === 0
    ? ['Vous n’avez pas encore de classe.', '/classes', 'Créer une classe']
    : empty && !home.hasCopies
      ? [`Il manque les élèves de la classe ${empty.name}.`, `/classes/${empty.id}`, 'Ajouter les élèves']
      : [home.hasCopies ? 'Aucune copie ne vous attend.' : 'Vos classes sont prêtes.', '/devoirs', 'Préparer un devoir']
  return (
    <div className="flex flex-wrap items-center gap-x-6 gap-y-3 border-y border-t-violet border-b-rule py-4">
      <p className="min-w-52 flex-1 text-lg">{text}</p>
      <Link to={to} className={buttonClass(home.hasCopies ? 'plain' : 'primary')}><Plus size={20} aria-hidden />{action}</Link>
    </div>
  )
}
