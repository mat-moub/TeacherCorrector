import { Coins, PencilSimple, Plus, Trash } from '@phosphor-icons/react'
import { useState } from 'react'
import { api } from '../api'
import type { Session, Teacher } from '../api'
import { ConfirmDialog, FormDialog } from '../components/dialogs'
import { Field } from '../components/fields'
import { Button, ErrorNote, Extra, IconButton, Loading, PageHead } from '../components/ui'
import { count } from '../format'
import { useLoad } from '../useLoad'

export function Teachers({ session }: { session: Session }) {
  const { data, error, reload } = useLoad(api.teachers)
  const [editing, setEditing] = useState<Teacher | 'new'>()
  const [deleting, setDeleting] = useState<Teacher>()
  const [granting, setGranting] = useState<Teacher>()
  return (
    <>
      <PageHead title="Enseignants" note="Chaque enseignant ne voit que ses classes et ses copies.">
        <Button tone="primary" onClick={() => setEditing('new')}><Plus size={20} aria-hidden /><span>Ajouter <Extra>un enseignant</Extra></span></Button>
      </PageHead>
      <ErrorNote>{error}</ErrorNote>
      {!data && !error && <Loading />}
      {data && (
        <ul className="border-t border-violet">
          {data.map(t => (
            <li key={t.id} className="flex items-center gap-2 border-b border-rule py-3">
              <div className="min-w-0 flex-1">
                <p className={`font-school text-lg font-bold ${t.isActive ? '' : 'text-pencil'}`}>{t.firstName} {t.lastName}</p>
                <p className="break-words text-pencil">
                  {t.email}, {count(t.classrooms, 'classe')}{t.isAdministrator && ', administrateur'}{!t.isActive && ', compte désactivé'}
                </p>
                <p className={`text-sm ${t.credits.remaining === 0 ? 'font-semibold text-[#9c1638]' : 'text-pencil'}`}>
                  {count(t.credits.remaining, 'crédit restant', 'crédits restants')} sur {t.credits.total} cette semaine
                </p>
              </div>
              <IconButton label={`Attribuer des crédits à ${t.firstName} ${t.lastName}`} onClick={() => setGranting(t)}><Coins size={20} aria-hidden /></IconButton>
              <IconButton label={`Modifier ${t.firstName} ${t.lastName}`} onClick={() => setEditing(t)}><PencilSimple size={20} aria-hidden /></IconButton>
              {t.id !== session.id && <IconButton label={`Supprimer ${t.firstName} ${t.lastName}`} onClick={() => setDeleting(t)}><Trash size={20} aria-hidden /></IconButton>}
            </li>
          ))}
        </ul>
      )}
      {editing && <TeacherForm teacher={editing === 'new' ? undefined : editing} self={editing !== 'new' && editing.id === session.id} onSaved={reload} onClose={() => setEditing(undefined)} />}
      {granting && <CreditForm teacher={granting} onSaved={reload} onClose={() => setGranting(undefined)} />}
      {deleting && (
        <ConfirmDialog title={`Supprimer le compte de ${deleting.firstName} ${deleting.lastName} ?`} confirm="Supprimer le compte"
          onConfirm={async () => { await api.deleteTeacher(deleting.id); await reload() }} onClose={() => setDeleting(undefined)}>
          Cette personne ne pourra plus se connecter. Cette suppression est définitive.
        </ConfirmDialog>
      )}
    </>
  )
}

function CreditForm({ teacher, onSaved, onClose }: { teacher: Teacher; onSaved: () => Promise<void>; onClose: () => void }) {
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

function TeacherForm({ teacher, self, onSaved, onClose }: { teacher?: Teacher; self: boolean; onSaved: () => Promise<void>; onClose: () => void }) {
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
