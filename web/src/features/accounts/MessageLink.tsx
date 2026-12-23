import { useEffect, useState } from 'react'
import { Link, useLocation } from 'react-router'
import { api } from '../../api'
import type { AccountLink } from '../../api'
import { Field } from '../../components/fields'
import { linkClass } from './linkClass'
import { NotebookPage } from './NotebookPage'
import { PageForm } from './PageForm'

type Purpose = 'confirm' | 'reset'
const texts: Record<Purpose, { title: string; intro: string; action: string }> = {
  confirm: { title: 'Confirmer mon adresse', intro: 'Saisissez le mot de passe choisi à l’inscription : votre compte sera ouvert.', action: 'Ouvrir mon compte' },
  reset: { title: 'Nouveau mot de passe', intro: 'Il remplace l’ancien sur tous vos appareils.', action: 'Changer le mot de passe' },
}

/** The page that the link of a message opens. `onSignedIn` runs once the server has signed the person in. */
export function MessageLink({ purpose, onSignedIn }: { purpose: Purpose; onSignedIn: () => Promise<void> }) {
  const { hash, pathname } = useLocation()
  const [link] = useState(() => read(hash))
  const [password, setPassword] = useState('')
  // The link opens the account: it must not stay in the history of a shared computer.
  useEffect(() => window.history.replaceState(null, '', pathname), [pathname])
  const { title, intro, action } = texts[purpose]

  if (!link) {
    return (
      <NotebookPage title="Ce lien est incomplet" intro="Ouvrez-le de nouveau depuis l’e-mail reçu, ou recopiez-le en entier.">
        <Link to="/" className={linkClass}>Revenir à la connexion</Link>
      </NotebookPage>
    )
  }
  return (
    <NotebookPage title={title} intro={intro}>
      <PageForm action={action} onSubmit={async () => {
        await (purpose === 'confirm' ? api.confirmAccount : api.resetPassword)({ ...link, password })
        await onSignedIn()
      }}>
        {purpose === 'confirm'
          ? <Field label="Mot de passe" type="password" autoComplete="current-password" required value={password} onChange={e => setPassword(e.target.value)} />
          : <Field label="Nouveau mot de passe" hint="Au moins 10 caractères." type="password" autoComplete="new-password" minLength={10} maxLength={200} required value={password} onChange={e => setPassword(e.target.value)} />}
      </PageForm>
      <p className="mt-3"><Link to="/mot-de-passe-oublie" className={linkClass}>{purpose === 'confirm' ? 'Mot de passe oublié ?' : 'Demander un autre lien'}</Link></p>
    </NotebookPage>
  )
}

function read(hash: string): Pick<AccountLink, 'userId' | 'token'> | undefined {
  const values = new URLSearchParams(hash.slice(1))
  const [userId, token] = [values.get('compte'), values.get('jeton')]
  return userId && token ? { userId, token } : undefined
}
