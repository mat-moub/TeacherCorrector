import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import App from '../App'
import type { AssignmentDetail, Classroom, FollowedDictation, Guides } from '../api'

const json = (body: unknown) => new Response(JSON.stringify(body))
const real: FollowedDictation = { assignmentId: 7, title: 'Dictée 1', classroomName: 'CE2 A', textWords: 26, isExample: false, studentId: null, isReading: false }
const example: FollowedDictation = { ...real, assignmentId: 9, title: 'Dictée d’exemple', classroomName: 'Classe d’exemple', isExample: true, studentId: 3 }
const state = (stepsDone: number, followed: FollowedDictation | null = null, classroom: Guides['classroom'] = { stepsDone: 0, isHidden: false, followed: null }): Guides =>
  ({ dictation: { stepsDone, isHidden: false, followed }, classroom })
const ce2: Classroom = { id: 1, name: 'CE2 A', level: 'CE2', teacherId: 'u', teacherName: 'Anne Martin', students: 0, assignments: 0, isExample: false }

/** Opens a page of the application. `change` receives what is sent, to answer differently afterwards. What was sent is returned. */
function open(path: string, start: Guides, change: (request: string) => Guides | undefined = () => undefined, classrooms: Classroom[] = []) {
  const sent: string[] = []
  let guides = start
  vi.stubGlobal('fetch', vi.fn(async (url: string, init: RequestInit) => {
    const address = url.replace('/api/', '')
    if (address === 'session') return json({ id: 'u', firstName: 'Anne', lastName: 'Martin', email: 'anne@ecole.test', isAdministrator: false, isHead: false })
    if (init.method !== 'GET') {
      sent.push(`${init.method} ${address}`)
      guides = change(sent.at(-1)!) ?? guides
      return address === 'assignments' ? json({ id: 7 }) : new Response(null, { status: 204 })
    }
    if (address === 'guides') return json(guides)
    if (address === 'home') return json({ tasks: [], copiesBeingRead: 0, hasCopies: false, classrooms: [] })
    if (address === 'credits') return json({ remaining: 1000, total: 1000, renewsOn: '2026-12-28', inSchool: null })
    if (address === 'classrooms') return json(classrooms)
    if (/^assignments\/\d+$/.test(address)) {
      const detail: AssignmentDetail = {
        assignment: { id: 9, title: 'Dictée d’exemple', kind: 'Dictation', givenOn: '2026-12-23', maxScore: 20, classroomId: 2, classroomName: 'Classe d’exemple', students: 0, received: 0, isExample: true },
        referenceText: 'Le chat dort.', copies: [], unassigned: [], results: null, isReadingPaused: false, areStarsOptional: false, questions: [],
      }
      return json(detail)
    }
    return json([])
  }))
  render(<MemoryRouter initialEntries={[path]}><App /></MemoryRouter>)
  return sent
}

const current = () => within(screen.getAllByRole('listitem').find(item => item.getAttribute('aria-current') === 'step')!)

it('starts a dictation with the class it needs', async () => {
  const sent = open('/parcours/dictee', state(0))
  expect(await screen.findByText('Étape 1 sur 4')).toBeInTheDocument()
  await userEvent.click(await screen.findByRole('button', { name: 'Créer ma classe' }))
  await userEvent.type(screen.getByLabelText('Nom de la classe'), 'CE2 A')
  await userEvent.click(screen.getByRole('button', { name: 'Créer la classe' }))
  await waitFor(() => expect(sent).toEqual(['POST classrooms']))
})

it('goes on by itself once the dictation is prepared', async () => {
  open('/parcours/dictee', state(0), request => request === 'POST assignments' ? state(1, real) : undefined, [ce2, { ...ce2, id: 2, name: 'Classe d’exemple', isExample: true }])
  await userEvent.click(await screen.findByRole('button', { name: 'Préparer la dictée' }))
  expect(within(screen.getByLabelText('Classe')).getAllByRole('option').map(o => o.textContent)).toEqual(['CE2 A'])
  await userEvent.type(screen.getByLabelText('Titre'), 'Dictée 1')
  await userEvent.click(screen.getByRole('button', { name: 'Créer le devoir' }))
  expect(await screen.findByText('Étape 2 sur 4')).toBeInTheDocument()
  expect(screen.getByText('Dictée 1, CE2 A, texte de 26 mots')).toBeInTheDocument()
  expect(current().getByRole('link', { name: 'Photographier les copies' })).toHaveAttribute('href', '/envoi?devoir=7')
})

