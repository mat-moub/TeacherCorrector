import { useState } from 'react'
import { api } from '../../api'
import type { Teacher } from '../../api'
import { FormDialog } from '../../components/dialogs'
import { Field } from '../../components/fields'

export function TeacherForm({ teacher, self, onSaved, onClose }: { teacher?: Teacher; self: boolean; onSaved: () => Promise<void>; onClose: () => void }) {
  const [form, setForm] = useState({ firstName: teacher?.firstName ?? '', lastName: teacher?.lastName ?? '', email: teacher?.email ?? '', password: '', isActive: teacher?.isActive ?? true })
  const set = (change: Partial<typeof form>) => setForm(f => ({ ...f, ...change }))
  return (
    <FormDialog title={teacher ? 'Modifier le compte' : 'Ajouter un enseignant'} save={teacher ? 'Enregistrer' : 'Créer le compte'} onClose={onClose}
      onSave={async () => { await api.saveTeacher({ ...form, password: form.password || undefined }, teacher?.id); await onSaved() }}>
      <Field label="Prénom" required maxLength={100} value={form.firstName} onChange={e => set({ firstName: e.target.value })} />
      <Field label="Nom" required maxLength={100} value={form.lastName} onChange={e => set({ lastName: e.target.value })} />
      <Field label="Adresse e-mail" type="email" autoComplete="off" required value={form.email} onChange={e => set({ email: e.target.value })} />
      {!self && (
        <>
          <Field label={teacher ? 'Nouveau mot de passe provisoire' : 'Mot de passe provisoire'} type="password" autoComplete="new-password" minLength={10} required={!teacher}
            hint={teacher ? 'Laissez vide pour garder le mot de passe actuel.' : "Au moins 10 caractères. Transmettez-le à l'enseignant, qui pourra le changer dans son compte."}
            value={form.password} onChange={e => set({ password: e.target.value })} />
          <label className="flex min-h-11 items-center gap-3">
            <input type="checkbox" className="size-5 accent-ink" checked={form.isActive} onChange={e => set({ isActive: e.target.checked })} />Ce compte peut se connecter
          </label>
        </>
      )}
    </FormDialog>
  )
}
