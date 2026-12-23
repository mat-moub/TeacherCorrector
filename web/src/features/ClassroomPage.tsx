import { PencilSimple, Plus, Trash } from '@phosphor-icons/react'
import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { api } from '../api'
import type { Student } from '../api'
import { ConfirmDialog, FormDialog } from '../components/dialogs'
import { Field, TextArea } from '../components/fields'
import { Button, Empty, ErrorNote, Extra, IconButton, Loading, PageHead } from '../components/ui'
import { count, parseStudents } from '../format'
import { useLoad } from '../useLoad'
import { ClassroomForm } from './ClassroomForm'

export function ClassroomPage() {
  const id = Number(useParams().id)
  const navigate = useNavigate()
  const { data, error, reload } = useLoad(async () => {
    const [classrooms, students, session] = await Promise.all([api.classrooms(), api.students(id), api.session()])
    return { classroom: classrooms.find(c => c.id === id), students, isAdministrator: session?.isAdministrator ?? false }
  }, String(id))
  const [open, setOpen] = useState<'add' | 'edit' | 'delete'>()
  const [editing, setEditing] = useState<Student>()
  const [deleting, setDeleting] = useState<Student>()
  if (!data) return error ? <ErrorNote>{error}</ErrorNote> : <Loading />
  const { classroom, students } = data
  if (!classroom) return <Empty title="Cette classe n'existe plus" action={<Link className="font-semibold underline" to="/classes">Voir les classes</Link>}>Elle a peut-être été supprimée, ou confiée à un autre enseignant.</Empty>

  const add = <Button tone="primary" onClick={() => setOpen('add')}><Plus size={20} aria-hidden /><span>Ajouter <Extra>des élèves</Extra></span></Button>
  return (
    <>
      <PageHead title={classroom.name} note={`${classroom.level}, ${classroom.teacherName}, ${count(students.length, 'élève')}`}>
        <Button onClick={() => setOpen('edit')}><PencilSimple size={20} aria-hidden /><Extra>Modifier</Extra></Button>
        <Button tone="danger" onClick={() => setOpen('delete')}><Trash size={20} aria-hidden /><Extra>Supprimer</Extra></Button>
        {students.length > 0 && add}
      </PageHead>
      <ErrorNote>{error}</ErrorNote>
      {students.length === 0
        ? <Empty title="Cette classe n'a pas encore d'élèves" action={add}>Collez la liste de la classe : tous les élèves sont ajoutés en une fois.</Empty>
        : (
          <ul className="border-t border-violet sm:columns-2 sm:gap-10">
            {students.map(s => (
              <li key={s.id} className="flex break-inside-avoid items-center border-b border-rule py-1">
                <span className="min-w-0 flex-1 font-school text-lg break-words"><b>{s.lastName}</b> {s.firstName}</span>
                <IconButton label={`Modifier ${s.firstName} ${s.lastName}`} onClick={() => setEditing(s)}><PencilSimple size={20} aria-hidden /></IconButton>
                <IconButton label={`Supprimer ${s.firstName} ${s.lastName}`} onClick={() => setDeleting(s)}><Trash size={20} aria-hidden /></IconButton>
              </li>
            ))}
          </ul>
        )}
      {open === 'add' && <AddStudents classroomId={id} onSaved={reload} onClose={() => setOpen(undefined)} />}
      {open === 'edit' && <ClassroomForm classroom={classroom} isAdministrator={data.isAdministrator} onSaved={reload} onClose={() => setOpen(undefined)} />}
      {open === 'delete' && (
        <ConfirmDialog title={`Supprimer ${classroom.name} ?`} confirm="Supprimer la classe" onClose={() => setOpen(undefined)}
          onConfirm={async () => { await api.deleteClassroom(id); await navigate('/classes') }}>
          Seule une classe sans élève ni devoir peut être supprimée.
        </ConfirmDialog>
      )}
      {editing && <StudentForm student={editing} onSaved={reload} onClose={() => setEditing(undefined)} />}
      {deleting && (
        <ConfirmDialog title={`Supprimer ${deleting.firstName} ${deleting.lastName} ?`} confirm="Supprimer l'élève" onClose={() => setDeleting(undefined)}
          onConfirm={async () => { await api.deleteStudent(deleting.id); await reload() }}>
          Toutes ses copies seront supprimées avec leurs photos. Cette suppression est définitive.
        </ConfirmDialog>
      )}
    </>
  )
}

function StudentForm({ student, onSaved, onClose }: { student: Student; onSaved: () => Promise<void>; onClose: () => void }) {
  const [firstName, setFirstName] = useState(student.firstName)
  const [lastName, setLastName] = useState(student.lastName)
  return (
    <FormDialog title="Modifier l'élève" save="Enregistrer" onClose={onClose}
      onSave={async () => { await api.updateStudent(student.id, { firstName, lastName }); await onSaved() }}>
      <Field label="Prénom" required maxLength={100} value={firstName} onChange={e => setFirstName(e.target.value)} />
      <Field label="Nom" required maxLength={100} value={lastName} onChange={e => setLastName(e.target.value)} />
    </FormDialog>
  )
}

function AddStudents({ classroomId, onSaved, onClose }: { classroomId: number; onSaved: () => Promise<void>; onClose: () => void }) {
  const [text, setText] = useState('')
  const { students, rejected } = parseStudents(text)
  return (
    <FormDialog title="Ajouter des élèves" save={students.length ? `Ajouter ${count(students.length, 'élève')}` : 'Ajouter'} onClose={onClose}
      onSave={async () => {
        if (!students.length) throw new Error('Écrivez au moins un prénom et un nom.')
        if (rejected.length) throw new Error(`Il manque un nom ou un prénom sur ${count(rejected.length, 'ligne')} : ${rejected.join(', ')}.`)
        await api.addStudents(classroomId, students)
        await onSaved()
      }}>
      <TextArea label="Un élève par ligne" hint="Écrivez « Prénom Nom », ou collez deux colonnes « Nom » et « Prénom » depuis un tableur."
        placeholder={'Léa Martin\nAdam Petit'} rows={8} value={text} onChange={e => setText(e.target.value)} />
      {students.length > 0 && (
        <p className="text-sm text-pencil">Premier élève lu : prénom <b className="text-ink">{students[0].firstName}</b>, nom <b className="text-ink">{students[0].lastName}</b>.</p>
      )}
    </FormDialog>
  )
}
