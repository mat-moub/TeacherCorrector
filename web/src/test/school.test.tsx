import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import App from '../App'
import type { MySchool, School, SchoolTeacher, Session, Teacher } from '../api'

const anne: Session = { id: 'anne', firstName: 'Anne', lastName: 'Martin', email: 'anne@ecole.test', isAdministrator: false, isHead: false, isDemo: false }
const tilleuls: MySchool = { name: 'École des Tilleuls', headName: 'Paul Roux', isHead: false, code: null }
const headed: MySchool = { ...tilleuls, headName: 'Anne Martin', isHead: true, code: '7K2M-9QXD' }
const colleague = (id: string, firstName: string, lastName: string): SchoolTeacher => ({ id, firstName, lastName, isActive: true, classrooms: 1 })
const account = (id: string, firstName: string, change: Partial<Teacher> = {}): Teacher => ({
  id, firstName, lastName: 'Roux', email: `${id}@ecole.test`, isActive: true, isAdministrator: false, schoolId: null, isHead: false, isConfirmed: true, classrooms: 0,
  credits: { remaining: 1000, total: 1000, renewsOn: '2026-12-28', inSchool: null }, ...change,
})

/** Opens a page of the application. `answers` are found by method and address: anything else answers an empty list. What is sent is returned. */
function open(path: string, answers: Record<string, () => unknown>) {
  const sent: string[] = []
  vi.stubGlobal('fetch', vi.fn(async (url: string, init: RequestInit) => {
    const request = `${init.method} ${url.replace('/api/', '')}`
    if (init.method !== 'GET') sent.push(`${request} ${init.body as string ?? ''}`.trim())
    if (request === 'GET credits') return new Response(JSON.stringify(account('anne', 'Anne').credits))
    if (!answers[request]) return new Response('[]')
    const answer = answers[request]()
    return answer instanceof Response ? answer : answer === undefined ? new Response(null, { status: 204 }) : new Response(JSON.stringify(answer))
  }))
  render(<MemoryRouter initialEntries={[path]}><App /></MemoryRouter>)
  return sent
}

async function typeCode() {
  await userEvent.type(await screen.findByLabelText('Code de l’école'), '7k2m 9qxd')
  await userEvent.click(screen.getByRole('button', { name: 'Rejoindre une école' }))
}

const press = async (name: string) => userEvent.click(within(await screen.findByRole('dialog')).getByRole('button', { name }))

it('joins a school once the teacher knows who will see their classes', async () => {
  let school: MySchool | undefined
  const sent = open('/compte', {
    'GET session': () => anne, 'GET school': () => school,
    'POST school/preview': () => ({ name: tilleuls.name, headName: tilleuls.headName }), 'PUT school': () => { school = tilleuls },
  })
  await typeCode()
  const dialog = await screen.findByRole('dialog', { name: /Rejoindre.*École des Tilleuls/ })
  expect(dialog).toHaveTextContent('Cette école est dirigée par Paul Roux.')
  expect(dialog).toHaveTextContent('vos classes et vos élèves,leurs copies et leurs notes.')
  expect(sent).toEqual(['POST school/preview {"code":"7k2m 9qxd"}'])

  await press('Rejoindre l’école')
  expect(await screen.findByText(/Vous avez rejoint/)).toBeInTheDocument()
  expect(sent.at(-1)).toBe('PUT school {"code":"7k2m 9qxd"}')
  expect(screen.getByRole('button', { name: 'Quitter l’école' })).toBeInTheDocument()
  expect(screen.queryByLabelText('Code de l’école')).not.toBeInTheDocument()
})

it('shares nothing when the teacher gives up', async () => {
  const sent = open('/compte', { 'GET session': () => anne, 'GET school': () => undefined, 'POST school/preview': () => ({ name: 'X', headName: 'Y' }) })
  await typeCode()
  await press('Annuler')
  expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
  expect(sent).toHaveLength(1)
})

it('says when no school has this code', async () => {
  open('/compte', {
    'GET session': () => anne, 'GET school': () => undefined,
    'POST school/preview': () => new Response(JSON.stringify({ detail: "Aucune école n'a ce code." }), { status: 400 }),
  })
  await typeCode()
  expect(await screen.findByRole('alert')).toHaveTextContent("Aucune école n'a ce code.")
  expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
})

it('leaves a school after a confirmation', async () => {
  let school: MySchool | undefined = tilleuls
  const sent = open('/compte', { 'GET session': () => anne, 'GET school': () => school, 'DELETE school': () => { school = undefined } })
  await userEvent.click(await screen.findByRole('button', { name: 'Quitter l’école' }))
  expect(sent).toEqual([])
  await press('Quitter l’école')
  expect(await screen.findByLabelText('Code de l’école')).toBeInTheDocument()
  expect(sent).toEqual(['DELETE school'])
})

it('keeps the teachers screen from a teacher', async () => {
  const guide = { stepsDone: 0, isHidden: false, followed: null }
  open('/enseignants', { 'GET session': () => anne, 'GET guides': () => ({ dictation: guide, classroom: guide }), 'GET home': () => ({ tasks: [], copiesBeingRead: 0, hasCopies: false, classrooms: [] }) })
  expect(await screen.findByRole('heading', { name: 'Bienvenue Anne' })).toBeInTheDocument()
  expect(screen.queryByRole('link', { name: 'Enseignants' })).not.toBeInTheDocument()
})

