import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import App from '../App'
import type { Copy, CopyScore, AssignmentResults, GradedWord, Grading, GradingInput, MistakeCategory } from '../api'
import { findSpot } from '../features/grading/findSpot'
import { nextUncertain, uncertainWords } from '../features/grading/uncertainWords'

const json = (body: unknown) => new Response(JSON.stringify(body))
const copy = (studentId: number, score: CopyScore | null): Copy => ({ copyId: studentId * 100, studentId, firstName: `E${studentId}`, lastName: 'Test', status: 'Received', reading: 'Checked', score, pageIds: [studentId * 10] })

/** The results of the class by number of approved scores. */
const resultsOf: (AssignmentResults | null)[] = [
  null,
  { average: 16.9, copies: 1, mistakes: [{ category: 'Spelling', count: 4 }, { category: 'Agreement', count: 3 }, { category: 'Homophone', count: 2 }, { category: 'Capital', count: 1 }] },
  { average: 15.1, copies: 2, mistakes: [{ category: 'Spelling', count: 5 }] },
]

function proposal(category: MistakeCategory | null, change: Partial<Grading> = {}): Grading {
  return {
    words: [
      { written: 'Le', expected: 'Le', mistake: null, isWithinLength: true, spot: null, reading: null },
      { written: 'cha', expected: 'chat', mistake: { category, isCounted: true }, isWithinLength: true, spot: null, reading: null },
      { written: null, expected: 'dort', mistake: { category: 'Missing', isCounted: false }, isWithinLength: true, spot: null, reading: null },
    ],
    outside: ['Dictée'], textWords: 3, length: 3, hasCareBonus: false, countedMistakes: 1, score: 13.3, maxScore: 20, percent: 67, isApproved: false, ...change,
  }
}

