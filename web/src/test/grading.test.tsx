import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import App from '../App'
import type { Copy, CopyScore, GradedWord, Grading, GradingInput, MistakeCategory } from '../api'
import { findSpot } from '../features/grading/findSpot'

const json = (body: unknown) => new Response(JSON.stringify(body))
const copy = (studentId: number, score: CopyScore | null): Copy => ({ copyId: studentId * 100, studentId, firstName: `E${studentId}`, lastName: 'Test', status: 'Received', reading: 'Checked', score, pageIds: [studentId * 10] })

function proposal(category: MistakeCategory | null, change: Partial<Grading> = {}): Grading {
  return {
    words: [
      { written: 'Le', expected: 'Le', mistake: null, isWithinLength: true, spot: null },
      { written: 'cha', expected: 'chat', mistake: { category, isCounted: true }, isWithinLength: true, spot: null },
      { written: null, expected: 'dort', mistake: { category: 'Missing', isCounted: false }, isWithinLength: true, spot: null },
    ],
    outside: ['Dictée'], textWords: 3, length: 3, hasCareBonus: false, countedMistakes: 1, score: 13.3, maxScore: 20, percent: 67, isApproved: false, ...change,
  }
}

/** Opens the grading of a copy. `classify` answers for the chat model; what the teacher saves is returned. */
function open(classify: () => Promise<Response>, path = '/devoirs/7/copies/1/correction', first?: { proposed: Grading; pageIds: number[] }) {
  const saved: GradingInput[] = []
  const assignment = { id: 7, title: 'Dictée 1', kind: 'Dictation', givenOn: '2026-12-01', maxScore: 20, classroomId: 1, classroomName: 'CE2 A', students: 2, received: 2 }
  vi.stubGlobal('fetch', vi.fn(async (url: string, init: RequestInit) => {
    if (url === '/api/session') return json({ id: 'u', firstName: 'Anne', lastName: 'Martin', email: 'anne@ecole.test', isAdministrator: false })
    if (url.endsWith('/categories')) return classify()
    if (url.endsWith('/approval')) return json(proposal('Spelling', { isApproved: init.method === 'PUT' }))
    if (url.endsWith('/grading') && init.method === 'PUT') {
      const input = JSON.parse(init.body as string) as GradingInput
      saved.push(input)
      const result = proposal('Spelling', { length: input.length, hasCareBonus: input.hasCareBonus, score: 20, percent: 100, countedMistakes: 0 })
      for (const m of input.mistakes) result.words[m.position].mistake = { category: m.category, isCounted: m.isCounted }
      return json(result)
    }
    if (first && url.endsWith('/1/grading')) return json(first.proposed)
    if (url.endsWith('/grading')) return json(proposal(url.includes('/2/') ? 'Spelling' : null, { isApproved: url.includes('/2/') }))
    return json({ assignment, referenceText: 'Le chat dort', copies: [{ ...copy(1, null), ...(first && { pageIds: first.pageIds }) }, copy(2, { value: 16.9, isApproved: true }), copy(3, { value: 12, isApproved: false })], unassigned: [] })
  }))
  render(<MemoryRouter initialEntries={[path]}><App /></MemoryRouter>)
  return saved
}

it('shows the score before the kinds of mistakes, then saves what the teacher changes', async () => {
  // Ready before the screen asks: it shows that it is searching a moment before the request leaves.
  let answer: (response: Response) => void = () => {}
  const answered = new Promise<Response>(resolve => { answer = resolve })
  const saved = open(() => answered)
  expect(await screen.findByText('13,3 / 20')).toBeInTheDocument()
  expect(screen.getByText('1 mot oublié')).toBeInTheDocument()
  expect(screen.getByText(/Recherche du type/)).toBeInTheDocument()

  answer(json(proposal('Spelling')))
  await userEvent.click(await screen.findByRole('button', { name: '« cha », au lieu de « chat », Orthographe, compte' }))
  await userEvent.click(screen.getByLabelText('Compter cette erreur'))
  expect(await screen.findByText('20 / 20')).toBeInTheDocument()
  await userEvent.click(screen.getByLabelText('+1 pour le soin'))
  const length = screen.getByLabelText('Nombre de mots demandés à l’élève')
  await userEvent.clear(length)
  await userEvent.type(length, '2{Enter}')
  expect(await screen.findByText('2 mots, 0 erreur comptée, +1 pour le soin')).toBeInTheDocument()
  expect(saved).toEqual([
    { length: 3, hasCareBonus: false, mistakes: [{ position: 1, category: 'Spelling', isCounted: false }] },
    { length: 3, hasCareBonus: true, mistakes: [] },
    { length: 2, hasCareBonus: true, mistakes: [] },
  ])
})

