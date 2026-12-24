import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import App from '../App'
import type { ClassDashboard, ClassroomSummary, DictationAverage, Guides, Home, HomeTask } from '../api'

const json = (body: unknown) => new Response(JSON.stringify(body))
const average = (assignmentId: number, value: number): DictationAverage => ({ assignmentId, title: `Dictée ${assignmentId}`, givenOn: `2026-12-0${assignmentId}`, average: value, copies: 20, received: 20 })
const task = (change: Partial<HomeTask>): HomeTask => ({ kind: 'Assign', copies: 2, assignmentId: 7, assignmentTitle: 'Dictée 1', classroomName: 'CE2 A', studentId: null, otherAssignments: 0, ...change })
const ce2: ClassroomSummary = { id: 1, name: 'CE2 A', level: 'CE2', teacherName: 'Anne Martin', isMine: true, students: 24, averages: [average(1, 12.4), average(2, 14.2)] }
const guides = (dictation: number, classroom: number, isHidden = false): Guides => ({ dictation: { stepsDone: dictation, isHidden, followed: null }, classroom: { stepsDone: classroom, isHidden, followed: null } })
const empty: Home = { tasks: [], copiesBeingRead: 0, hasCopies: false, classrooms: [] }

/** Opens a page of the application. Anything not in `answers` answers an empty list. */
function open(path: string, answers: Record<string, unknown>, isHead = false) {
  vi.stubGlobal('fetch', vi.fn(async (url: string, init: RequestInit) => {
    if (url === '/api/session') return json({ id: 'u', firstName: 'Anne', lastName: 'Martin', email: 'anne@ecole.test', isAdministrator: false, isHead })
    if (url === '/api/credits') return json({ remaining: 862, total: 1000, renewsOn: '2026-12-28', inSchool: null })
    if (url === '/api/school' && !answers[url]) return new Response(null, { status: 204 })
    if (url === '/api/guides') return json(answers[url] ?? guides(4, 3))
    return init.method === 'GET' ? json(answers[url] ?? []) : new Response(null, { status: 204 })
  }))
  render(<MemoryRouter initialEntries={[path]}><App /></MemoryRouter>)
}

it('shows what is waiting, and leads to the first copy of each kind', async () => {
  open('/', { '/api/home': { ...empty, hasCopies: true, copiesBeingRead: 1, classrooms: [ce2], tasks: [
    task({}), task({ kind: 'Check', copies: 1, studentId: 3 }), task({ kind: 'Grade', copies: 9, studentId: 4, otherAssignments: 1 }), task({ kind: 'Send' }),
  ] } })
  expect(await screen.findByRole('heading', { name: 'Bonjour Anne' })).toBeInTheDocument()
  const links = ['Attribuer', 'Vérifier', 'Corriger', 'Envoyer'].map(name => screen.getByRole('link', { name: `${name}, Dictée 1, CE2 A` }).getAttribute('href'))
  expect(links).toEqual(['/devoirs/7', '/devoirs/7/copies/3', '/devoirs/7/copies/4/correction', '/envoi?devoir=7'])
  expect(screen.getByText('copie à vérifier')).toBeInTheDocument()
  expect(screen.getByText('Dictée 1, CE2 A et 1 autre devoir')).toBeInTheDocument()
  expect(screen.getByText('1 copie en cours de lecture…')).toBeInTheDocument()
  expect(screen.getByRole('link', { name: 'CE2 A' })).toHaveAttribute('href', '/classes/1')
  expect(screen.getByText('Dictée 2, 2 décembre 2026 : 14,2 sur 20')).toBeInTheDocument()
})

it('asks for the dictated text on the page of the assignment', async () => {
  open('/', { '/api/home': { ...empty, hasCopies: true, tasks: [task({ kind: 'Grade' })] } })
  expect(await screen.findByRole('link', { name: 'Corriger, Dictée 1, CE2 A' })).toHaveAttribute('href', '/devoirs/7')
})

it('says what comes next when nothing is waiting', async () => {
  open('/', { '/api/home': { ...empty, hasCopies: true, classrooms: [ce2] } })
  expect(await screen.findByText('Aucune copie ne vous attend.')).toBeInTheDocument()
  expect(screen.getByRole('link', { name: 'Préparer un devoir' })).toHaveAttribute('href', '/devoirs')
})

it('presents each feature the first day, then goes back to them where the teacher left', async () => {
  open('/', { '/api/home': empty, '/api/guides': guides(0, 2) })
  expect(await screen.findByRole('heading', { name: 'Bienvenue Anne' })).toBeInTheDocument()
  expect(screen.getByRole('link', { name: 'Commencer : Corriger une dictée' })).toHaveAttribute('href', '/parcours/dictee')
  expect(screen.getByRole('link', { name: 'Continuer : Suivre ma classe' })).toHaveAttribute('href', '/parcours/classe')
  expect(screen.getByText('Étape 3 sur 3')).toBeInTheDocument()
  expect(screen.getByRole('link', { name: 'Saisir le code de l’école' })).toHaveAttribute('href', '/compte')
  expect(screen.queryByRole('heading', { name: 'À faire' })).not.toBeInTheDocument()
})

