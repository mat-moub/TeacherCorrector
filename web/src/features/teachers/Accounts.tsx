import { Coins, PencilSimple, Plus, Trash } from '@phosphor-icons/react'
import { useState } from 'react'
import { api } from '../../api'
import type { School, Session, Teacher } from '../../api'
import { ConfirmDialog } from '../../components/dialogs'
import { Button, Extra, IconButton } from '../../components/ui'
import { count } from '../../format'
import { CreditForm } from './CreditForm'
import { TeacherForm } from './TeacherForm'

/** Every account of the application, for the administrator. */
export function Accounts({ session, accounts, schools, onSaved }:
  { session: Session; accounts: Teacher[]; schools: School[]; onSaved: () => Promise<void> }) {
  const [editing, setEditing] = useState<Teacher | 'new'>()
  const [deleting, setDeleting] = useState<Teacher>()
  const [granting, setGranting] = useState<Teacher>()
  const schoolOf = (t: Teacher) => {
    const name = schools.find(s => s.id === t.schoolId)?.name
    return name ? `${t.isHead ? 'dirige ' : ''}${name}` : 'sans école'
  }
  return (
    <section aria-label="Tous les comptes" className="mb-12">
      <div className="mb-3 flex flex-wrap items-end justify-between gap-x-4 gap-y-2">
        <h2 className="text-xl">Tous les comptes</h2>
        <Button tone="primary" onClick={() => setEditing('new')}><Plus size={20} aria-hidden /><span>Ajouter <Extra>un enseignant</Extra></span></Button>
      </div>
      <ul className="border-t border-violet">
        {accounts.map(t => (
          <li key={t.id} className="flex items-center gap-2 border-b border-rule py-3">
            <div className="min-w-0 flex-1">
              <p className={`font-school text-lg font-bold ${t.isActive ? '' : 'text-pencil'}`}>{t.firstName} {t.lastName}</p>
              <p className="break-words text-pencil">
                {t.email}, {count(t.classrooms, 'classe')}, {schoolOf(t)}{t.isAdministrator && ', administrateur'}{!t.isActive && ', compte désactivé'}{!t.isConfirmed && ', adresse à confirmer'}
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
      {editing && (
        <TeacherForm teacher={editing === 'new' ? undefined : editing} self={editing !== 'new' && editing.id === session.id}
          schools={schools} ownSchoolId={schools.find(s => s.headId === session.id)?.id} onSaved={onSaved} onClose={() => setEditing(undefined)} />
      )}
      {granting && <CreditForm teacher={granting} onSaved={onSaved} onClose={() => setGranting(undefined)} />}
      {deleting && (
        <ConfirmDialog title={`Supprimer le compte de ${deleting.firstName} ${deleting.lastName} ?`} confirm="Supprimer le compte"
          onConfirm={async () => { await api.deleteTeacher(deleting.id); await onSaved() }} onClose={() => setDeleting(undefined)}>
          Cette personne ne pourra plus se connecter. Cette suppression est définitive.
        </ConfirmDialog>
      )}
    </section>
  )
}
