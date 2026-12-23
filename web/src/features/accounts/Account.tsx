import { Check, SignOut } from '@phosphor-icons/react'
import { useState } from 'react'
import { Link } from 'react-router'
import { api } from '../../api'
import type { Session } from '../../api'
import { Field } from '../../components/fields'
import { Button, ErrorNote, PageHead } from '../../components/ui'
import { CreditMeter } from '../CreditMeter'
import { guides } from '../guides/guides'
import { DeleteAccount } from './DeleteAccount'
import { linkClass } from './linkClass'
import { SchoolMembership } from './SchoolMembership'

export function Account({ session, onLogout }: { session: Session; onLogout: () => void }) {
  const [current, setCurrent] = useState('')
  const [next, setNext] = useState('')
  const [error, setError] = useState('')
  const [done, setDone] = useState(false)
  const run = async (action: () => Promise<void>) => {
    setError('')
    setDone(false)
    try { await action() } catch (e) { setError((e as Error).message) }
  }
  return (
    <>
      <PageHead title={`${session.firstName} ${session.lastName}`} note={session.email}>
        <Button onClick={() => run(async () => { await api.logout(); onLogout() })}><SignOut size={20} aria-hidden />Se déconnecter</Button>
      </PageHead>
      <SchoolMembership />
      <CreditMeter />
      <section className="mb-10">
        <h2 className="text-xl">Parcours guidés</h2>
        <ul className="mt-1">
          {Object.values(guides).map(g => <li key={g.path}><Link to={g.path} className={linkClass}>{g.title}</Link></li>)}
        </ul>
      </section>
      <h2 className="mb-4 text-xl">Changer de mot de passe</h2>
      <form className="grid max-w-md gap-5" onSubmit={e => {
        e.preventDefault()
        void run(async () => {
          await api.changePassword(current, next)
          setCurrent('')
          setNext('')
          setDone(true)
        })
      }}>
        <Field label="Mot de passe actuel" type="password" autoComplete="current-password" required value={current} onChange={e => setCurrent(e.target.value)} />
        <Field label="Nouveau mot de passe" hint="Au moins 10 caractères." type="password" autoComplete="new-password" minLength={10} required value={next} onChange={e => setNext(e.target.value)} />
        <ErrorNote>{error}</ErrorNote>
        {done && <output className="font-semibold text-done">Mot de passe changé.</output>}
        <Button type="submit" tone="primary" className="justify-self-start"><Check size={20} aria-hidden />Changer le mot de passe</Button>
      </form>
      <DeleteAccount session={session} onDeleted={onLogout} />
      <p className="mt-6"><Link to="/donnees" className={linkClass}>Ce que deviennent vos données et celles de vos élèves</Link></p>
    </>
  )
}
