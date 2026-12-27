import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import App from '../App'
import type { AssignmentDetail, AssignmentInput, Copy, GradedQuestion, MathsGrading, MathsGradingInput } from '../api'

const json = (body: unknown) => new Response(JSON.stringify(body))
const question = (label: string, change: Partial<GradedQuestion> = {}): GradedQuestion => ({
  label, isStarred: false, isOptional: false, expected: '12/4 = 3', written: '12/4 = 3', finding: 'Expected', isRight: true,
  spot: { pageId: 10, place: { left: 0.1, top: 0.2, width: 0.4, height: 0.1 } }, ...change,
})
const proposal: MathsGrading = {
  questions: [
    question('1a'),
    question('1b', { expected: '3 + 1/4 = 13/4', written: '3 + 1/4 = 3 1/4', finding: 'OtherForm', isRight: null }),
    question('1c', { isStarred: true, isOptional: true, expected: '25 - 8 = 17', written: null, finding: 'NotFound', isRight: false, spot: null }),
  ],
  outside: ['1 + 1 = 2'], right: 1, counted: 2, hasCareBonus: false, score: 4.5, maxScore: 10, isApproved: false,
}
const copy: Copy = { copyId: 100, studentId: 1, firstName: 'Zoé', lastName: 'Test', status: 'Received', reading: 'Checked', score: null, pageIds: [10] }

/** Opens a page of a maths assignment. The server keeps the grading and answers with it. */
function open(path: string, change: Partial<AssignmentDetail> = {}) {
  let grading = proposal
  const sent: { method: string; url: string; body?: MathsGradingInput | AssignmentInput }[] = []
  const detail: AssignmentDetail = {
    assignment: { id: 7, title: 'Maths 1', kind: 'Maths', givenOn: '2026-12-01', maxScore: 10, classroomId: 1, classroomName: 'CE2 A', students: 1, received: 1, isExample: false },
    referenceText: '1a) 12/4 = 3', copies: [copy], unassigned: [], results: null, isReadingPaused: false, areStarsOptional: true,
    questions: [{ label: '1a', isStarred: false, isDoubtful: false }, { label: '1c', isStarred: true, isDoubtful: true }], ...change,
  }
  vi.stubGlobal('fetch', vi.fn(async (url: string, init: RequestInit) => {
    if (url === '/api/session') return json({ id: 'u', firstName: 'Anne', lastName: 'Martin', email: 'anne@ecole.test', isAdministrator: false })
    if (init.method !== 'GET') sent.push({ method: init.method!, url: url.replace('/api/assignments/7', ''), body: init.body ? JSON.parse(init.body as string) as MathsGradingInput : undefined })
    if (url.endsWith('/approval')) grading = { ...grading, isApproved: init.method === 'PUT' }
    else if (url.endsWith('/maths-grading') && init.method === 'PUT') {
      const { hasCareBonus, questions } = JSON.parse(init.body as string) as MathsGradingInput
      grading = { ...grading, hasCareBonus, questions: grading.questions.map(q => ({ ...q, isRight: questions.find(c => c.label === q.label)?.isRight ?? q.isRight })) }
    }
    else if (url.endsWith('/maths-grading') && init.method === 'DELETE') grading = proposal
    if (url.includes('/maths-grading')) return json(grading)
    return init.method === 'GET' ? json(detail) : new Response(null, { status: 204 })
  }))
  render(<MemoryRouter initialEntries={[path]}><App /></MemoryRouter>)
  return sent
}
const gradingPage = '/devoirs/7/copies/1/correction'
const decision = async (label: string, name: string) => within(await screen.findByRole('group', { name: `Question ${label}` })).getByRole('button', { name })

