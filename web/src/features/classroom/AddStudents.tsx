import { useState } from 'react'
import { api } from '../../api'
import { FormDialog } from '../../components/dialogs'
import { TextArea } from '../../components/fields'
import { count, parseStudents } from '../../format'

/** A whole class list, pasted in one go. */
export function AddStudents({ classroomId, onSaved, onClose }: { classroomId: number; onSaved: () => Promise<void>; onClose: () => void }) {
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
