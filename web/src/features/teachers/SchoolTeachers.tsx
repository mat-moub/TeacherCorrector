import { ArrowsClockwise, UserMinus } from '@phosphor-icons/react'
import { useState } from 'react'
import { api } from '../../api'
import type { MySchool, SchoolTeacher, Session } from '../../api'
import { FormDialog } from '../../components/dialogs'
import { Button, IconButton } from '../../components/ui'
import { count, fullName } from '../../format'

/** What the head of a school does with its teachers: giving them the code, seeing who joined, removing someone. */
export function SchoolTeachers({ session, school, teachers, onSaved }:
  { session: Session; school: MySchool; teachers: SchoolTeacher[]; onSaved: () => Promise<void> }) {
  const [renewing, setRenewing] = useState(false)
  const [removing, setRemoving] = useState<SchoolTeacher>()
  return (
    <section aria-label={school.name} className="mb-12">
      <h2 className="mb-3 text-xl">{school.name}</h2>
      <div className="mb-6 rounded-lg bg-blotter p-6">
        <p className="max-w-prose">Donnez ce code aux enseignants de l’école. Ils le saisissent dans leur compte, et vous voyez alors leurs classes.</p>
        <div className="mt-3 flex flex-wrap items-center gap-x-6 gap-y-3">
          <p className="font-school text-3xl font-bold tracking-wider select-all">{school.code}</p>
          <Button onClick={() => setRenewing(true)}><ArrowsClockwise size={20} aria-hidden />Changer le code</Button>
        </div>
      </div>
      <ul className="border-t border-violet">
        {teachers.map(t => (
          <li key={t.id} className="flex items-center gap-2 border-b border-rule py-3">
            <div className="min-w-0 flex-1">
              <p className={`font-school text-lg font-bold break-words ${t.isActive ? '' : 'text-pencil'}`}>{fullName(t)}</p>
              <p className="text-pencil">{count(t.classrooms, 'classe')}{t.id === session.id && ', chef d’établissement'}{!t.isActive && ', compte désactivé'}</p>
            </div>
            {t.id !== session.id && <IconButton label={`Retirer ${fullName(t)} de l’école`} onClick={() => setRemoving(t)}><UserMinus size={20} aria-hidden /></IconButton>}
          </li>
        ))}
      </ul>
      {renewing && (
        <FormDialog title="Changer le code de l’école ?" save="Changer le code" saveIcon={ArrowsClockwise} onClose={() => setRenewing(false)}
          onSave={async () => { await api.renewSchoolCode(); await onSaved() }}>
          <p className="text-pencil">L’ancien code ne fonctionnera plus. Les enseignants déjà dans l’école y restent.</p>
        </FormDialog>
      )}
      {removing && (
        <FormDialog title={`Retirer ${fullName(removing)} de l’école ?`} save="Retirer de l’école" saveIcon={UserMinus} onClose={() => setRemoving(undefined)}
          onSave={async () => { await api.removeSchoolTeacher(removing.id); await onSaved() }}>
          <p className="text-pencil">Vous n’aurez plus accès à ses classes ni à leurs copies. Cette personne les garde, avec son compte.</p>
        </FormDialog>
      )}
    </section>
  )
}
