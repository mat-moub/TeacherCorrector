import { Coins, PencilSimple, Plus, Trash } from '@phosphor-icons/react'
import { useState } from 'react'
import { api } from '../../api'
import type { Session, Teacher } from '../../api'
import { ConfirmDialog } from '../../components/dialogs'
import { Button, ErrorNote, Extra, IconButton, Loading, PageHead } from '../../components/ui'
import { count } from '../../format'
import { useLoad } from '../../useLoad'
import { CreditForm } from './CreditForm'
import { TeacherForm } from './TeacherForm'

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