it('changes the kind of a mistake with one tap on its letter', async () => {
  const saved = open(async () => json(proposal('Spelling')))
  await userEvent.click(await screen.findByRole('button', { name: /^« cha ».*Orthographe/ }))
  expect(screen.getByRole('button', { name: 'Orthographe' })).toHaveAttribute('aria-pressed', 'true')
  await userEvent.click(screen.getByRole('button', { name: 'Orthographe' }))
  await userEvent.click(screen.getByRole('button', { name: 'Homophone' }))
  expect(await screen.findByRole('button', { name: /^« cha ».*Homophone/ })).toBeInTheDocument()
  expect(saved).toEqual([{ length: 3, hasCareBonus: false, mistakes: [{ position: 1, category: 'Homophone', isCounted: true }] }])
})

it('shows the chosen mistake on the photo of its page', async () => {
  const proposed = proposal('Spelling')
  proposed.words[0].spot = { pageId: 10, place: { left: 0.125, top: 0.5, width: 0.125, height: 0.0625 } }
  proposed.words[1].spot = { pageId: 11, place: { left: 0.25, top: 0.25, width: 0.125, height: 0.0625 } }
  open(async () => json(proposed), undefined, { proposed, pageIds: [10, 11] })
  const mistake = await screen.findByRole('button', { name: /^« cha »/ })
  const mark = () => screen.getByRole('img').parentElement!.querySelector('mark')
  expect(screen.getByRole('img', { name: 'Copie de E1 Test, page 1' })).toBeInTheDocument()
  expect(mark()).toBeNull()

  await userEvent.click(mistake)
  expect(screen.getByRole('img', { name: 'Copie de E1 Test, page 2' })).toBeInTheDocument()
  expect(mark()).toHaveStyle({ left: '25%', top: '25%' })
  await userEvent.click(screen.getByRole('button', { name: 'Page précédente' }))
  expect(mark()).toBeNull()

  await userEvent.click(screen.getByRole('button', { name: 'Page suivante' }))
  expect(mark()).not.toBeNull()
  await userEvent.click(mistake)
  expect(mark()).toBeNull()
})

it('looks for a forgotten word between its neighbours, on the page of the one before', () => {
  const place = { left: 0.25, top: 0.25, width: 0.125, height: 0.125 }
  const word = (spot: GradedWord['spot']): GradedWord => ({ written: spot && 'x', expected: 'x', mistake: null, isWithinLength: true, spot })
  const next = { ...place, left: 0.5 }
  expect(findSpot([word({ pageId: 1, place }), word(null), word({ pageId: 1, place: next })], 1))
    .toEqual({ pageId: 1, spot: { place: { ...place, width: 0.375 }, isExact: false } })
  expect(findSpot([word({ pageId: 1, place }), word(null), word({ pageId: 2, place: next })], 1)).toEqual({ pageId: 1, spot: { place, isExact: false } })
  expect(findSpot([word({ pageId: 1, place: null }), word({ pageId: 2, place })], 0)).toEqual({ pageId: 1, spot: undefined })
  expect(findSpot([word(null)], 0)).toBeUndefined()
})

it('keeps the grading usable when the kinds are not found, and tries again', async () => {
  let category: MistakeCategory | null = null
  const saved = open(async () => json(proposal(category)))
  await userEvent.click(await screen.findByRole('button', { name: /type à préciser/ }))
  category = 'Spelling'
  await userEvent.click(await screen.findByRole('button', { name: 'Réessayer' }))
  expect(await screen.findByRole('button', { name: /^« cha ».*Orthographe/ })).toBeInTheDocument()

  const length = screen.getByLabelText('Nombre de mots demandés à l’élève')
  await userEvent.clear(length)
  await userEvent.type(length, '9{Enter}')
  expect(length).toHaveValue(3)
  expect(saved).toEqual([])
})

it('the assignment offers to grade a checked copy, or shows its score', async () => {
  open(async () => json(proposal(null)), '/devoirs/7')
  expect(await screen.findByRole('link', { name: 'Corriger la copie de E1 Test' })).toHaveAttribute('href', '/devoirs/7/copies/1/correction')
  expect(screen.getByRole('link', { name: 'Revoir la note validée de E2 Test, 16,9 / 20' })).toBeInTheDocument()
  expect(screen.getByRole('link', { name: 'Valider la note de E3 Test, 12 / 20 proposé' })).toBeInTheDocument()
  expect(screen.getByText('1 note validée sur 2')).toBeInTheDocument()
})

it('approving a score opens the next copy that waits for it', async () => {
  open(async () => json(proposal('Spelling')))
  await userEvent.click(await screen.findByRole('button', { name: 'Valider la note' }))
  expect(await screen.findByRole('heading', { name: 'E3 Test' })).toBeInTheDocument()
})

it('an approved score is locked until it is reopened', async () => {
  open(async () => json(proposal('Spelling')), '/devoirs/7/copies/2/correction')
  expect(await screen.findByText('Note validée')).toBeInTheDocument()
  expect(screen.getByLabelText('+1 pour le soin')).toBeDisabled()
  await userEvent.click(screen.getByRole('button', { name: 'Modifier la note' }))
  expect(await screen.findByRole('button', { name: 'Valider la note' })).toBeEnabled()
  expect(screen.getByLabelText('+1 pour le soin')).toBeEnabled()
})
