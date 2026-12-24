import { PencilSimple, Plus, Trash, UserPlus } from '@phosphor-icons/react'
import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { api } from '../../api'
import type { DictationAverage } from '../../api'
import { Averages, MistakeKinds } from '../../components/charts'
import { ConfirmDialog } from '../../components/dialogs'
import { Button, Empty, ErrorNote, Extra, Loading, PageHead } from '../../components/ui'
import { count } from '../../format'
import { useLoad } from '../../useLoad'
import { AssignmentForm } from '../AssignmentForm'
import { ClassroomForm } from '../ClassroomForm'
import { AddStudents } from './AddStudents'
import { StudentResults } from './StudentResults'

/** What the approved scores say about the class, then pupil by pupil. */
export function ClassroomPage() {
  const id = Number(useParams().id)
  const navigate = useNavigate()
  const { data, error, reload } = useLoad(async () => {
    const [dashboard, session] = await Promise.all([api.classDashboard(id), api.session()])
    return { ...dashboard, session }
  }, String(id))
  const [open, setOpen] = useState<'add' | 'edit' | 'delete' | 'assignment' | 'example'>()
  const close = () => setOpen(undefined)
  if (!data) return error ? <><ErrorNote>{error}</ErrorNote><p className="mt-4"><Link className="font-semibold underline underline-offset-4" to="/classes">Voir les classes</Link></p></> : <Loading />

  const { classroom, students, dictations, mistakes, gradedDictations, session } = data
  const isEmpty = students.length === 0
  const add = <Button tone={isEmpty ? 'primary' : 'plain'} onClick={() => setOpen('add')}><UserPlus size={20} aria-hidden /><span className={isEmpty ? '' : 'max-sm:sr-only'}>Ajouter des élèves</span></Button>
  const summary = [
    ...(classroom.teacherId === session?.id ? [] : [classroom.teacherName]), count(students.length, 'élève'),
    ...(gradedDictations > 0 ? [count(gradedDictations, 'dictée corrigée', 'dictées corrigées')] : []),
  ]
  return (
    <>
      <PageHead title={classroom.name} note={summary.join(', ')}>
        {classroom.isExample && <Button tone="danger" onClick={() => setOpen('example')}><Trash size={20} aria-hidden />Supprimer l’exemple</Button>}
        {!classroom.isExample && <Button onClick={() => setOpen('edit')}><PencilSimple size={20} aria-hidden /><Extra>Modifier</Extra></Button>}
        {!classroom.isExample && !isEmpty && add}
        {!classroom.isExample && !isEmpty && <Button tone="primary" onClick={() => setOpen('assignment')}><Plus size={20} aria-hidden />Préparer un devoir</Button>}
      </PageHead>
      <ErrorNote>{error}</ErrorNote>
      {dictations.length > 0 && (
        <div className="mb-10 grid gap-x-12 gap-y-8 md:grid-cols-2">
          <section><h2 className="mb-1 text-xl">Moyenne de la classe, sur 20</h2><Averages averages={dictations} /><Unfinished dictation={dictations.at(-1)!} /></section>
          <section>
            <h2 className="mb-5 text-xl">Erreurs les plus fréquentes</h2>
            {mistakes.length > 0 ? <MistakeKinds mistakes={mistakes} /> : <p>Aucune erreur classée.</p>}
            <p className="mt-3 text-sm text-pencil">{dictations.length > 1 ? `Sur les ${dictations.length} dernières dictées` : 'Sur la dernière dictée'}</p>
          </section>
        </div>
      )}
      {isEmpty
        ? <Empty title="Cette classe n’a pas encore d’élèves" action={add}>Collez la liste de la classe : tous les élèves sont ajoutés en une fois.</Empty>
        : <StudentResults students={students} hasResults={dictations.length > 0} onChanged={reload} />}
      {open === 'add' && <AddStudents classroomId={id} onSaved={reload} onClose={close} />}
      {open === 'assignment' && <AssignmentForm classrooms={[classroom]} onSaved={assignmentId => navigate(`/devoirs/${assignmentId}`)} onClose={close} />}
      {open === 'edit' && <ClassroomForm classroom={classroom} isHead={session?.isHead ?? false} onSaved={reload} onDelete={() => setOpen('delete')} onClose={close} />}
      {open === 'example' && (
        <ConfirmDialog title="Supprimer l’exemple ?" confirm="Supprimer l’exemple" onClose={close}
          onConfirm={async () => { await api.deleteExample(); await navigate('/classes') }}>
          La classe, ses trois élèves inventés et leurs copies disparaissent. Vous pourrez retrouver l’exemple depuis le parcours.
        </ConfirmDialog>
      )}
      {open === 'delete' && (
        <ConfirmDialog title={`Supprimer ${classroom.name} ?`} confirm="Supprimer la classe" onClose={close}
          onConfirm={async () => { await api.deleteClassroom(id); await navigate('/classes') }}>
          Seule une classe sans élève ni devoir peut être supprimée.
        </ConfirmDialog>
      )}
    </>
  )
}

/** While copies are still to be graded, the last average is not the one of the whole class yet. */
function Unfinished({ dictation: { assignmentId, copies, received } }: { dictation: DictationAverage }) {
  if (copies >= received) return null
  return (
    <p className="text-sm text-pencil">
      Dernière moyenne provisoire : {count(copies, 'note')} sur {received}. <Link to={`/devoirs/${assignmentId}`} className="inline-block py-2 font-semibold text-ink underline underline-offset-4">Voir la dictée</Link>
    </p>
  )
}
