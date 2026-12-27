import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { describe, expect, it, vi } from 'vitest'
import App from '../App'
import type { AssignmentDetail, AssignmentKind, MathsGrading, PageReading, PageZone } from '../api'
import { numberWords, replaceWord } from '../features/checking/words'
import { numbered } from '../features/frames'
import { areSame, countToRead, roleOf, withFreshZone, zonesOf } from '../features/zones'

const zone = (kind: PageZone['kind'], exercise: string | null, top: number): PageZone => ({ kind, exercise, place: { left: 0.1, top, width: 0.5, height: 0.2 } })
const sheet = zone('BlankSheet', null, 0.1)
const second = zone('Answers', '2', 0.4)
const third = zone('Answers', '3', 0.7)

describe('the zones of a page', () => {
  it('are read again only when they change and hold something to read', () => {
    const moved = { ...second, place: { ...second.place, height: 0.25 } }
    expect(countToRead([sheet, second], [second, sheet])).toBe(0)
    expect(countToRead([sheet, second], [sheet, moved, third])).toBe(2)
    expect(countToRead([sheet, second], [sheet, { ...second, kind: 'Around' }])).toBe(0)
    expect(areSame([sheet, second], [second, sheet])).toBe(true)
    expect(areSame([sheet, second], [sheet, moved])).toBe(false)
  })
  it('keep their number while others come and go', () => {
    const drafts = numbered([sheet, second, third]).filter(d => d.id !== 1)
    expect(withFreshZone(drafts).at(-1)!.id).toBe(3)
    expect(withFreshZone([])[0].id).toBe(0)
    expect(zonesOf(drafts)).toEqual([sheet, third])
  })
  it('are told apart as the teacher does', () => {
    expect((['Answers', 'FilledSheet', 'BlankSheet', 'OtherSheet', 'Around'] as const).map(kind => roleOf(zone(kind, null, 0)))).toEqual(['Answers', 'Answers', 'BlankSheet', 'Around', 'Around'])
  })
  it('keep the words corrected by the teacher', () => {
    const page = numberWords([[{ text: '3', alternative: null, isDoubtful: true, isSetAside: false, zone: 2 }]])
    expect(replaceWord(page, 0, '4 + 5')[0].map(w => w.zone)).toEqual([2, 2, 2])
  })
})

const json = (body: unknown) => new Response(JSON.stringify(body))
const grading: MathsGrading = {
  questions: [{ label: '2a', isStarred: false, isOptional: false, expected: '3 + 4 = 7', written: '3 + 4 = 7', finding: 'Expected', isRight: true, spot: null, writtenBeside: null, expectedBeside: null, otherReading: null }],
  outside: [], right: 1, counted: 1, hasCareBonus: false, score: 10, maxScore: 10, isApproved: false, sheet: null, isSheetSure: true, sheets: [],
}

/** Opens a screen of a copy of maths. The server keeps the zones, and tells the others apart by the text read in them. */
function open(path: string, { zones = [sheet, second], found = [sheet, second], refusal, kind = 'Maths' }: { zones?: PageZone[]; found?: PageZone[] | null; refusal?: string; kind?: AssignmentKind } = {}) {
  let kept = zones
  const sent: PageZone[][] = []
  const gradings: string[] = []
  const detail: AssignmentDetail = {
    assignment: { id: 7, title: 'Maths 1', kind, givenOn: '2026-12-01', maxScore: 10, classroomId: 1, classroomName: 'CE2 A', students: 1, received: 1, isExample: false },
    referenceText: '2a) 3 + 4 = 7', copies: [{ copyId: 100, studentId: 1, firstName: 'Zoé', lastName: 'Test', status: 'Received', reading: 'Done', score: null, pageIds: [10] }],
    unassigned: [], results: null, isReadingPaused: false, areStarsOptional: false, questions: [],
  }
  vi.stubGlobal('fetch', vi.fn(async (url: string, init: RequestInit) => {
    if (url === '/api/session') return json({ id: 'u', firstName: 'Anne', lastName: 'Martin', email: 'anne@ecole.test', isAdministrator: false })
    if (url.endsWith('/zones')) {
      if (refusal) return new Response(JSON.stringify({ detail: refusal, title: refusal }), { status: 503 })
      kept = (JSON.parse(init.body as string) as { zones: PageZone[] }).zones
      sent.push(kept)
      return new Response(null, { status: 204 })
    }
    if (url.endsWith('/reading')) return json({ status: 'Done', lines: [[{ text: sent.length ? 'relu' : 'lu', alternative: null, isDoubtful: false, isSetAside: false }]], original: null, zones: kind === 'Maths' ? kept : null, foundZones: found } satisfies PageReading)
    if (url.includes('/maths-grading')) {
      gradings.push(init.method!)
      return json(grading)
    }
    return json(detail)
  }))
  render(<MemoryRouter initialEntries={[path]}><App /></MemoryRouter>)
  return { sent, gradings }
}
const checkingPage = '/devoirs/7/copies/1'
const openFrames = async () => {
  await userEvent.click(await screen.findByRole('button', { name: 'Cadres' }))
  await screen.findByAltText('Page et ses cadres')
  return within(screen.getByRole('dialog', { name: 'Cadres de la page' }))
}

