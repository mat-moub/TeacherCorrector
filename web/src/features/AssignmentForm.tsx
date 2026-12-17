import { useState } from 'react'
import { api, kindLabels } from '../api'
import type { AssignmentDetail, AssignmentKind, Classroom } from '../api'
import { FormDialog } from '../components/dialogs'
import { Field, Select, TextArea } from '../components/fields'
import { today } from '../format'

export function AssignmentForm({ detail, classrooms, onSaved, onClose }:
  { detail?: AssignmentDetail; classrooms: Classroom[]; onSaved: (id?: number) => Promise<void> | void; onClose: () => void }) {
  const existing = detail?.assignment
  const [form, setForm] = useState({
    title: existing?.title ?? '', kind: existing?.kind ?? 'Dictation' as AssignmentKind, givenOn: existing?.givenOn ?? today(),
    maxScore: existing?.maxScore ?? 20, referenceText: detail?.referenceText ?? '', classroomId: existing?.classroomId ?? classrooms[0]?.id ?? 0,
  })
  const set = (change: Partial<typeof form>) => setForm(f => ({ ...f, ...change }))
  const dictation = form.kind === 'Dictation'
  return (
    <FormDialog title={existing ? 'Modifier le devoir' : 'Préparer un devoir'} save={existing ? 'Enregistrer' : 'Créer le devoir'} onClose={onClose}
      onSave={async () => { await onSaved((await api.saveAssignment(form, existing?.id))?.id) }}>
      <Field label="Titre" placeholder="Dictée de la semaine 12" required maxLength={200} value={form.title} onChange={e => set({ title: e.target.value })} />
      <div className="grid gap-5 sm:grid-cols-2">
        <Select label="Type" value={form.kind} onChange={e => set({ kind: e.target.value as AssignmentKind })}>
          {Object.entries(kindLabels).map(([kind, label]) => <option key={kind} value={kind}>{label}</option>)}
        </Select>
        <Select label="Classe" disabled={!!existing} value={form.classroomId} onChange={e => set({ classroomId: Number(e.target.value) })}>
          {existing
            ? <option value={existing.classroomId}>{existing.classroomName}</option>
            : classrooms.map(c => <option key={c.id} value={c.id}>{c.name}</option>)}
        </Select>
        <Field label="Date" type="date" required value={form.givenOn} onChange={e => set({ givenOn: e.target.value })} />
        <Field label="Noté sur" type="number" min={1} max={100} required value={form.maxScore} onChange={e => set({ maxScore: Number(e.target.value) })} />
      </div>
      <TextArea label={dictation ? 'Texte dicté' : 'Énoncé et réponses attendues'} maxLength={20000}
        hint={dictation ? 'Il servira de référence pour repérer les fautes. Vous pouvez le compléter plus tard. Si vous le changez, les corrections pas encore validées seront à refaire.' : 'Ils serviront de référence pour la correction. Vous pouvez les compléter plus tard.'}
        value={form.referenceText} onChange={e => set({ referenceText: e.target.value })} />
    </FormDialog>
  )
}
