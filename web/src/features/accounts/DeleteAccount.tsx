import { Trash } from '@phosphor-icons/react'
import { useState } from 'react'
import { api } from '../../api'
import type { Session } from '../../api'
import { FormDialog } from '../../components/dialogs'
import { Field } from '../../components/fields'
import { Button } from '../../components/ui'

/** Not for the administrator, whose account runs the application. */
export function DeleteAccount({ session, onDeleted }: { session: Session; onDeleted: () => void }) {
  const [open, setOpen] = useState(false)
  const [password, setPassword] = useState('')
  if (session.isAdministrator) return null
  return (
    <section aria-label="Supprimer mon compte" className="mt-10 max-w-lg border-t border-rule pt-8">
      <h2 className="mb-2 text-xl">Supprimer mon compte</h2>
      {session.isHead
        ? <p className="text-pencil">Vous dirigez une école : l’administrateur doit d’abord nommer un autre chef d’établissement.</p>
        : (
          <>
            <p className="mb-4 text-pencil">Vos classes, vos élèves, leurs copies et leurs notes sont effacés avec lui.</p>
            <Button onClick={() => { setPassword(''); setOpen(true) }}><Trash size={20} aria-hidden />Supprimer mon compte</Button>
          </>
        )}
      {open && (
        <FormDialog title="Supprimer votre compte ?" save="Tout supprimer" saveIcon={Trash} onClose={() => setOpen(false)}
          onSave={async () => { await api.deleteAccount(password); onDeleted() }}>
          <p>Vos classes, vos élèves, leurs copies, les photos et les notes seront effacés tout de suite. Personne ne pourra les retrouver.</p>
          <Field label="Votre mot de passe" type="password" autoComplete="current-password" required value={password} onChange={e => setPassword(e.target.value)} />
        </FormDialog>
      )}
    </section>
  )
}
