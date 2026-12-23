import { useState } from 'react'
import { api } from '../../api'
import type { Teacher } from '../../api'
import { FormDialog } from '../../components/dialogs'
import { Field } from '../../components/fields'

export function CreditForm({ teacher, onSaved, onClose }: { teacher: Teacher; onSaved: () => Promise<void>; onClose: () => void }) {
  const [credits, setCredits] = useState('500')
  return (
    <FormDialog title={`Attribuer des crédits à ${teacher.firstName} ${teacher.lastName}`} save="Attribuer" onClose={onClose}
      onSave={async () => { await api.grantCredits(teacher.id, Number(credits)); await onSaved() }}>
      <Field label="Crédits à ajouter" type="number" inputMode="numeric" min={1} max={10000} step={1} required
        hint="Ils s’ajoutent à la semaine en cours. Lire une page coûte environ un crédit."
        value={credits} onChange={e => setCredits(e.target.value)} />
    </FormDialog>
  )
}
