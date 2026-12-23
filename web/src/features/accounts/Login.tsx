import { useState } from 'react'
import { Link } from 'react-router'
import { api } from '../../api'
import type { Session } from '../../api'
import { buttonClass } from '../../components/buttonClass'
import { Field } from '../../components/fields'
import { useLoad } from '../../useLoad'
import { linkClass } from './linkClass'
import { NotebookPage } from './NotebookPage'
import { PageForm } from './PageForm'

export function Login({ onLogin }: { onLogin: (session: Session) => void }) {
  const { data: options, error } = useLoad(api.accountOptions)
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [remember, setRemember] = useState(false)
  return (
    <NotebookPage title="TeacherCorrector" intro="Les copies de votre classe, réunies au même endroit.">
      <PageForm action="Se connecter" onSubmit={async () => onLogin(await api.login(email, password, remember))}>
        <Field label="Adresse e-mail" type="email" autoComplete="username" required value={email} onChange={e => setEmail(e.target.value)} />
        <Field label="Mot de passe" type="password" autoComplete="current-password" required value={password} onChange={e => setPassword(e.target.value)} />
        <label className="flex min-h-11 items-center gap-3">
          <input type="checkbox" className="size-5 accent-ink" checked={remember} onChange={e => setRemember(e.target.checked)} />
          Rester connecté sur cet appareil
        </label>
      </PageForm>
      {options?.canResetPassword && <p className="mt-3"><Link to="/mot-de-passe-oublie" className={linkClass}>Mot de passe oublié ?</Link></p>}
      {options?.canSignUp && (
        <div className="mt-5 grid gap-3 border-t border-rule pt-6">
          <p>Pas encore de compte ? Vous pouvez l’ouvrir vous-même.</p>
          <Link to="/inscription" className={buttonClass()}>Créer un compte</Link>
        </div>
      )}
      {options?.canTryDemo && (
        <div className="mt-5 grid gap-3 border-t border-rule pt-6">
          <p>Envie de voir d’abord ? Corrigez une dictée avec vos copies.</p>
          <Link to="/demo" className={buttonClass()}>Essayer sans compte</Link>
        </div>
      )}
      {(options || error) && !(options?.canSignUp && options.canResetPassword) && (
        <p className="mt-6 text-sm text-pencil">{options?.canResetPassword ? 'Pas encore de compte ?' : 'Pas encore de compte, ou mot de passe oublié ?'} Adressez-vous à l’administrateur de TeacherCorrector.</p>
      )}
    </NotebookPage>
  )
}
