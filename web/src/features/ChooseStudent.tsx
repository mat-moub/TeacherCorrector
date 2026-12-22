import { useState } from 'react'
import { api } from '../api'
import type { Copy, StudentInput } from '../api'
import { FormDialog } from '../components/dialogs'
import { Field, Select } from '../components/fields'

const newStudent = 'new'

/** Says whose copy it is: a pupil of the class who has none yet, or a new one. */
export function ChooseStudent({ copyId, copies, suggestedId, read, onChosen, onClose }: {
  copyId: number; copies: Copy[]; suggestedId?: number | null; read?: StudentInput
  onChosen: (studentId: number) => Promise<void> | void; onClose: () => void
}) {
  const free = copies.filter(c => c.pageIds.length === 0)
  // Never a new pupil by default: the one whose name was read may already be in the class.
  const [choice, setChoice] = useState(String(suggestedId ?? ''))
  const [name, setName] = useState<StudentInput>(read ?? { firstName: '', lastName: '' })
  return (
    <FormDialog title="À qui est cette copie ?" save="Attribuer la copie" onClose={onClose}
      onSave={async () => { await onChosen((await api.assignCopy(copyId, choice === newStudent ? name : { studentId: Number(choice) })).studentId) }}>
      <Select label="Élève" required value={choice} hint="Les élèves qui ont déjà une copie pour ce devoir ne sont pas proposés." onChange={e => setChoice(e.target.value)}>
        <option value="" disabled>Choisir</option>
        {free.map(c => <option key={c.studentId} value={c.studentId}>{c.lastName} {c.firstName}</option>)}
        <option value={newStudent}>Nouvel élève…</option>
      </Select>
      {choice === newStudent && (
        <div className="grid gap-5 sm:grid-cols-2">
          <Field label="Prénom" required maxLength={100} value={name.firstName} onChange={e => setName(n => ({ ...n, firstName: e.target.value }))} />
          <Field label="Nom (facultatif)" maxLength={100} value={name.lastName} onChange={e => setName(n => ({ ...n, lastName: e.target.value }))} />
        </div>
      )}
    </FormDialog>
  )
}