/** Opens the grading of a copy. `classify` answers for the chat model; what the teacher saves is returned. */
function open(classify: () => Promise<Response>, path = '/devoirs/7/copies/1/correction', first?: { proposed: Grading; pageIds: number[]; rewrite?: (position: number, formerText: string, text: string) => Response }) {
  const saved: GradingInput[] = []
  const approved = new Set(['2'])
  const assignment = { id: 7, title: 'Dictée 1', kind: 'Dictation', givenOn: '2026-12-01', maxScore: 20, classroomId: 1, classroomName: 'CE2 A', students: 2, received: 2 }
  vi.stubGlobal('fetch', vi.fn(async (url: string, init: RequestInit) => {
    if (url === '/api/session') return json({ id: 'u', firstName: 'Anne', lastName: 'Martin', email: 'anne@ecole.test', isAdministrator: false })
    if (url.endsWith('/categories')) return classify()
    if (url.includes('/grading/words/')) {
      const { text, formerText } = JSON.parse(init.body as string) as { text: string; formerText: string }
      return first?.rewrite?.(Number(url.split('/').at(-1)), formerText, text) ?? new Response(null, { status: 404 })
    }
    if (url.endsWith('/approval')) {
      const student = url.split('/').at(-3)!
      if (init.method === 'PUT') approved.add(student)
      else approved.delete(student)
      return json(proposal('Spelling', { isApproved: init.method === 'PUT' }))
    }
    if (url.endsWith('/grading') && init.method === 'PUT') {
      const input = JSON.parse(init.body as string) as GradingInput
      saved.push(input)
      const result = proposal('Spelling', { length: input.length, hasCareBonus: input.hasCareBonus, score: 20, percent: 100, countedMistakes: 0 })
      for (const m of input.mistakes) result.words[m.position].mistake = { category: m.category, isCounted: m.isCounted }
      return json(result)
    }
    if (first && url.endsWith('/1/grading')) return json(first.proposed)
    if (url.endsWith('/grading')) return json(proposal(url.includes('/2/') ? 'Spelling' : null, { isApproved: url.includes('/2/') }))
    return json({ assignment, referenceText: 'Le chat dort', copies: [{ ...copy(1, null), ...(first && { pageIds: first.pageIds }) }, copy(2, { value: 16.9, isApproved: true }), copy(3, { value: 12, isApproved: false })], unassigned: [], results: resultsOf[approved.size], areStarsOptional: false, questions: [] })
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

it('gives a copy the room of a large screen, and keeps the lists narrow', async () => {
  open(async () => json(proposal('Spelling')))
  await screen.findByText('13,3 / 20')
  expect(screen.getByRole('main')).not.toHaveClass('max-w-5xl')
  await userEvent.click(screen.getByRole('link', { name: 'Retour au devoir' }))
  expect(screen.getByRole('main')).toHaveClass('max-w-5xl')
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

const uncertain = (number: number, written: string, alternative: string | null, mistake: GradedWord['mistake'] = null): GradedWord =>
  ({ written, expected: 'x', mistake, isWithinLength: true, spot: { pageId: 10, place: null }, reading: { numbers: [number], text: written, alternative, isUncertain: true } })

it('goes through the words read with a doubt, and corrects them without leaving the grading', async () => {
  const proposed = proposal('Spelling')
  proposed.words = [uncertain(0, 'Le', null), ...proposed.words.slice(1), uncertain(2, 'cha', 'chat', { category: 'Spelling', isCounted: true }), uncertain(3, 'noir', null)]
  const rewritten: unknown[] = []
  open(async () => json(proposed), undefined, { proposed, pageIds: [10], rewrite: (...input) => {
    rewritten.push(input)
    const words = [...proposed.words]
    // The correction takes a word away before those that are left to look at.
    words.splice(2, 2, uncertain(2, 'chat', 'cha'))
    return json({ ...proposed, words, score: 20 })
  } })
  expect(await screen.findByText('3 mots incertains à la lecture')).toBeInTheDocument()
  await userEvent.click(screen.getByRole('button', { name: 'Revoir les mots incertains' }))
  await userEvent.click(screen.getByRole('button', { name: 'Garder « Le »' }))
  await userEvent.click(screen.getByRole('button', { name: 'Choisir « chat »' }))
  expect(await screen.findByText('20 / 20')).toBeInTheDocument()
  expect(rewritten).toEqual([[3, 'cha', 'chat']])
  await userEvent.click(screen.getByRole('button', { name: 'Garder « noir »' }))
  expect(screen.queryByRole('region', { name: 'Mot choisi' })).not.toBeInTheDocument()
})

it('corrects the reading of a mistake, and says so when it is refused', async () => {
  const proposed = proposal('Spelling')
  proposed.words[1].reading = { numbers: [1], text: 'cha.', alternative: null, isUncertain: false }
  open(async () => json(proposed), undefined, { proposed, pageIds: [10], rewrite: () => new Response(JSON.stringify({ detail: 'Panne.' }), { status: 409 }) })
  await userEvent.click(await screen.findByRole('button', { name: /^« cha »/ }))
  expect(screen.queryByText(/à la lecture/)).not.toBeInTheDocument()
  await userEvent.click(screen.getByRole('button', { name: 'Corriger la lecture de ce mot' }))
  const field = screen.getByLabelText('L’élève a écrit')
  expect(field).toHaveValue('cha.')
  await userEvent.type(field, 's{Enter}')
  expect(await screen.findByRole('alert')).toHaveTextContent('Panne.')
  expect(field).toHaveValue('cha.s')
  await userEvent.click(screen.getByRole('button', { name: 'Fermer la lecture du mot' }))
  expect(screen.getByRole('region', { name: 'Erreur choisie' })).toBeInTheDocument()
})

it('looks once at a word graded in two parts, and never at one already passed', () => {
  const sure = proposal(null).words[0]
  const both = [uncertain(4, 's’', null), uncertain(4, 'installe', null), uncertain(5, 'ici', null)]
  expect(uncertainWords([sure, ...both])).toEqual([1, 3])
  expect(nextUncertain(both, 0, [uncertain(4, 'sin', null), uncertain(5, 'stalle', null), uncertain(6, 'ici', null)])).toBe(2)
  expect(nextUncertain(both, 2, both)).toBeUndefined()
})

it('looks for a forgotten word between its neighbours, on the page of the one before', () => {
  const place = { left: 0.25, top: 0.25, width: 0.125, height: 0.125 }
  const word = (spot: GradedWord['spot']): GradedWord => ({ written: spot && 'x', expected: 'x', mistake: null, isWithinLength: true, spot, reading: null })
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
})

it('the assignment shows what the scores approved so far say', async () => {
  open(async () => json(proposal(null)), '/devoirs/7')
  const results = within(await screen.findByRole('region', { name: 'Résultats de la classe' }))
  expect(results.getByText('Moyenne provisoire')).toBeInTheDocument()
  expect(results.getByText('16,9 / 20')).toBeInTheDocument()
  expect(results.getByText('1 note validée sur 2')).toBeInTheDocument()

  // The main kinds only, so that the copies stay within reach on a phone.
  expect(results.queryByText('Majuscule')).not.toBeInTheDocument()
  await userEvent.click(results.getByRole('button', { name: 'Voir les 4 types d’erreurs' }))
  expect(results.getByText('Majuscule')).toBeInTheDocument()
  await userEvent.click(results.getByRole('button', { name: 'Voir moins' }))
  expect(results.queryByText('Majuscule')).not.toBeInTheDocument()
})

it('approving a score opens the next copy that waits for it', async () => {
  open(async () => json(proposal('Spelling')))
  await userEvent.click(await screen.findByRole('button', { name: 'Valider la note' }))
  expect(await screen.findByRole('heading', { name: 'E3 Test' })).toBeInTheDocument()
})

it('the results of the class follow each approved score, from one copy to the next', async () => {
  open(async () => json(proposal('Spelling')))
  const results = async () => within(await screen.findByRole('region', { name: 'Résultats de la classe' }))
  expect((await results()).getByText('1 note validée sur 2')).toBeInTheDocument()
  expect((await results()).getByText('16,9 / 20')).toBeInTheDocument()
  await userEvent.click(await screen.findByRole('button', { name: 'Valider la note' }))
  await screen.findByRole('heading', { name: 'E3 Test' })
  expect((await results()).getByText('2 notes validées sur 2')).toBeInTheDocument()
  expect((await results()).getByText('15,1 / 20')).toBeInTheDocument()
})

it('a reopened score leaves the results of the class at once', async () => {
  open(async () => json(proposal('Spelling')), '/devoirs/7/copies/2/correction')
  await userEvent.click(await screen.findByRole('button', { name: 'Modifier la note' }))
  expect(await screen.findByText('0 note validée sur 2')).toBeInTheDocument()
  expect(screen.queryByText('16,9 / 20')).not.toBeInTheDocument()
})

it('an approved score is locked until it is reopened', async () => {
  open(async () => json(proposal('Spelling')), '/devoirs/7/copies/2/correction')
  expect(await screen.findByText('Note validée')).toBeInTheDocument()
  expect(screen.getByLabelText('+1 pour le soin')).toBeDisabled()
  await userEvent.click(screen.getByRole('button', { name: 'Modifier la note' }))
  expect(await screen.findByRole('button', { name: 'Valider la note' })).toBeEnabled()
  expect(screen.getByLabelText('+1 pour le soin')).toBeEnabled()
})
