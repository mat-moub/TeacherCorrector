import { useState } from 'react'
import { api } from '../../api'
import type { School, Teacher } from '../../api'
import { FormDialog } from '../../components/dialogs'
import { Field, Select } from '../../components/fields'
import { fullName } from '../../format'

export function SchoolForm({ school, accounts, onSaved, onClose }:
  { school?: School; accounts: Teacher[]; onSaved: () => Promise<void>; onClose: () => void }) {
  const [name, setName] = useState(school?.name ?? '')
  const [headId, setHeadId] = useState(school?.headId ?? '')
  const candidates = accounts.filter(a => a.id === school?.headId || (a.isActive && !a.isHead))
  return (
    <FormDialog title={school ? 'Modifier l’école' : 'Ouvrir une école'} save={school ? 'Enregistrer' : 'Ouvrir l’école'} onClose={onClose}
      onSave={async () => { await api.saveSchool({ name, headId }, school?.id); await onSaved() }}>
      <Field label="Nom de l’école" placeholder="École des Tilleuls" required maxLength={100} value={name} onChange={e => setName(e.target.value)} />
      <Select label="Chef d’établissement" required value={headId} onChange={e => setHeadId(e.target.value)}
        hint={`Cette personne doit avoir un compte. Elle pourra voir et modifier les classes de tous les enseignants de l’école.${school ? ' L’ancien chef d’établissement y reste comme enseignant et ne voit plus que ses classes.' : ''}`}>
        <option value="" disabled>Choisir une personne</option>
        {candidates.map(a => <option key={a.id} value={a.id}>{fullName(a)}</option>)}
      </Select>
    </FormDialog>
  )
}
