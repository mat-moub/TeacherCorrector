import { PencilSimple, Plus, Trash } from '@phosphor-icons/react'
import { useState } from 'react'
import { api } from '../../api'
import type { School, Teacher } from '../../api'
import { ConfirmDialog } from '../../components/dialogs'
import { Button, IconButton } from '../../components/ui'
import { count, fullName, quote } from '../../format'
import { SchoolForm } from './SchoolForm'

/** The schools, for the administrator: naming the head of one decides who sees the classes of its teachers. */
export function Schools({ schools, accounts, onSaved }: { schools: School[]; accounts: Teacher[]; onSaved: () => Promise<void> }) {
  const [editing, setEditing] = useState<School | 'new'>()
  const [deleting, setDeleting] = useState<School>()
  return (
    <section aria-label="Toutes les écoles">
      <div className="mb-3 flex flex-wrap items-end justify-between gap-x-4 gap-y-2">
        <h2 className="text-xl">Toutes les écoles</h2>
        <Button onClick={() => setEditing('new')}><Plus size={20} aria-hidden />Ouvrir une école</Button>
      </div>
      {schools.length === 0 && <p className="text-pencil">Aucune école pour l’instant : chaque enseignant est seul à voir ses classes.</p>}
      {schools.length > 0 && (
        <ul className="border-t border-violet">
          {schools.map(s => {
            const head = accounts.find(a => a.id === s.headId)
            const teachers = accounts.filter(a => a.schoolId === s.id && a.id !== s.headId).length
            return (
              <li key={s.id} className="flex items-center gap-2 border-b border-rule py-3">
                <div className="min-w-0 flex-1">
                  <p className="font-school text-lg font-bold break-words">{s.name}</p>
                  <p className="text-pencil">Dirigée par {head && fullName(head)}{head && !head.isActive && ' (compte désactivé)'}, {count(teachers, 'enseignant')}</p>
                </div>
                <IconButton label={`Modifier ${s.name}`} onClick={() => setEditing(s)}><PencilSimple size={20} aria-hidden /></IconButton>
                <IconButton label={`Supprimer ${s.name}`} onClick={() => setDeleting(s)}><Trash size={20} aria-hidden /></IconButton>
              </li>
            )
          })}
        </ul>
      )}
      {editing && <SchoolForm school={editing === 'new' ? undefined : editing} accounts={accounts} onSaved={onSaved} onClose={() => setEditing(undefined)} />}
      {deleting && (
        <ConfirmDialog title={`Supprimer ${quote(deleting.name)} ?`} confirm="Supprimer l’école"
          onConfirm={async () => { await api.deleteSchool(deleting.id); await onSaved() }} onClose={() => setDeleting(undefined)}>
          Seule une école sans enseignant peut être supprimée. Son chef d’établissement garde son compte et ses classes.
        </ConfirmDialog>
      )}
    </section>
  )
}
