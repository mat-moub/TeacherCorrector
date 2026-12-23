import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { BrowserRouter } from 'react-router'
import { afterEach, expect, it, vi } from 'vitest'
import App from '../App'
import type { AccountOptions, Session } from '../api'

const json = (body: unknown, status = 200) => new Response(JSON.stringify(body), { status })
const anne: Session = { id: 'u', firstName: 'Anne', lastName: 'Martin', email: 'anne@ecole.test', isAdministrator: false, isHead: false, isDemo: false }
const everything: AccountOptions = { canSignUp: true, canResetPassword: true, contact: 'contact@site.test', canTryDemo: false }
const guide = { stepsDone: 0, isHidden: false, followed: null }

/** Opens an address of the site. `answer` replies to what is sent; without it, everything is accepted. What was sent is returned. */
function open(address: string, { options = everything, session = null as Session | null, answer = undefined as ((sent: string) => Response | undefined) | undefined } = {}) {
  window.history.replaceState(null, '', address)
  const sent: { request: string; body: unknown }[] = []
  let signedIn = session
  vi.stubGlobal('fetch', vi.fn(async (url: string, init: RequestInit) => {
    const path = url.replace('/api/', '')
    if (init.method !== 'GET') {
      const request = `${init.method} ${path}`
      sent.push({ request, body: JSON.parse(String(init.body)) as unknown })
      const refused = answer?.(request)
      if (refused) return refused
      if (request === 'DELETE account') signedIn = null
      if (request === 'POST account/confirmation' || request === 'PUT account/password') signedIn = anne
      return new Response(null, { status: 204 })
    }
    if (path === 'session') return signedIn ? json(signedIn) : new Response(null, { status: 204 })
    if (path === 'account/options') return json(options)
    if (path === 'school') return new Response(null, { status: 204 })
    if (path === 'home') return json({ tasks: [], copiesBeingRead: 0, hasCopies: false, classrooms: [] })
    if (path === 'guides') return json({ dictation: guide, classroom: guide })
    if (path === 'credits') return json({ remaining: 200, total: 200, renewsOn: '2026-12-28', inSchool: 1000 })
    return json([])
  }))
  render(<BrowserRouter><App /></BrowserRouter>)
  return sent
}

afterEach(() => window.history.replaceState(null, '', '/'))

it('creates an account, then sends to the mailbox', async () => {
  const sent = open('/')
  await userEvent.click(await screen.findByRole('link', { name: 'Créer un compte' }))
  await userEvent.type(await screen.findByLabelText('Prénom'), 'Anne')
  await userEvent.type(screen.getByLabelText('Nom'), 'Martin')
  await userEvent.type(screen.getByLabelText('Adresse e-mail'), 'anne@ecole.test')
  await userEvent.type(screen.getByLabelText('Mot de passe'), 'mot-de-passe-de-test')
  await userEvent.click(screen.getByRole('button', { name: 'Créer mon compte' }))
  expect(await screen.findByRole('heading', { name: 'Confirmez votre adresse' })).toBeInTheDocument()
  expect(screen.getByRole('status')).toHaveTextContent('Un e-mail vient de partir vers anne@ecole.test.')
  expect(sent).toEqual([{ request: 'POST account', body: { firstName: 'Anne', lastName: 'Martin', email: 'anne@ecole.test', password: 'mot-de-passe-de-test' } }])
  // A mistake in the address does not make them start again.
  await userEvent.click(screen.getByRole('button', { name: 'Corriger l’adresse' }))
  expect(await screen.findByLabelText('Adresse e-mail')).toHaveValue('anne@ecole.test')
})

it('offers nothing that is not set up', async () => {
  open('/', { options: { canSignUp: false, canResetPassword: false, contact: null, canTryDemo: false } })
  expect(await screen.findByText(/Pas encore de compte, ou mot de passe oublié/)).toHaveTextContent('Adressez-vous à l’administrateur')
  expect(screen.queryByRole('link')).not.toBeInTheDocument()
})

it('says that sign-up is closed to whoever knows its address', async () => {
  open('/inscription', { options: { ...everything, canSignUp: false } })
  expect(await screen.findByText(/Les inscriptions ne sont pas ouvertes/)).toBeInTheDocument()
  expect(screen.queryByLabelText('Mot de passe')).not.toBeInTheDocument()
})

