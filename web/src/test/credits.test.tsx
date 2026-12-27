import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import App from '../App'
import type { AssignmentDetail, Credits, Teacher } from '../api'

const json = (body: unknown) => new Response(JSON.stringify(body))
const credits = (remaining: number): Credits => ({ remaining, total: 1000, renewsOn: '2026-12-28', inSchool: null })

/** Opens a page of the application. What is posted is returned. */
function open(path: string, answers: Record<string, () => unknown>, isAdministrator = false) {
  const sent: { url: string; body: unknown }[] = []
  vi.stubGlobal('fetch', vi.fn(async (url: string, init: RequestInit) => {
    if (url === '/api/session') return json({ id: 'u', firstName: 'Anne', lastName: 'Martin', email: 'anne@ecole.test', isAdministrator })
    if (init.method === 'POST') {
      sent.push({ url, body: JSON.parse(init.body as string) })
      return new Response(null, { status: 204 })
    }
    return json(answers[url]?.() ?? [])
  }))
  render(<MemoryRouter initialEntries={[path]}><App /></MemoryRouter>)
  return sent
}

it('shows the teacher their credits, never as money', async () => {
  open('/compte', { '/api/credits': () => credits(420) })
  expect(await screen.findByText('420 crédits restants sur 1000')).toBeInTheDocument()
  expect(screen.getByText('Nouveaux crédits le 28 décembre 2026.')).toBeInTheDocument()
  expect(document.body).not.toHaveTextContent(/€|euro/i)
})

it('sums the credits up below the work of the day', async () => {
  const guide = { stepsDone: 0, isHidden: false, followed: null }
  open('/', { '/api/credits': () => credits(420), '/api/guides': () => ({ dictation: guide, classroom: guide }), '/api/home': () => ({ tasks: [], copiesBeingRead: 0, hasCopies: false, classrooms: [] }) })
  expect(await screen.findByText('420 crédits IA')).toBeInTheDocument()
  expect(screen.getByText('Nouveaux crédits lundi 28 décembre')).toBeInTheDocument()
})

it('tells what stops without credit', async () => {
  open('/compte', { '/api/credits': () => credits(0) })
  expect(await screen.findByText(/Plus de crédit cette semaine/)).toBeInTheDocument()
})

it('lets the administrator add credits to a teacher', async () => {
  let remaining = 0
  const teacher = (): Teacher => ({ id: 't', firstName: 'Paul', lastName: 'Roux', email: 'paul@ecole.test', isActive: true, isAdministrator: false, schoolId: null, isHead: false, isConfirmed: true, classrooms: 1, credits: credits(remaining) })
  const sent = open('/enseignants', { '/api/teachers': () => [teacher()] }, true)
  await userEvent.click(await screen.findByRole('button', { name: 'Attribuer des crédits à Paul Roux' }))
  await userEvent.clear(screen.getByLabelText('Crédits à ajouter'))
  await userEvent.type(screen.getByLabelText('Crédits à ajouter'), '200')
  remaining = 200
  await userEvent.click(screen.getByRole('button', { name: 'Attribuer' }))
  expect(await screen.findByText('200 crédits restants sur 1000 cette semaine')).toBeInTheDocument()
  await waitFor(() => expect(sent).toEqual([{ url: '/api/teachers/t/credits', body: { credits: 200 } }]))
})

it('says why copies are not being read', async () => {
  const detail: AssignmentDetail = {
    assignment: { id: 7, title: 'Dictée 1', kind: 'Dictation', givenOn: '2026-12-01', maxScore: 20, classroomId: 1, classroomName: 'CE2 A', students: 1, received: 1, isExample: false },
    referenceText: 'Le chat dort.', unassigned: [], results: null, isReadingPaused: true, areStarsOptional: false, questions: [],
    copies: [{ copyId: 1, studentId: 1, firstName: 'Zoé', lastName: 'Bernard', status: 'Received', reading: 'Pending', score: null, pageIds: [3] }],
  }
  open('/devoirs/7', { '/api/assignments/7': () => detail })
  expect(await screen.findByText(/La lecture des copies est en attente/)).toBeInTheDocument()
  expect(screen.getByText('En attente de crédits')).toBeInTheDocument()
  expect(screen.queryByText('Lecture en cours…')).not.toBeInTheDocument()
})
