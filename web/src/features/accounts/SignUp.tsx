import { useState } from 'react'
import { Link } from 'react-router'
import { api } from '../../api'
import { Field } from '../../components/fields'
import { ErrorNote, Loading } from '../../components/ui'
import { useLoad } from '../../useLoad'
import { linkClass } from './linkClass'
import { MessageSent } from './MessageSent'
import { NotebookPage } from './NotebookPage'
import { PageForm } from './PageForm'

export function SignUp() {
  const { data: options, error } = useLoad(api.accountOptions)
  const [person, setPerson] = useState({ firstName: '', lastName: '', email: '', password: '' })
  const [sent, setSent] = useState(false)
  const field = (name: keyof typeof person) => ({ value: person[name], required: true, onChange: (e: { target: { value: string } }) => setPerson(p => ({ ...p, [name]: e.target.value })) })

  if (sent) {
    return (
      <MessageSent title="Confirmez votre adresse" onBack={() => setSent(false)}>
        Un e-mail vient de partir vers <b>{person.email}</b>. Ouvrez le lien qu’il contient et saisissez votre mot de passe : votre compte sera ouvert.
      </MessageSent>
    )
  }
  return (
    <NotebookPage title="Créer mon compte" intro="Pour les enseignants du CP au CM2. Vous pourrez rattacher votre école plus tard.">
      {!options && (error ? <ErrorNote>{error}</ErrorNote> : <Loading />)}
      {options && !options.canSignUp && <p>Les inscriptions ne sont pas ouvertes. Adressez-vous à l’administrateur de TeacherCorrector.</p>}
      {options?.canSignUp && (
        <>
          <PageForm action="Créer mon compte" onSubmit={async () => { await api.signUp(person); setSent(true) }}>
            <div className="grid grid-cols-2 gap-3">
              <Field label="Prénom" autoComplete="given-name" maxLength={100} {...field('firstName')} />
              <Field label="Nom" autoComplete="family-name" maxLength={100} {...field('lastName')} />
            </div>
            <Field label="Adresse e-mail" type="email" autoComplete="username" maxLength={256} {...field('email')} />
            <Field label="Mot de passe" hint="Au moins 10 caractères." type="password" autoComplete="new-password" minLength={10} maxLength={200} {...field('password')} />
          </PageForm>
          <p className="mt-4 text-sm text-pencil">Un e-mail vous demandera de confirmer votre adresse. <Link to="/donnees" className="text-ink underline underline-offset-2">Ce que deviennent vos données et celles de vos élèves</Link></p>
        </>
      )}
      <p className="mt-4 border-t border-rule pt-3">Déjà inscrit ? <Link to="/" className={linkClass}>Se connecter</Link></p>
    </NotebookPage>
  )
}