it('opens the account from the link of the message, without leaving it in the address', async () => {
  const sent = open('/confirmer#compte=abc&jeton=a%2Bb%2Fc%3D')
  await userEvent.type(await screen.findByLabelText('Mot de passe'), 'mot-de-passe-de-test')
  expect(window.location.hash).toBe('')
  await userEvent.click(screen.getByRole('button', { name: 'Ouvrir mon compte' }))
  expect(await screen.findByRole('heading', { name: 'Bienvenue Anne' })).toBeInTheDocument()
  expect(sent).toEqual([{ request: 'POST account/confirmation', body: { userId: 'abc', token: 'a+b/c=', password: 'mot-de-passe-de-test' } }])
})

it('keeps the form when the link is refused', async () => {
  open('/confirmer#compte=abc&jeton=vieux', { answer: () => json({ detail: 'Ce lien ne fonctionne plus.' }, 400) })
  await userEvent.type(await screen.findByLabelText('Mot de passe'), 'mot-de-passe-de-test')
  await userEvent.click(screen.getByRole('button', { name: 'Ouvrir mon compte' }))
  expect(await screen.findByRole('alert')).toHaveTextContent('Ce lien ne fonctionne plus.')
  expect(screen.getByRole('button', { name: 'Ouvrir mon compte' })).toBeEnabled()
})

it('explains a link cut in half', async () => {
  open('/nouveau-mot-de-passe#compte=abc')
  expect(await screen.findByRole('heading', { name: 'Ce lien est incomplet' })).toBeInTheDocument()
})

it('replaces a forgotten password', async () => {
  const sent = open('/')
  await userEvent.click(await screen.findByRole('link', { name: 'Mot de passe oublié ?' }))
  await userEvent.type(screen.getByLabelText('Adresse e-mail'), 'anne@ecole.test')
  await userEvent.click(screen.getByRole('button', { name: 'Recevoir le lien' }))
  expect(await screen.findByRole('status')).toHaveTextContent('Si anne@ecole.test a un compte')
  expect(sent.map(s => s.request)).toEqual(['POST account/password-reset'])
})

it('signs in with the new password', async () => {
  open('/nouveau-mot-de-passe#compte=abc&jeton=xyz')
  await userEvent.type(await screen.findByLabelText('Nouveau mot de passe'), 'un-autre-mot-de-passe')
  await userEvent.click(screen.getByRole('button', { name: 'Changer le mot de passe' }))
  expect(await screen.findByRole('heading', { name: 'Bienvenue Anne' })).toBeInTheDocument()
})

it('tells anyone what happens to the data, and who to write to', async () => {
  open('/donnees')
  expect(await screen.findByRole('link', { name: 'contact@site.test' })).toHaveAttribute('href', 'mailto:contact@site.test')
})

it('deletes the account only with its password', async () => {
  let isWrong = true
  const sent = open('/compte', { session: anne, answer: () => isWrong ? json({ detail: 'Le mot de passe est incorrect.' }, 400) : undefined })
  await userEvent.click(await screen.findByRole('button', { name: 'Supprimer mon compte' }))
  const dialog = within(await screen.findByRole('dialog'))
  await userEvent.type(dialog.getByLabelText('Votre mot de passe'), 'faux')
  await userEvent.click(dialog.getByRole('button', { name: 'Tout supprimer' }))
  expect(await dialog.findByRole('alert')).toHaveTextContent('Le mot de passe est incorrect.')
  isWrong = false
  await userEvent.click(dialog.getByRole('button', { name: 'Tout supprimer' }))
  expect(await screen.findByRole('button', { name: 'Se connecter' })).toBeInTheDocument()
  expect(sent.at(-1)).toEqual({ request: 'DELETE account', body: { password: 'faux' } })
})

it('does not offer to delete the account of a head nor of the administrator', async () => {
  open('/compte', { session: { ...anne, isHead: true } })
  expect(await screen.findByText(/nommer un autre chef/)).toBeInTheDocument()
  expect(screen.queryByRole('button', { name: 'Supprimer mon compte' })).not.toBeInTheDocument()
})

it('says what a school would bring to someone without one', async () => {
  open('/compte', { session: anne })
  expect(await screen.findByText(/vous en auriez 1000 par semaine/)).toBeInTheDocument()
})
