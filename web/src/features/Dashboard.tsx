import { Camera, CheckCircle, Circle } from '@phosphor-icons/react'
import { Link } from 'react-router'
import { api, kindLabels } from '../api'
import type { Assignment, Session } from '../api'
import { buttonClass } from '../components/buttonClass'
import { ErrorNote, Extra, Loading, PageHead, Received } from '../components/ui'
import { count, formatDay } from '../format'
import { useLoad } from '../useLoad'
import { CreditMeter } from './CreditMeter'

export function Dashboard({ session }: { session: Session }) {
  const { data, error } = useLoad(async () => {
    const [classrooms, assignments, teachers] = await Promise.all([
      api.classrooms(), api.assignments(), session.isHead ? api.schoolTeachers() : Promise.resolve([]),
    ])
    return { classrooms, assignments, teachers }
  })
  if (!data) return error ? <ErrorNote>{error}</ErrorNote> : <Loading />

  const students = data.classrooms.reduce((sum, c) => sum + c.students, 0)
  const waiting = data.assignments.filter(a => a.received < a.students)
  const complete = data.assignments.filter(a => a.students > 0 && a.received >= a.students)
  const colleagues = data.teachers.filter(t => t.id !== session.id).length
  const steps = [
    ...(session.isHead ? [{
      done: colleagues > 0, to: '/enseignants', text: session.isAdministrator ? 'Créer les comptes des enseignants' : 'Donner le code de l’école aux enseignants',
    }] : []),
    { done: data.classrooms.length > 0, to: '/classes', text: 'Créer une classe' },
    { done: students > 0, to: data.classrooms.length === 1 ? `/classes/${data.classrooms[0].id}` : '/classes', text: 'Ajouter les élèves de la classe' },
    { done: data.assignments.length > 0, to: '/devoirs', text: 'Préparer un devoir' },
    { done: data.assignments.some(a => a.received > 0), to: '/envoi', text: 'Envoyer les premières copies' },
  ]
  const summary = [
    count(data.classrooms.length, 'classe'), count(students, 'élève'), count(data.assignments.length, 'devoir'),
    ...(colleagues > 0 ? [count(colleagues, 'enseignant')] : []),
  ]
  return (
    <>
      <PageHead title={`Bonjour ${session.isAdministrator ? '' : session.firstName}`.trim()} note={data.classrooms.length > 0 && `${summary.slice(0, -1).join(', ')} et ${summary.at(-1)}.`} />
      <ErrorNote>{error}</ErrorNote>
      {steps.some(s => !s.done) && (
        <section className="mb-10 rounded-lg bg-blotter p-6">
          <h2 className="text-xl">Pour bien démarrer</h2>
          <ol className="mt-3">
            {steps.map(s => (
              <li key={s.text} className="flex min-h-11 items-center gap-3">
                {s.done
                  ? <><CheckCircle size={24} weight="fill" className="shrink-0 text-done" aria-label="Fait :" /><span className="text-pencil">{s.text}</span></>
                  : <><Circle size={24} className="shrink-0 text-pencil" aria-hidden /><Link className="py-2 font-semibold underline underline-offset-4" to={s.to}>{s.text}</Link></>}
              </li>
            ))}
          </ol>
        </section>
      )}
      {waiting.length > 0 && <Group title="Copies attendues" assignments={waiting} send />}
      {complete.length > 0 && <Group title="Copies toutes reçues" assignments={complete} />}
      <CreditMeter />
    </>
  )
}

function Group({ title, assignments, send = false }: { title: string; assignments: Assignment[]; send?: boolean }) {
  return (
    <section className="mb-10">
      <h2 className="mb-2 text-xl">{title}</h2>
      <ul className="border-t border-violet">
        {assignments.map(a => (
          <li key={a.id} className="flex flex-wrap items-center gap-x-6 gap-y-3 border-b border-rule py-4">
            <div className="min-w-52 flex-1">
              <Link to={`/devoirs/${a.id}`} className="font-school text-lg font-bold underline-offset-4 hover:underline">{a.title}</Link>
              <p className="text-pencil">{kindLabels[a.kind]}, {a.classroomName}, {formatDay(a.givenOn)}</p>
            </div>
            <Received received={a.received} students={a.students} />
            {send && <Link to={`/envoi?devoir=${a.id}`} className={buttonClass()}><Camera size={20} aria-hidden /><span>Envoyer <Extra>des copies</Extra></span></Link>}
          </li>
        ))}
      </ul>
    </section>
  )
}
