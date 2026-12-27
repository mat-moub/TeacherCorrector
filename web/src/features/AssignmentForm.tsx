import { useState } from 'react'
import { api, kindLabels } from '../api'
import type { AssignmentDetail, AssignmentKind, Classroom } from '../api'
import { FormDialog } from '../components/dialogs'
import { Field, Select, TextArea } from '../components/fields'
import { today } from '../format'
import { CheckField } from './grading/CheckField'
import { ReferenceTextField } from './ReferenceTextField'

export function AssignmentForm({ detail, classrooms, onSaved, onClose }:
  { detail?: AssignmentDetail; classrooms: Classroom[]; onSaved: (id?: number) => Promise<void> | void; onClose: () => void }) {
  const existing = detail?.assignment
  const [form, setForm] = useState({
    title: existing?.title ?? '', kind: existing?.kind ?? 'Dictation' as AssignmentKind, givenOn: existing?.givenOn ?? today(),
    maxScore: existing?.maxScore ?? 20, referenceText: detail?.referenceText ?? '', classroomId: existing?.classroomId ?? classrooms[0]?.id ?? 0,
    areStarsOptional: detail?.areStarsOptional ?? false,
  })
  const set = (change: Partial<typeof form>) => setForm(f => ({ ...f, ...change }))
  const dictation = form.kind === 'Dictation'
  const hasReadCopy = !!detail && [...detail.copies, ...detail.unassigned].some(c => c.reading === 'Done' || c.reading === 'Checked')
  return (
    <FormDialog title={existing ? 'Modifier le devoir' : 'Préparer un devoir'} save={existing ? 'Enregistrer' : 'Créer le devoir'} onClose={onClose}
      onSave={async () => { await onSaved((await api.saveAssignment(form, existing?.id))?.id) }}>
      <Field label="Titre" placeholder="Dictée de la semaine 12" required maxLength={200} value={form.title} onChange={e => set({ title: e.target.value })} />
      <div className="grid gap-5 sm:grid-cols-2">
        <Select label="Type" disabled={existing?.isExample} value={form.kind} onChange={e => set({ kind: e.target.value as AssignmentKind })}>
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
      {hasReadCopy && form.kind !== existing!.kind && <p className="rounded-md bg-margin-soft px-4 py-3 text-alert">Les copies déjà lues seront lues à nouveau, comme {dictation ? 'des dictées' : 'des maths'}. Cela utilise des crédits, et vos corrections de lecture seront perdues.</p>}
      {dictation
        ? <ReferenceTextField value={form.referenceText} onChange={referenceText => set({ referenceText })} assignmentId={existing?.id} canDeduce={hasReadCopy && existing?.kind === 'Dictation'} />
        : (
          <>
            <TextArea label="Énoncé et réponses attendues" maxLength={20000} rows={8} placeholder={'2a) 18/3 = 6\n2b) 17/5 = 3 u + 2/5\n3a*) 3 + 1/4 = 13/4'}
              hint="Une question par ligne : son numéro, le calcul, puis la réponse après « = ». Ajoutez * au numéro d’une question avec une étoile. Les autres lignes ne sont pas corrigées."
              value={form.referenceText} onChange={e => set({ referenceText: e.target.value })} />
            <CheckField label="Les questions avec une étoile sont facultatives" checked={form.areStarsOptional} onChange={areStarsOptional => set({ areStarsOptional })} />
          </>
        )}
    </FormDialog>
  )
}
