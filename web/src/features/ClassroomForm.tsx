import { useState } from 'react'
import { api, levels } from '../api'
import type { Classroom, Level } from '../api'
import { FormDialog } from '../components/dialogs'
import { Field, Select } from '../components/fields'
import { useLoad } from '../useLoad'

/** The head of a school also chooses which of its teachers has the class. */
export function ClassroomForm({ classroom, isHead, onSaved, onClose }:
  { classroom?: Classroom; isHead: boolean; onSaved: () => Promise<void>; onClose: () => void }) {
  const [name, setName] = useState(classroom?.name ?? '')
  const [level, setLevel] = useState<Level>(classroom?.level ?? 'CP')
  const [teacherId, setTeacherId] = useState(classroom?.teacherId ?? '')
  const { data: teachers } = useLoad(() => isHead ? api.schoolTeachers() : Promise.resolve([]))
  return (
    <FormDialog title={classroom ? 'Modifier la classe' : 'Créer une classe'} save={classroom ? 'Enregistrer' : 'Créer la classe'} onClose={onClose}
      onSave={async () => { await api.saveClassroom({ name, level, teacherId: teacherId || undefined }, classroom?.id); await onSaved() }}>
      <Field label="Nom de la classe" placeholder="CE2 de la salle 4" required maxLength={100} value={name} onChange={e => setName(e.target.value)} />
      <Select label="Niveau" value={level} onChange={e => setLevel(e.target.value as Level)}>{levels.map(l => <option key={l}>{l}</option>)}</Select>
      {isHead && (
        <Select label="Enseignant" required value={teacherId} onChange={e => setTeacherId(e.target.value)}>
          <option value="" disabled>Choisir un enseignant</option>
          {teachers?.map(t => <option key={t.id} value={t.id}>{t.firstName} {t.lastName}</option>)}
        </Select>
      )}
    </FormDialog>
  )
}
