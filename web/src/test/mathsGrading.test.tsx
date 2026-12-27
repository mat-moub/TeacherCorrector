import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import App from '../App'
import type { AssignmentDetail, AssignmentInput, Copy, GradedQuestion, MathsGrading, MathsGradingInput } from '../api'

const json = (body: unknown) => new Response(JSON.stringify(body))
const question = (label: string, change: Partial<GradedQuestion> = {}): GradedQuestion => ({
  label, isStarred: false, isOptional: false, expected: '12/4 = 3', written: '12/4 = 3', finding: 'Expected', isRight: true,
  spot: { pageId: 10, place: { left: 0.1, top: 0.2, width: 0.4, height: 0.1 } }, writtenBeside: null, expectedBeside: null, otherReading: null, ...change,
})
const proposal: MathsGrading = {
  questions: [
    question('1a'),
    question('1b', { expected: '3 + 1/4 = 13/4', written: '3 + 1/4 = 3 1/4', finding: 'OtherForm', isRight: null }),
    question('1c', { isStarred: true, isOptional: true, expected: '25 - 8 = 17', written: null, finding: 'NotFound', isRight: false, spot: null }),
  ],
  outside: ['1 + 1 = 2'], right: 1, counted: 2, hasCareBonus: false, score: 4.5, maxScore: 10, isApproved: false, sheet: null, isSheetSure: true, sheets: [],
}
const copy: Copy = { copyId: 100, studentId: 1, firstName: 'Zoé', lastName: 'Test', status: 'Received', reading: 'Checked', score: null, pageIds: [10] }

/** Opens a page of a maths assignment. The server keeps the grading and answers with it. */
function open(path: string, change: Partial<AssignmentDetail> = {}, proposed = proposal) {
  let grading = proposed
  const sent: { method: string; url: string; body?: MathsGradingInput | AssignmentInput }[] = []
  const detail: AssignmentDetail = {
    assignment: { id: 7, title: 'Maths 1', kind: 'Maths', givenOn: '2026-12-01', maxScore: 10, classroomId: 1, classroomName: 'CE2 A', students: 1, received: 1, isExample: false },
    referenceText: '1a) 12/4 = 3', copies: [copy], unassigned: [], results: null, isReadingPaused: false, areStarsOptional: true,
    questions: [{ sheet: null, label: '1a', isStarred: false, isDoubtful: false }, { sheet: null, label: '1c', isStarred: true, isDoubtful: true }], ...change,
  }
  vi.stubGlobal('fetch', vi.fn(async (url: string, init: RequestInit) => {
    if (url === '/api/session') return json({ id: 'u', firstName: 'Anne', lastName: 'Martin', email: 'anne@ecole.test', isAdministrator: false })
    if (init.method !== 'GET') sent.push({ method: init.method!, url: url.replace('/api/assignments/7', ''), body: init.body ? JSON.parse(init.body as string) as MathsGradingInput : undefined })
    if (url.endsWith('/approval')) grading = { ...grading, isApproved: init.method === 'PUT' }
    else if (url.endsWith('/maths-grading') && init.method === 'PUT') {
      const { hasCareBonus, questions } = JSON.parse(init.body as string) as MathsGradingInput
      grading = { ...grading, hasCareBonus, questions: grading.questions.map(q => ({ ...q, isRight: questions.find(c => c.label === q.label)?.isRight ?? q.isRight })) }
    }
    else if (url.endsWith('/maths-grading') && init.method === 'DELETE') grading = proposed
    else if (url.endsWith('/sheet')) grading = { ...grading, sheet: (JSON.parse(init.body as string) as { sheet: string }).sheet, isSheetSure: true }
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

it('asks for the worksheet that the copy does not tell', async () => {
  const sent = open(gradingPage, {}, { ...proposal, questions: [question('1a')], sheet: 'A', isSheetSure: false, sheets: ['A', 'B'] })
  const sheet = async (name: string) => within(await screen.findByRole('group', { name: 'Fiche de cette copie' })).getByRole('button', { name })
  expect(await sheet('A')).toHaveAttribute('aria-pressed', 'false')
  expect(screen.getByText('Choisissez la fiche de cette copie avant de valider.')).toBeInTheDocument()
  expect(screen.getByRole('button', { name: /^Valider/ })).toBeDisabled()
  await userEvent.click(await sheet('B'))
  await waitFor(async () => expect(await sheet('B')).toHaveAttribute('aria-pressed', 'true'))
  expect(screen.getByRole('button', { name: /^Valider/ })).toBeEnabled()
  expect(sent.at(-1)).toEqual({ method: 'PUT', url: '/students/1/maths-grading/sheet', body: { sheet: 'B' } })

  // Now that the worksheet is known, another one asks first.
  await userEvent.click(await sheet('A'))
  expect(sent.at(-1)?.body).toEqual({ sheet: 'B' })
  await userEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Changer de fiche' }))
  await waitFor(async () => expect(await sheet('A')).toHaveAttribute('aria-pressed', 'true'))
})

it('tells where an answer may have been written', async () => {
  open(gradingPage, {}, { ...proposal, questions: [
    question('1a', { finding: 'Misplaced', isRight: null, expectedBeside: '1b' }),
    question('1b', { finding: 'NotFound', isRight: null, written: null, spot: null, writtenBeside: '1a' }),
    question('1c', { finding: 'NotFound', isRight: null, written: null, spot: null }),
    question('1d', { finding: 'Unnumbered', isRight: null }),
  ] })
  expect(await screen.findByText(/réponse attendue en 1b/)).toBeInTheDocument()
  expect(screen.getByText('Peut-être écrite à côté de 1a')).toBeInTheDocument()
  expect(screen.getByText(/voyez sous les questions/)).toBeInTheDocument()
  expect(screen.getByText(/Réponse sans numéro/)).toBeInTheDocument()
})

it('shows the doubts of the reading that change an answer', async () => {
  open(gradingPage, {}, { ...proposal, questions: [
    question('1a', { isRight: null, otherReading: '12/4\n= 5' }),
    question('1b', { isRight: null, otherReading: '' }),
    question('1c', { isRight: true, otherReading: '12/4 = 5' }),
  ] })
  expect(await screen.findByText('Lecture à confirmer, peut-être : 12/4 ; = 5')).toBeInTheDocument()
  expect(screen.getAllByText(/^Lecture à confirmer/)).toHaveLength(2)
  expect(screen.getByText(/2 questions à décider/)).toBeInTheDocument()
})

it('offers to grade a copy as soon as it is read', async () => {
  open('/devoirs/7', { copies: [{ ...copy, reading: 'Done' }] })
  expect(await screen.findByRole('link', { name: 'Corriger la copie de Zoé Test' })).toHaveAttribute('href', gradingPage)
  expect(screen.getByRole('link', { name: 'Voir la lecture de la copie de Zoé Test' })).toBeInTheDocument()
})

it('lists the questions of each worksheet', async () => {
  open('/devoirs/7', { questions: [{ sheet: 'A', label: '1a', isStarred: false, isDoubtful: false }, { sheet: 'B', label: '1a', isStarred: false, isDoubtful: true }] })
  expect((await screen.findByText('Fiche B :')).parentElement).toHaveTextContent('Fiche B : 1 question à corriger : 1a.')
  expect(screen.getByText(/Vérifiez la réponse attendue de 1a \(fiche B\)/)).toBeInTheDocument()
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
  expect(await screen.findByText(/2 questions à corriger : 1a, 1c\s★/)).toBeInTheDocument()
  expect(screen.getByText('Celles avec une étoile sont facultatives.')).toBeInTheDocument()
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