it('keeps an unfinished guide below the work of the day, until it is hidden', async () => {
  open('/', { '/api/home': { ...empty, hasCopies: true }, '/api/guides': guides(4, 1) })
  expect(await screen.findByRole('link', { name: 'Continuer : Suivre ma classe' })).toBeInTheDocument()
  expect(screen.queryByText('Corriger une dictée')).not.toBeInTheDocument()
  expect(screen.queryByText(/Saisir le code/)).not.toBeInTheDocument()
})

it('shows the usual home the first day when the guides are hidden', async () => {
  open('/', { '/api/home': empty, '/api/guides': guides(0, 0, true) })
  expect(await screen.findByText('Vous n’avez pas encore de classe.')).toBeInTheDocument()
  expect(screen.queryByText('Suivre ma classe')).not.toBeInTheDocument()
})

it('shows the head the classes of the school, and the code while nobody has joined', async () => {
  open('/', { '/api/home': { ...empty, classrooms: [{ ...ce2, isMine: false, teacherName: 'Paul Roux' }] } }, true)
  expect(await screen.findByRole('heading', { name: 'Classes de l’école' })).toBeInTheDocument()
  expect(screen.getByText('Paul Roux')).toBeInTheDocument()
  expect(screen.queryByRole('heading', { name: 'Mes classes' })).not.toBeInTheDocument()
  expect(screen.getByRole('link', { name: 'Voir le code' })).toHaveAttribute('href', '/enseignants')
})

const dashboard: ClassDashboard = {
  classroom: { id: 1, name: 'CE2 A', level: 'CE2', teacherId: 'u', teacherName: 'Anne Martin', students: 3, assignments: 6, isExample: false },
  gradedDictations: 6, dictations: [average(1, 12.4), average(2, 14.2)],
  mistakes: [{ category: 'Agreement', count: 86 }, { category: 'Participle', count: 12 }],
  students: [
    { id: 1, firstName: 'Zoé', lastName: 'Bernard', latest: 16.5, average: 12.1, frequentMistake: 'Agreement' },
    { id: 2, firstName: 'Lina', lastName: 'Colin', latest: null, average: 15, frequentMistake: 'Participle' },
    { id: 3, firstName: 'Malo', lastName: 'Faure', latest: null, average: null, frequentMistake: null },
  ],
}
const names = () => screen.getAllByRole('rowheader').map(h => h.textContent.split(' ')[0])

it('shows what the scores say about the class and its pupils', async () => {
  open('/classes/1', { '/api/classrooms/1/dashboard': dashboard })
  expect(await screen.findByText('3 élèves, 6 dictées corrigées')).toBeInTheDocument()
  expect(screen.getByRole('link', { name: 'Dictée 2, 2 décembre 2026 : 14,2 sur 20' })).toHaveAttribute('href', '/devoirs/2')
  expect(screen.getAllByText('Accord')[0]).toBeInTheDocument()
  expect(screen.getByText('86')).toBeInTheDocument()
  expect(screen.queryByText(/provisoire/)).not.toBeInTheDocument()
  const lina = within(screen.getByRole('row', { name: /Colin/ }))
  expect(lina.getByText('Pas de note')).toBeInTheDocument()
  expect(lina.getByText('15')).toBeInTheDocument()

  expect(names()).toEqual(['Bernard', 'Colin', 'Faure'])
  await userEvent.selectOptions(screen.getByLabelText('Trier par'), 'Moyenne')
  expect(names()).toEqual(['Colin', 'Bernard', 'Faure'])
})

it('says that the last average is provisional while copies are left to grade', async () => {
  open('/classes/1', { '/api/classrooms/1/dashboard': { ...dashboard, dictations: [average(1, 12.4), { ...average(2, 14.2), copies: 3, received: 24 }] } })
  expect(await screen.findByText(/^Dernière moyenne provisoire : 3 notes sur 24/)).toBeInTheDocument()
  expect(screen.getByRole('link', { name: 'Voir la dictée' })).toHaveAttribute('href', '/devoirs/2')
})

it('hides the results until a score is approved', async () => {
  open('/classes/1', { '/api/classrooms/1/dashboard': { ...dashboard, gradedDictations: 0, dictations: [], mistakes: [], students: dashboard.students.map(s => ({ ...s, latest: null, average: null, frequentMistake: null })) } })
  expect(await screen.findByText(/apparaîtront ici avec la première note validée/)).toBeInTheDocument()
  expect(screen.queryByText('Pas de note')).not.toBeInTheDocument()
  expect(screen.queryByLabelText('Trier par')).not.toBeInTheDocument()
})

it('deletes a pupil only once this is confirmed', async () => {
  open('/classes/1', { '/api/classrooms/1/dashboard': dashboard })
  await userEvent.click(await screen.findByRole('button', { name: 'Modifier Zoé Bernard' }))
  await userEvent.click(screen.getByRole('button', { name: 'Supprimer l’élève' }))
  const deletions = () => vi.mocked(fetch).mock.calls.filter(([, init]) => init!.method === 'DELETE').map(([url]) => url)
  expect(screen.getByRole('dialog', { name: 'Supprimer Zoé Bernard ?' })).toHaveTextContent('Toutes ses copies seront supprimées')
  expect(deletions()).toEqual([])
  await userEvent.click(screen.getByRole('button', { name: 'Supprimer l’élève' }))
  await waitFor(() => expect(deletions()).toEqual(['/api/students/1']))
})
