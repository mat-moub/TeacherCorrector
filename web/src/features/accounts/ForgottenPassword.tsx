import { useState } from 'react'
import { Link } from 'react-router'
import { api } from '../../api'
import { Field } from '../../components/fields'
import { linkClass } from './linkClass'
import { MessageSent } from './MessageSent'
import { NotebookPage } from './NotebookPage'
import { PageForm } from './PageForm'

export function ForgottenPassword() {
  const [email, setEmail] = useState('')
  const [sent, setSent] = useState(false)
  if (sent) {
    return (
      <MessageSent title="Regardez vos e-mails" onBack={() => setSent(false)}>
        Si <b>{email}</b> a un compte, un e-mail vient de lui être envoyé. Ouvrez le lien qu’il contient pour choisir un autre mot de passe.
      </MessageSent>
    )
  }
  return (
    <NotebookPage title="Mot de passe oublié" intro="Un lien pour en choisir un autre vous sera envoyé.">
      <PageForm action="Recevoir le lien" onSubmit={async () => { await api.askPasswordReset(email); setSent(true) }}>
        <Field label="Adresse e-mail" type="email" autoComplete="username" required value={email} onChange={e => setEmail(e.target.value)} />
      </PageForm>
      <p className="mt-3"><Link to="/" className={linkClass}>Revenir à la connexion</Link></p>
    </NotebookPage>
  )
}
