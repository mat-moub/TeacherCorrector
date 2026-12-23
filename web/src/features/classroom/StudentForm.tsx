import { Trash } from '@phosphor-icons/react'
import { useState } from 'react'
import { api } from '../../api'
import type { StudentInput } from '../../api'
import { ConfirmDialog, FormDialog } from '../../components/dialogs'
import { Field } from '../../components/fields'
import { Button } from '../../components/ui'
import { fullName } from '../../format'

/** Changes the name of a pupil, or deletes them with their copies. */
export function StudentForm({ student, onSaved, onClose }: { student: StudentInput & { id: number }; onSaved: () => Promise<void>; onClose: () => void }) {
  const [firstName, setFirstName] = useState(student.firstName)
  const [lastName, setLastName] = useState(student.lastName)
  const [deleting, setDeleting] = useState(false)
  if (deleting) {
    return (
      <ConfirmDialog title={`Supprimer ${fullName(student)} ?`} confirm="Supprimer l’élève" onClose={onClose}
        onConfirm={async () => { await api.deleteStudent(student.id); await onSaved() }}>
        Toutes ses copies seront supprimées avec leurs photos. Cette suppression est définitive.
      </ConfirmDialog>
    )
  }
  return (
    <FormDialog title="Modifier l’élève" save="Enregistrer" onClose={onClose}
      onSave={async () => { await api.updateStudent(student.id, { firstName, lastName }); await onSaved() }}>
      <Field label="Prénom" required maxLength={100} value={firstName} onChange={e => setFirstName(e.target.value)} />
      <Field label="Nom" required maxLength={100} value={lastName} onChange={e => setLastName(e.target.value)} />
      <Button tone="danger" className="justify-self-start" onClick={() => setDeleting(true)}><Trash size={20} aria-hidden />Supprimer l’élève</Button>
    </FormDialog>
  )
}