it('tries the example, follows it, then makes room for the real copies', async () => {
  const sent = open('/parcours/dictee', state(1, real), request => request.startsWith('POST') ? state(4, example) : state(1, real))
  await userEvent.click(await screen.findByRole('button', { name: 'Utiliser l’exemple' }))
  expect(await screen.findByText('Vous savez corriger une dictée.')).toBeInTheDocument()
  await userEvent.click(screen.getByRole('button', { name: 'Passer à mes copies' }))
  expect(await screen.findByText('Étape 2 sur 4')).toBeInTheDocument()
  expect(sent).toEqual(['POST guides/example', 'DELETE guides/example'])
})

it('leads to the copy waiting for each step', async () => {
  open('/parcours/dictee', state(2, example))
  expect(await screen.findByRole('link', { name: 'Vérifier une copie' })).toHaveAttribute('href', '/devoirs/9/copies/3')
})

it('leads to the copy to grade', async () => {
  open('/parcours/dictee', state(3, example))
  expect(await screen.findByRole('link', { name: 'Corriger une copie' })).toHaveAttribute('href', '/devoirs/9/copies/3/correction')
})

it('waits for the copies being read', async () => {
  open('/parcours/dictee', state(2, { ...real, isReading: true }))
  expect(await screen.findByText('Les copies sont en cours de lecture…')).toBeInTheDocument()
  expect(screen.queryByRole('link', { name: /Vérifier/ })).not.toBeInTheDocument()
})

it('goes along on the real screens until the teacher leaves it', async () => {
  open('/parcours/dictee', state(2, { ...example, studentId: null }))
  await userEvent.click(await screen.findByRole('link', { name: 'Voir les copies' }))
  const strip = await screen.findByRole('complementary', { name: 'Parcours en cours' })
  expect(strip).toHaveTextContent('Étape 3 sur 4. Choisissez une copie, puis « Vérifier ».')
  await userEvent.click(within(strip).getByRole('button', { name: 'Quitter' }))
  expect(screen.queryByRole('complementary', { name: 'Parcours en cours' })).not.toBeInTheDocument()
})

it('follows nobody who did not open a guide', async () => {
  open('/devoirs/9', state(2, example))
  expect(await screen.findByRole('heading', { name: 'Dictée d’exemple' })).toBeInTheDocument()
  expect(screen.queryByRole('complementary', { name: 'Parcours en cours' })).not.toBeInTheDocument()
  expect(screen.queryByRole('link', { name: /Envoyer des copies/ })).not.toBeInTheDocument()
})

it('hides a guide', async () => {
  const sent = open('/parcours/classe', state(0))
  await userEvent.click(await screen.findByRole('button', { name: 'Masquer ce parcours' }))
  expect(await screen.findByRole('heading', { name: 'Bienvenue Anne' })).toBeInTheDocument()
  expect(sent).toEqual(['DELETE guides/classroom'])
})

it('takes the teacher from the class to its results', async () => {
  const followed = { id: 1, name: 'CE2 A', students: 24 }
  open('/parcours/classe', state(0, null, { stepsDone: 1, isHidden: false, followed: { ...followed, students: 0 } }),
    request => request === 'POST classrooms/1/students' ? state(0, null, { stepsDone: 2, isHidden: false, followed }) : undefined)
  await userEvent.click(await screen.findByRole('button', { name: 'Ajouter les élèves' }))
  await userEvent.type(screen.getByLabelText('Un élève par ligne'), 'Zoé Bernard')
  await userEvent.click(screen.getByRole('button', { name: 'Ajouter 1 élève' }))
  expect(await screen.findByText('Étape 3 sur 3')).toBeInTheDocument()
  expect(screen.getByText('24 élèves')).toBeInTheDocument()
  expect(current().getByRole('link', { name: 'Corriger une dictée' })).toHaveAttribute('href', '/parcours/dictee')
})
