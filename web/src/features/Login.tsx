import { useState } from 'react'
import { api } from '../api'
import type { Session } from '../api'
import { Field } from '../components/fields'
import { Button, ErrorNote } from '../components/ui'

export function Login({ onLogin }: { onLogin: (session: Session) => void }) {
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [remember, setRemember] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  return (
    <main className="seyes relative grid min-h-dvh items-center px-5 py-10 sm:pl-[200px]">
      <div aria-hidden className="absolute inset-y-0 left-[159px] hidden w-0.5 bg-margin sm:block" />
      <div className="w-full max-w-md bg-paper p-6 sm:p-8">
        <h1 className="text-4xl leading-tight">TeacherCorrector</h1>
        <p className="mt-2 mb-8 text-lg text-pencil">Les copies de votre classe, réunies au même endroit.</p>
        <form className="grid gap-5" onSubmit={async e => {
          e.preventDefault()
          setBusy(true)
          setError('')
          try {
            onLogin(await api.login(email, password, remember))
          } catch (problem) {
            setError((problem as Error).message)
            setBusy(false)
          }
        }}>
          <Field label="Adresse e-mail" type="email" autoComplete="username" required value={email} onChange={e => setEmail(e.target.value)} />
          <Field label="Mot de passe" type="password" autoComplete="current-password" required value={password} onChange={e => setPassword(e.target.value)} />
          <label className="flex min-h-11 items-center gap-3">
            <input type="checkbox" className="size-5 accent-ink" checked={remember} onChange={e => setRemember(e.target.checked)} />
            Rester connecté sur cet appareil
          </label>
          <ErrorNote>{error}</ErrorNote>
          <Button type="submit" tone="primary" disabled={busy}>Se connecter</Button>
        </form>
        <p className="mt-6 text-sm text-pencil">Pas encore de compte, ou mot de passe oublié ? Adressez-vous à l'administrateur de TeacherCorrector.</p>
      </div>
    </main>
  )
}