it('shows the head the code and the teachers of the school, never the accounts', async () => {
  let teachers = [colleague('anne', 'Anne', 'Martin'), colleague('zoe', 'Zoé', 'Petit')]
  const sent = open('/enseignants', {
    'GET session': () => ({ ...anne, isHead: true }), 'GET school': () => headed, 'GET school/teachers': () => teachers,
    'DELETE school/teachers/zoe': () => { teachers = [teachers[0]] },
  })
  expect(await screen.findByText('7K2M-9QXD')).toBeInTheDocument()
  expect(screen.queryByRole('heading', { name: 'Tous les comptes' })).not.toBeInTheDocument()
  expect(screen.queryByRole('heading', { name: 'Toutes les écoles' })).not.toBeInTheDocument()
  // A school cannot lose its head this way.
  expect(screen.queryByRole('button', { name: 'Retirer Anne Martin de l’école' })).not.toBeInTheDocument()

  await userEvent.click(screen.getByRole('button', { name: 'Retirer Zoé Petit de l’école' }))
  await press('Retirer de l’école')
  await waitFor(() => expect(screen.queryByText('Zoé Petit')).not.toBeInTheDocument())
  expect(sent).toEqual(['DELETE school/teachers/zoe'])
})

it('changes the code of the school after a confirmation', async () => {
  let code = '7K2M-9QXD'
  open('/enseignants', {
    'GET session': () => ({ ...anne, isHead: true }), 'GET school': () => ({ ...headed, code }), 'POST school/code': () => { code = 'C3FT-X8WN' },
  })
  await userEvent.click(await screen.findByRole('button', { name: 'Changer le code' }))
  expect(screen.getByText('7K2M-9QXD')).toBeInTheDocument()
  await press('Changer le code')
  expect(await screen.findByText('C3FT-X8WN')).toBeInTheDocument()
})

it('starts a new account in the school of the administrator, unless they choose otherwise', async () => {
  const schools: School[] = [{ id: 1, name: 'École Jules Ferry', headId: 'paul' }, { id: 2, name: tilleuls.name, headId: 'anne' }]
  const sent = open('/enseignants', {
    'GET session': () => ({ ...anne, isAdministrator: true, isHead: true }), 'GET school': () => headed,
    'GET teachers': () => [account('anne', 'Anne', { schoolId: 2, isHead: true })], 'GET schools': () => schools,
  })
  await userEvent.click(await screen.findByRole('button', { name: 'Ajouter un enseignant' }))
  const school = screen.getByLabelText('École')
  expect(school).toHaveDisplayValue('École des Tilleuls')
  await userEvent.selectOptions(school, 'Aucune école')
  await userEvent.type(screen.getByLabelText('Prénom'), 'Léa')
  await userEvent.type(screen.getByLabelText('Nom'), 'Durand')
  await userEvent.type(screen.getByLabelText('Adresse e-mail'), 'lea@ecole.test')
  await userEvent.type(screen.getByLabelText('Mot de passe provisoire'), 'mot-de-passe-de-test')
  await press('Créer le compte')
  await waitFor(() => expect(sent).toHaveLength(1))
  expect(sent[0]).not.toContain('schoolId')
})

it('names the head of a school among the active accounts that head none, and follows the change', async () => {
  let schools: School[] = [{ id: 2, name: tilleuls.name, headId: 'anne' }]
  const accounts = [
    account('anne', 'Anne', { schoolId: 2, isHead: true }), account('paul', 'Paul', { schoolId: 2 }),
    account('marc', 'Marc', { isActive: false }), account('rose', 'Rose', { isHead: true }),
  ]
  const isHead = () => schools[0].headId === 'anne'
  const sent = open('/enseignants', {
    'GET session': () => ({ ...anne, isAdministrator: true, isHead: isHead() }), 'GET school': () => isHead() ? headed : tilleuls,
    'GET teachers': () => accounts, 'GET schools': () => schools, 'PUT schools/2': () => { schools = [{ ...schools[0], headId: 'paul' }] },
  })
  await userEvent.click(await screen.findByRole('button', { name: 'Modifier École des Tilleuls' }))
  const head = screen.getByLabelText('Chef d’établissement')
  expect(within(head).getAllByRole('option').map(o => o.textContent)).toEqual(['Choisir une personne', 'Anne Roux', 'Paul Roux'])
  await userEvent.selectOptions(head, 'Paul Roux')
  await press('Enregistrer')
  await waitFor(() => expect(screen.queryByText('7K2M-9QXD')).not.toBeInTheDocument())
  expect(await screen.findByText('Dirigée par Paul Roux, 1 enseignant')).toBeInTheDocument()
  expect(sent).toEqual(['PUT schools/2 {"name":"École des Tilleuls","headId":"paul"}'])
})

it('lets the head alone choose the teacher of a class, among those of the school', async () => {
  const teachers = [colleague('anne', 'Anne', 'Martin'), colleague('zoe', 'Zoé', 'Petit')]
  const sent = open('/classes', { 'GET session': () => ({ ...anne, isHead: true }), 'GET school/teachers': () => teachers })
  await userEvent.click(await screen.findByRole('button', { name: 'Créer une classe' }))
  await userEvent.type(screen.getByLabelText('Nom de la classe'), 'CP A')
  await screen.findByRole('option', { name: 'Zoé Petit' })
  await userEvent.selectOptions(screen.getByLabelText('Enseignant'), 'Zoé Petit')
  await press('Créer la classe')
  await waitFor(() => expect(sent).toEqual(['POST classrooms {"name":"CP A","level":"CP","teacherId":"zoe"}']))
})

it('creates the class of a teacher without asking whose it is', async () => {
  open('/classes', { 'GET session': () => anne })
  await userEvent.click(await screen.findByRole('button', { name: 'Créer une classe' }))
  expect(screen.queryByLabelText('Enseignant')).not.toBeInTheDocument()
})