it('moves a frame with the keyboard, then shows what was read in it', async () => {
  const { sent } = open(checkingPage)
  expect(await screen.findByText('lu')).toBeInTheDocument()
  const dialog = await openFrames()
  expect(dialog.getByRole('button', { name: 'Enregistrer' })).toBeDisabled()
  await userEvent.click(dialog.getByRole('button', { name: 'Choisir le cadre 2 : Exercice 2' }))
  dialog.getByRole('button', { name: 'Coin en bas à droite' }).focus()
  await userEvent.keyboard('{ArrowDown}')
  expect(dialog.getByText(/1 cadre à relire/)).toBeInTheDocument()
  await userEvent.click(dialog.getByRole('button', { name: 'Relire' }))
  expect(await screen.findByText('relu')).toBeInTheDocument()
  expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
  expect(sent).toHaveLength(1)
  expect(sent[0][0]).toEqual(sheet)
  expect(sent[0][1].place.height).toBeCloseTo(0.22)
})

it('changes what a frame holds, adds one and deletes one, then grades the copy again', async () => {
  const { sent, gradings } = open(`${checkingPage}/correction`)
  const dialog = await openFrames()
  const before = gradings.length
  await userEvent.click(dialog.getByRole('button', { name: /Choisir le cadre 1/ }))
  await userEvent.selectOptions(dialog.getByLabelText('Ce cadre contient'), 'À ignorer')
  expect(dialog.queryByLabelText('Numéro de l’exercice')).not.toBeInTheDocument()
  // Nothing to read: no credit is spent, and the button says so.
  expect(dialog.getByRole('button', { name: 'Enregistrer' })).toBeEnabled()
  await userEvent.click(dialog.getByRole('button', { name: /Choisir le cadre 2/ }))
  await userEvent.click(dialog.getByRole('button', { name: 'Supprimer ce cadre' }))
  await userEvent.click(dialog.getByRole('button', { name: 'Ajouter un cadre' }))
  await userEvent.type(dialog.getByLabelText('Numéro de l’exercice'), '4')
  await userEvent.click(dialog.getByRole('button', { name: 'Relire' }))
  await waitFor(() => expect(sent).toHaveLength(1))
  expect(sent[0].map(({ kind, exercise }) => ({ kind, exercise }))).toEqual([{ kind: 'Around', exercise: null }, { kind: 'Answers', exercise: '4' }])
  await waitFor(() => expect(gradings.length).toBeGreaterThan(before))
})

it('goes back to the frames that were found', async () => {
  const { sent } = open(checkingPage, { zones: [third] })
  const dialog = await openFrames()
  await userEvent.click(dialog.getByRole('button', { name: 'Revenir aux cadres trouvés' }))
  expect(dialog.queryByRole('button', { name: 'Revenir aux cadres trouvés' })).not.toBeInTheDocument()
  await userEvent.click(dialog.getByRole('button', { name: 'Relire' }))
  await waitFor(() => expect(sent).toEqual([[sheet, second]]))
})

it('keeps the changes on the screen when they could not be read', async () => {
  open(checkingPage, { found: null, refusal: 'Rien n’a changé : réessayez dans un instant.' })
  const dialog = await openFrames()
  expect(dialog.queryByRole('button', { name: 'Revenir aux cadres trouvés' })).not.toBeInTheDocument()
  await userEvent.click(dialog.getByRole('button', { name: 'Ajouter un cadre' }))
  await userEvent.click(dialog.getByRole('button', { name: 'Relire' }))
  expect(await dialog.findByRole('alert')).toHaveTextContent('Rien n’a changé')
  expect(dialog.getByRole('button', { name: 'Relire' })).toBeEnabled()
})

it('offers no frames on a dictation', async () => {
  open(checkingPage, { kind: 'Dictation' })
  expect(await screen.findByText('lu')).toBeInTheDocument()
  expect(screen.queryByRole('button', { name: 'Cadres' })).not.toBeInTheDocument()
})
