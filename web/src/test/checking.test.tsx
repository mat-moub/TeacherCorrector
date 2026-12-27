import { createEvent, fireEvent, render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { describe, expect, it, vi } from 'vitest'
import App from '../App'
import type { Copy, Grading, ReadWord } from '../api'
import { addAfter, countDoubts, findSpot, keepAll, nextDoubt, numberWords, putBack, removeLine, replaceWord } from '../features/checking/words'
import { between } from '../components/spot'
import { isToCheck, nextCopy } from '../features/nextCopy'
import type { Lines } from '../features/checking/words'

/** "cha?" is a doubtful word, "cha?chat" one where the second reader saw "chat", "~Zoé" one set aside. */
const read = (...lines: string[]): ReadWord[][] => lines.map(line => line.split(' ').map(w => {
  const [text, alternative] = w.replace('~', '').split('?')
  return { text, alternative: alternative || null, isDoubtful: w.includes('?'), isSetAside: w.startsWith('~') }
}))
const show = (lines: Lines) => lines.map(line => line.map(w => (w.isSetAside ? '~' : '') + w.text + (w.isDoubtful ? '?' : '')).join(' '))

describe('the words of a page', () => {
  const page = numberWords(read('Le cha? dort', 'H? 1?', 'bien? ici'))
  it('are replaced, split, erased and added', () => {
    expect(show(replaceWord(page, 1, 'cha'))[0]).toBe('Le cha dort')
    expect(show(replaceWord(page, 1, ' gros  cha '))[0]).toBe('Le gros cha dort')
    expect(show(replaceWord(page, 1, ''))[0]).toBe('Le dort')
    expect(show(addAfter(page, 2, 'bien'))[0]).toBe('Le cha? dort bien')
    expect(show(keepAll(page))).toEqual(['Le cha dort', 'H 1', 'bien ici'])
  })
  it('stay known as doubtful once settled, with what else was read there', () => {
    const doubt = numberWords(read('Le cha?chat dort'))
    const word = (lines: Lines, index = 1) => { const { text, alternative, isDoubtful, wasDoubtful } = lines[0][index]; return { text, alternative, isDoubtful, wasDoubtful } }
    const kept = { text: 'cha', alternative: 'chat', isDoubtful: false, wasDoubtful: true }
    const corrected = { text: 'chat', alternative: 'cha', isDoubtful: false, wasDoubtful: true }
    expect(word(keepAll(doubt))).toEqual(kept)
    expect(word(replaceWord(doubt, 1, 'cha'))).toEqual(kept)
    expect(word(replaceWord(doubt, 1, 'chat'))).toEqual(corrected)
    expect(word(replaceWord(replaceWord(doubt, 1, 'chat'), 1, 'cha'))).toEqual({ ...kept, alternative: 'chat' })
    expect(word(replaceWord(doubt, 1, 'gros cha'), 2).wasDoubtful).toBe(true)
    expect(word(replaceWord(doubt, 2, 'dor'), 2).wasDoubtful).toBeFalsy()
  })
  it('lose their line with the last of them', () => {
    expect(show(removeLine(page, 3))).toEqual(['Le cha? dort', 'bien? ici'])
    expect(show(replaceWord(replaceWord(page, 3, ''), 4, ''))).toEqual(['Le cha? dort', 'bien? ici'])
  })
  it('set aside are left alone until they are put back', () => {
    const marked = numberWords(read('~Zoé? ~12', '~A Le cha?'))
    expect(countDoubts(marked)).toBe(1)
    expect(nextDoubt(marked, marked)).toBe(4)
    expect(show(keepAll(marked))).toEqual(['~Zoé? ~12', '~A Le cha'])
    expect(show(removeLine(marked, 4))).toEqual(['~Zoé? ~12', '~A'])
    expect(show(putBack(marked, 0))).toEqual(['Zoé? ~12', '~A Le cha?'])
  })
  it('are looked for at their place, or between their neighbours', () => {
    const placed = numberWords(read('Le cha? d dort', 'ici'))
    placed[0][0].place = { left: 0.1, top: 0.2, width: 0.1, height: 0.1 }
    placed[0][1].place = { left: 0.25, top: 0.25, width: 0.125, height: 0.125 }
    placed[0][3].place = { left: 0.5, top: 0.1875, width: 0.25, height: 0.125 }
    expect(findSpot(placed, 1)).toEqual({ place: placed[0][1].place, isExact: true })
    expect(findSpot(placed, 2)).toEqual({ place: { left: 0.25, top: 0.1875, width: 0.5, height: 0.1875 }, isExact: false })
    expect(findSpot(placed, 4)).toBeUndefined()
    expect(findSpot(placed)).toBeUndefined()
    const corrected = keepAll(replaceWord(placed, 1, 'gros cha'))
    expect(corrected[0].map(w => w.place?.left)).toEqual([0.1, 0.25, 0.25, undefined, 0.5])
  })
  it('at an end of their line are looked for beside the nearest word, not on it', () => {
    // Letters 1/64 wide: each word takes its own and three more for the space.
    const placed = numberWords(read('Pour? tout? jouer ici? encore?'))
    placed[0][2].place = { left: 0.5, top: 0.25, width: 5 / 64, height: 0.125 }
    const beside = (left: number, width: number) => ({ place: { left, top: 0.25, width, height: 0.125 }, isExact: false })
    expect(findSpot(placed, 1)).toEqual(beside(0.5 - 7 / 64, 7 / 64))
    expect(findSpot(placed, 0)).toEqual(beside(0.5 - 14 / 64, 14 / 64))
    expect(findSpot(placed, 3)).toEqual(beside(0.5 + 5 / 64, 6 / 64))
    expect(findSpot(placed, 4)).toEqual(beside(0.5 + 5 / 64, 15 / 64))
  })
  it('are never looked for beside a word set aside, such as a mark of the teacher', () => {
    const placed = numberWords(read('~II Pour? jouer', '~A Pour?'))
    const mark = { left: 0.125, top: 0.25, width: 1 / 64, height: 0.0625 }
    placed[0][0].place = placed[1][0].place = mark
    placed[0][2].place = { left: 0.5, top: 0.25, width: 5 / 64, height: 0.125 }
    expect(findSpot(placed, 1)).toEqual({ place: { left: 0.5 - 7 / 64, top: 0.25, width: 7 / 64, height: 0.125 }, isExact: false })
    expect(findSpot(placed, 4)).toBeUndefined()
  })
  it('are looked for on the nearest word when the photo ends beside it', () => {
    const placed = numberWords(read('Pour? jouer', 'jouer dehors?'))
    const [first, last] = [{ left: 0, top: 0.25, width: 0.25, height: 0.125 }, { left: 0.75, top: 0.5, width: 0.25, height: 0.125 }]
    placed[0][1].place = first
    placed[1][0].place = last
    expect(findSpot(placed, 0)).toEqual({ place: first, isExact: false })
    expect(findSpot(placed, 3)).toEqual({ place: last, isExact: false })
  })
  it('at the end of a line are not looked for across the two lines', () => {
    const before = { left: 0.75, top: 0.25, width: 0.125, height: 0.125 }
    expect(between(before, { left: 0.125, top: 0.5, width: 0.125, height: 0.125 })).toEqual({ place: before, isExact: false })
  })
  it('lead from one doubt to the next, then back to the top', () => {
    expect(nextDoubt(page, page)).toBe(1)
    expect(nextDoubt(page, removeLine(page, 3), 3)).toBe(5)
    expect(nextDoubt(page, replaceWord(page, 5, 'bien'), 5)).toBe(1)
    expect(nextDoubt(page, keepAll(page), 1)).toBeUndefined()
  })
})

const copy = (studentId: number, reading: Copy['reading']): Copy => ({ copyId: studentId * 100, studentId, firstName: `E${studentId}`, lastName: 'Test', status: 'Received', reading, score: null, pageIds: [studentId * 10] })

it('nextCopy goes through the class and skips what is not ready', () => {
  const copies = [copy(1, 'Done'), copy(2, 'Done'), copy(3, 'Checked'), copy(4, 'Pending')]
  expect(nextCopy(copies, 1, isToCheck('Dictation'))?.studentId).toBe(2)
  expect(nextCopy(copies, 2, isToCheck('Dictation'))?.studentId).toBe(1)
  expect(nextCopy([copies[0], copies[2]], 1, isToCheck('Dictation'))).toBeUndefined()
})

describe('the checking screen', () => {
  const json = (body: unknown) => new Response(JSON.stringify(body))
  const assignment = { id: 7, title: 'Dictée 1', kind: 'Dictation', givenOn: '2026-12-01', maxScore: 20, classroomId: 1, classroomName: 'CE2 A', students: 2, received: 2 }

  const grading: Grading = { words: [], outside: [], textWords: 2, length: 2, hasCareBonus: false, countedMistakes: 0, score: 20, maxScore: 20, percent: 100, isApproved: false }

  function open(save: () => Response, page = read('Le cha?chat dort?'), path = '/devoirs/7/copies/1', original: ReadWord[][] | null = null, kind = 'Dictation') {
    const saved: { url: string; words: string; isChecked: boolean }[] = []
    vi.stubGlobal('fetch', vi.fn(async (url: string, init: RequestInit) => {
      if (url === '/api/session') return json({ id: 'u', firstName: 'Anne', lastName: 'Martin', email: 'anne@ecole.test', isAdministrator: false })
      if (init.method === 'PUT') {
        const body = JSON.parse(init.body as string) as { lines: ReadWord[][]; isChecked: boolean }
        const response = save()
        if (response.ok) saved.push({ url, words: body.lines.flat().map(w => w.text).join(' '), isChecked: body.isChecked })
        return response
      }
      if (url.endsWith('/grading')) return json(grading)
      if (url === '/api/pages/10/reading') return json({ status: 'Done', lines: page, original })
      if (url === '/api/pages/20/reading') return json({ status: 'Done', lines: read('Bonjour'), original: null })
      if (url.endsWith('/maths-grading')) return json({ questions: [], outside: [], right: 0, counted: 1, hasCareBonus: false, score: 0, maxScore: 20, isApproved: false, sheet: null, isSheetSure: true, sheets: [] })
      return json({ assignment: { ...assignment, kind }, referenceText: '', copies: [copy(1, 'Done'), copy(2, 'Done')], unassigned: [], areStarsOptional: false, questions: [] })
    }))
    render(<MemoryRouter initialEntries={[path]}><App /></MemoryRouter>)
    return saved
  }

  it('settles each doubt, approves the page, and opens the next copy', async () => {
    const saved = open(() => new Response(null, { status: 204 }))
    await userEvent.click(await screen.findByRole('button', { name: 'Choisir « chat »' }))
    expect(screen.queryByRole('button', { name: 'Valider la lecture' })).not.toBeInTheDocument()

    const field = screen.getByLabelText('L’élève a écrit')
    await userEvent.clear(field)
    await userEvent.type(field, 'dor{Enter}')
    await userEvent.click(screen.getByRole('button', { name: 'Valider la lecture' }))

    expect(await screen.findByRole('heading', { name: 'E2 Test' })).toBeInTheDocument()
    expect(saved).toEqual([
      { url: '/api/pages/10/reading', words: 'Le chat dort', isChecked: false },
      { url: '/api/pages/10/reading', words: 'Le chat dor', isChecked: false },
      { url: '/api/pages/10/reading', words: 'Le chat dor', isChecked: true },
    ])
  })

  it('keeps the word as it is or corrects it with the same button', async () => {
    const saved = open(() => new Response(null, { status: 204 }))
    expect(await screen.findByRole('button', { name: 'Garder « cha »' })).toHaveFocus()
    await userEvent.type(screen.getByLabelText('L’élève a écrit'), 's')
    await userEvent.click(screen.getByRole('button', { name: 'Corriger' }))
    await userEvent.click(screen.getByRole('button', { name: 'Garder « dort »' }))
    expect(saved.map(s => s.words)).toEqual(['Le chas dort', 'Le chas dort'])
  })

  it('shows the words that were doubtful, and saves nothing when one is only looked at', async () => {
    const page = read('Le cha dort')
    page[0][1] = { ...page[0][1], alternative: 'chat', wasDoubtful: true }
    const saved = open(() => new Response(null, { status: 204 }), page)
    const word = await screen.findByRole('button', { name: 'cha, déjà vérifié' })
    await userEvent.click(word)
    await userEvent.click(screen.getByRole('button', { name: 'Garder « cha »' }))
    expect(saved).toEqual([])
    await userEvent.click(word)
    await userEvent.click(screen.getByRole('button', { name: 'Choisir « chat »' }))
    expect(await screen.findByRole('button', { name: 'chat, déjà vérifié' })).toBeInTheDocument()
    expect(saved).toHaveLength(1)
  })

  it('goes back to the grading it was opened from', async () => {
    open(() => new Response(null, { status: 204 }), read('Le chat'), '/devoirs/7/copies/1?retour=correction')
    expect(await screen.findByRole('link', { name: 'Retour à la correction' })).toHaveAttribute('href', '/devoirs/7/copies/1/correction')
    await userEvent.click(await screen.findByRole('button', { name: 'Valider la lecture' }))
    expect(await screen.findByRole('button', { name: 'Valider la note' })).toBeInTheDocument()
    expect(screen.getByText('Dictée 1, correction')).toBeInTheDocument()
  })

  it('cannot be approved while a doubt is left, even when no word is selected', async () => {
    open(() => new Response(null, { status: 204 }))
    await userEvent.click(await screen.findByRole('button', { name: 'cha, à vérifier' }))
    expect(screen.getByRole('button', { name: 'Valider la lecture' })).toBeDisabled()
  })

  it('lets the doubts of a maths copy wait for the grading', async () => {
    const saved = open(() => new Response(null, { status: 204 }), read('3?5 + 4? = 7'), undefined, null, 'Maths')
    expect(await screen.findByText('2 mots à vérifier')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: '3, à vérifier' }))
    await userEvent.click(screen.getByRole('button', { name: 'Choisir « 5 »' }))
    await userEvent.click(screen.getByRole('button', { name: 'Continuer' }))
    expect(await screen.findByText(/0 \/ 20/)).toBeInTheDocument()
    expect(saved.map(s => [s.words, s.isChecked])).toEqual([['5 + 4 = 7', false], ['5 + 4 = 7', false]])
  })

  it('adds a word after the selected one, and erases a word', async () => {
    const saved = open(() => new Response(null, { status: 204 }))
    await userEvent.click(await screen.findByRole('button', { name: 'Ajouter un mot après' }))
    await userEvent.type(screen.getByLabelText(/^Mot après «.cha.»$/), 'gris')
    await userEvent.click(screen.getByRole('button', { name: 'Ajouter' }))
    await waitFor(() => expect(saved.at(-1)?.words).toBe('Le cha gris dort'))
    await userEvent.click(screen.getByRole('button', { name: 'Effacer le mot' }))
    await waitFor(() => expect(saved.at(-1)?.words).toBe('Le cha gris'))
  })

  it('leaves the focus in the field when a tool is tapped, so that the keyboard does not move it away', async () => {
    open(() => new Response(null, { status: 204 }))
    const press = createEvent.mouseDown(await screen.findByRole('button', { name: 'Effacer le mot' }))
    fireEvent(screen.getByRole('button', { name: 'Effacer le mot' }), press)
    expect(press.defaultPrevented).toBe(true)
    const inField = createEvent.mouseDown(screen.getByLabelText('L’élève a écrit'))
    fireEvent(screen.getByLabelText('L’élève a écrit'), inField)
    expect(inField.defaultPrevented).toBe(false)
  })

  it('highlights the selected word on the photo and comes closer to it', async () => {
    const lines = read('Le cha? dort?')
    lines[0][1].place = { left: 0.25, top: 0.5, width: 0.125, height: 0.0625 }
    lines[0][2].place = { left: 0.5, top: 0.5, width: 0.125, height: 0.0625 }
    open(() => new Response(null, { status: 204 }), lines)
    const keep = await screen.findByRole('button', { name: 'Garder « cha »' })
    const photo = screen.getByRole('img', { name: 'Copie de E1 Test' })
    const mark = () => photo.parentElement!.querySelector('mark')
    await waitFor(() => expect(mark()).not.toBeNull())
    expect(mark()).toHaveStyle({ left: '25%', top: '50%', width: '12.5%', height: '6.25%' })
    expect(photo.parentElement).toHaveStyle({ width: '300%' })

    await userEvent.click(screen.getByRole('button', { name: 'Réduire la photo' }))
    await userEvent.click(keep)
    await waitFor(() => expect(mark()).toHaveStyle({ left: '50%' }))
    expect(photo.parentElement).toHaveStyle({ width: '200%' })

    await userEvent.click(screen.getByRole('button', { name: 'Garder « dort »' }))
    await waitFor(() => expect(mark()).toBeNull())
  })

  it('shows the whole line of a calculation, whose parts have no place of their own', async () => {
    const lines = read('3 = 13/4?73/4')
    for (const part of lines[0]) part.place = { left: 0.25, top: 0.5, width: 0.5, height: 0.0625 }
    open(() => new Response(null, { status: 204 }), lines)
    await screen.findByRole('button', { name: 'Garder « 13/4 »' })
    expect(screen.getByRole('button', { name: 'Choisir « 73/4 »' })).toBeInTheDocument()
    // The photo comes closer once the screen knows which part is looked at.
    await waitFor(() => expect(screen.getByRole('img', { name: 'Copie de E1 Test' }).parentElement).toHaveStyle({ width: '200%' }))
  })

  it('hides the words set aside, and puts one back', async () => {
    const saved = open(() => new Response(null, { status: 204 }), read('~Zoé Le chat'))
    expect(await screen.findByText(/^1 mot écarté/)).toBeInTheDocument()
    expect(screen.queryByText('Zoé')).not.toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Afficher' }))
    await userEvent.click(screen.getByRole('button', { name: 'Remettre « Zoé » dans le texte' }))
    expect(screen.getByRole('button', { name: 'Zoé' })).toBeInTheDocument()
    expect(saved).toHaveLength(1)
  })

  it('goes back to the text first read, and undoes that too', async () => {
    const saved = open(() => new Response(null, { status: 204 }), read('Le chien'), undefined, read('Le cha dort'))
    await userEvent.click(await screen.findByRole('button', { name: 'Revenir au texte lu' }))
    expect(screen.getByRole('button', { name: 'dort' })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Revenir au texte lu' })).not.toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Annuler la dernière correction' }))
    expect(screen.getByRole('button', { name: 'chien' })).toBeInTheDocument()
    await waitFor(() => expect(saved.map(s => s.words)).toEqual(['Le cha dort', 'Le chien']))
  })

  it('keeps the text and says so when a correction is not saved', async () => {
    open(() => new Response(JSON.stringify({ detail: 'Panne.' }), { status: 500 }))
    await userEvent.click(await screen.findByRole('button', { name: 'Tout garder' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('ne sont pas enregistrées')
    await userEvent.click(screen.getByRole('button', { name: 'Valider la lecture' }))
    await waitFor(() => expect(screen.getByRole('button', { name: 'Valider la lecture' })).toBeEnabled())
    expect(screen.getByRole('heading', { name: 'E1 Test' })).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Annuler la dernière correction' }))
    expect(screen.getByText('2 mots à vérifier')).toBeInTheDocument()
  })
})