it('leaves the doubtful answers to the teacher before the score is approved', async () => {
  const sent = open(gradingPage)
  expect(await screen.findByText('4,5 / 10')).toBeInTheDocument()
  expect(await decision('1a', 'Juste')).toHaveAttribute('aria-pressed', 'true')
  expect(screen.getByText('Bonne valeur, écrite autrement')).toBeInTheDocument()
  expect(screen.getByText(/1 question à décider/)).toBeInTheDocument()
  expect(screen.getByRole('button', { name: /^Valider/ })).toBeDisabled()

  await userEvent.click(await decision('1b', 'Faux'))
  await waitFor(() => expect(screen.queryByText(/à décider/)).not.toBeInTheDocument())
  await userEvent.click(screen.getByLabelText('1 point pour le soin'))
  await userEvent.click(screen.getByRole('button', { name: /^Valider/ }))
  await waitFor(() => expect(sent.slice(1)).toEqual([
    { method: 'PUT', url: '/students/1/maths-grading', body: { hasCareBonus: false, questions: [{ label: '1b', isRight: false }] } },
    { method: 'PUT', url: '/students/1/maths-grading', body: { hasCareBonus: true, questions: [] } },
    { method: 'PUT', url: '/students/1/maths-grading/approval', body: undefined },
  ]))
  expect(await screen.findByRole('heading', { name: 'Copies de la classe' })).toBeInTheDocument()
})

it('shows an answer on the photo, and what no question or no score takes', async () => {
  open(gradingPage)
  await userEvent.click(await screen.findByRole('button', { name: /^1a/ }))
  await waitFor(() => expect(document.querySelector('mark')).toHaveStyle({ left: '10%', top: '20%' }))
  expect(screen.getByRole('button', { name: /^1c/ })).toBeDisabled()
  expect(screen.getByText('Facultative : ne compte pas dans la note')).toBeInTheDocument()
  expect(screen.getByText(/Hors des questions.*1 \+ 1 = 2/)).toBeInTheDocument()
})

it('starts the grading anew once confirmed', async () => {
  const sent = open(gradingPage)
  await userEvent.click(await decision('1a', 'Faux'))
  await waitFor(async () => expect(await decision('1a', 'Faux')).toHaveAttribute('aria-pressed', 'true'))
  await userEvent.click(screen.getByRole('button', { name: 'Recommencer la correction' }))
  await userEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Recommencer' }))
  await waitFor(async () => expect(await decision('1a', 'Juste')).toHaveAttribute('aria-pressed', 'true'))
  expect(sent.map(s => s.method)).toEqual(['POST', 'PUT', 'DELETE', 'POST'])
})

it('tells the questions it understood, and saves whether the stars are optional', async () => {
  const sent = open('/devoirs/7')
  expect(await screen.findByText(/2 questions à corriger : 1a, 1c\s★/)).toHaveTextContent('Celles avec une étoile sont facultatives.')
  expect(screen.getByText(/Vérifiez la réponse attendue de 1c/)).toBeInTheDocument()
  expect(screen.getByRole('link', { name: 'Corriger la copie de Zoé Test' })).toHaveAttribute('href', gradingPage)
  await userEvent.click(screen.getByRole('button', { name: 'Modifier' }))
  await userEvent.click(screen.getByLabelText('Les questions avec une étoile sont facultatives'))
  await userEvent.click(screen.getByRole('button', { name: 'Enregistrer' }))
  await waitFor(() => expect(sent[0]?.body).toMatchObject({ areStarsOptional: false, kind: 'Maths' }))
})

it('asks for the expected answers when no question was found', async () => {
  open('/devoirs/7', { referenceText: 'Exercice 1', questions: [] })
  await userEvent.click(await screen.findByRole('button', { name: 'Ajouter les réponses' }))
  expect(screen.getByLabelText('Énoncé et réponses attendues')).toHaveValue('Exercice 1')
})

it('shows the average of a maths assignment without the mistakes of dictations', async () => {
  open('/devoirs/7', { results: { average: 7, copies: 1, mistakes: [] } })
  expect(await screen.findByText('7 / 10')).toBeInTheDocument()
  expect(screen.queryByText('Erreurs les plus fréquentes')).not.toBeInTheDocument()
})
