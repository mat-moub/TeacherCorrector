import { Trash } from '@phosphor-icons/react'
import { useState } from 'react'
import { api, levels } from '../api'
import type { Classroom, Level } from '../api'
import { FormDialog } from '../components/dialogs'
import { Field, Select } from '../components/fields'
import { Button } from '../components/ui'
import { useLoad } from '../useLoad'

/** `isHead`: the head of a school also chooses which of its teachers has the class. */
export function ClassroomForm({ classroom, isHead, onSaved, onDelete, onClose }:
  { classroom?: Classroom; isHead: boolean; onSaved: () => Promise<void>; onDelete?: () => void; onClose: () => void }) {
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
      {onDelete && <Button tone="danger" className="justify-self-start" onClick={onDelete}><Trash size={20} aria-hidden />Supprimer la classe</Button>}
    </FormDialog>
  )
}
