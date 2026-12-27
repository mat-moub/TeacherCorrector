import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { describe, expect, it, vi } from 'vitest'
import App from '../App'
import { distribute, groupCopies } from '../features/sending/distribute'
import type { PendingPhoto } from '../features/sending/distribute'
import { parseStudents } from '../format'

const photo = (id: string, studentId: number | null = null): PendingPhoto => ({ id, file: new File(['x'], `${id}.jpg`, { type: 'image/jpeg' }), url: '', studentId })
const seats = [1, 2, 3].map(studentId => ({ studentId, received: 0 }))
const none = new Set<number>()

describe('distribute', () => {
  it('follows the class order and leaves the extra photos out', () => {
    const places = distribute(['a', 'b', 'c', 'd'].map(id => photo(id)), seats, none, 1)
    expect([...places.values()]).toEqual([1, 2, 3, null])
  })
  it('gives each pupil the pages of their copy', () => {
    expect([...distribute(['a', 'b', 'c'].map(id => photo(id)), seats, none, 2).values()]).toEqual([1, 1, 2])
  })
  it('skips absent pupils, received copies and pupils chosen by hand', () => {
    const photos = [photo('a'), photo('b', 2), photo('c')]
    expect([...distribute(photos, [...seats, { studentId: 4, received: 0 }], new Set([1]), 1).values()]).toEqual([3, 2, 4])
    expect([...distribute([photo('a')], [{ studentId: 1, received: 1 }, seats[1]], none, 1).values()]).toEqual([2])
  })
})

describe('groupCopies', () => {
  it('cuts the pile, and keeps together what is left of a copy already started', () => {
    const photos = [photo('a'), photo('b'), { ...photo('c'), copyId: 9 }, photo('d')]
    expect(groupCopies(photos, 2).map(copy => copy.map(p => p.id).join())).toEqual(['c', 'a,b', 'd'])
    expect(groupCopies([], 2)).toEqual([])
  })
})

describe('parseStudents', () => {
  it('reads both layouts and reports incomplete lines', () => {
    expect(parseStudents('Léa Martin\n\nDupont;Jean Paul\nPetit\tAdam\nZoé')).toEqual({
      students: [{ firstName: 'Léa', lastName: 'Martin' }, { firstName: 'Jean Paul', lastName: 'Dupont' }, { firstName: 'Adam', lastName: 'Petit' }],
      rejected: ['Zoé'],
    })
  })
})

const json = (body: unknown, status = 200) => new Response(JSON.stringify(body), { status })
const assignment = { id: 7, title: 'Dictée 1', kind: 'Dictation', givenOn: '2026-12-01', maxScore: 20, classroomId: 1, classroomName: 'CE2 A', students: 2, received: 0 }

describe('the application', () => {
  it('signs in and explains a refusal', async () => {
    vi.stubGlobal('fetch', vi.fn(async (_: string, init: RequestInit) =>
      init.method === 'POST' ? json({ detail: 'Adresse e-mail ou mot de passe incorrect.' }, 401) : new Response(null, { status: 204 })))
    render(<MemoryRouter><App /></MemoryRouter>)
    await userEvent.type(await screen.findByLabelText('Adresse e-mail'), 'anne@ecole.test')
    await userEvent.type(screen.getByLabelText('Mot de passe'), 'faux')
    await userEvent.click(screen.getByRole('button', { name: 'Se connecter' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('mot de passe incorrect')
  })

  it('sends each photo to its pupil, in class order, and keeps the one that failed', async () => {
    const sent: string[] = []
    vi.stubGlobal('fetch', vi.fn(async (url: string, init: RequestInit) => {
      if (init.method === 'POST') {
        sent.push(url)
        return url.includes('/2/') ? json({ detail: 'Cette photo est vide.' }, 400) : json({ id: 1 }, 201)
      }
      if (url === '/api/session') return json({ id: 'u', firstName: 'Anne', lastName: 'Martin', email: 'anne@ecole.test', isAdministrator: false })
      if (url === '/api/assignments') return json([assignment])
      return json({ assignment, referenceText: '', copies: [
        { copyId: null, studentId: 1, firstName: 'Zoé', lastName: 'Bernard', status: null, reading: null, score: null, pageIds: sent.length ? [1] : [] },
        { copyId: null, studentId: 2, firstName: 'Adam', lastName: 'Petit', status: null, reading: null, score: null, pageIds: [] },
      ], unassigned: [], areStarsOptional: false, questions: [] })
    }))
    render(<MemoryRouter initialEntries={['/envoi?devoir=7']}><App /></MemoryRouter>)
    await userEvent.selectOptions(await screen.findByLabelText('Ranger les copies'), 'order')
    await userEvent.upload(screen.getByLabelText('Photos des copies'), [photo('a').file, photo('b').file])
    await userEvent.click(screen.getByRole('button', { name: 'Envoyer 2 photos' }))
    await waitFor(() => expect(screen.getByText('Cette photo est vide.')).toBeInTheDocument())
    expect(sent).toEqual(['/api/assignments/7/students/1/pages', '/api/assignments/7/students/2/pages'])
    expect(await screen.findByRole('button', { name: 'Envoyer 1 photo' })).toBeEnabled()
    expect(screen.getByLabelText('Élève de la photo b.jpg')).toHaveValue('2')
  })

  it('sends the pages of a copy without its pupil, and never lets the second start a copy of its own', async () => {
    const sent: string[] = []
    let failing = true
    vi.stubGlobal('fetch', vi.fn(async (url: string, init: RequestInit) => {
      if (init.method === 'POST') {
        sent.push(url)
        return failing && url.endsWith('copyId=50') ? json({ detail: 'Panne.' }, 500) : json({ id: 1, copyId: sent.length === 1 || url.endsWith('copyId=50') ? 50 : 60 }, 201)
      }
      if (url === '/api/session') return json({ id: 'u', firstName: 'Anne', lastName: 'Martin', email: 'anne@ecole.test', isAdministrator: false })
      if (url === '/api/assignments') return json([assignment])
      return json({ assignment, referenceText: '', copies: [], unassigned: [], areStarsOptional: false, questions: [] })
    }))
    render(<MemoryRouter initialEntries={['/envoi?devoir=7']}><App /></MemoryRouter>)
    await userEvent.selectOptions(await screen.findByLabelText('Pages par copie'), '3')
    await userEvent.upload(screen.getByLabelText('Photos des copies'), ['a', 'b', 'c', 'd'].map(id => photo(id).file))
    await userEvent.click(screen.getByRole('button', { name: 'Envoyer 4 photos' }))
    expect(await screen.findByText('Panne.')).toBeInTheDocument()
    expect(sent).toEqual(['/api/assignments/7/pages', '/api/assignments/7/pages?copyId=50', '/api/assignments/7/pages'])

    failing = false
    await userEvent.click(await screen.findByRole('button', { name: 'Envoyer 2 photos' }))
    expect(await screen.findByText(/2 photos envoyées/)).toBeInTheDocument()
    expect(sent.slice(3)).toEqual(['/api/assignments/7/pages?copyId=50', '/api/assignments/7/pages?copyId=50'])
  })
})

describe('the progress of a sending', () => {
  it('shows which photo is leaving, until it has left', async () => {
    let answer: (response: Response) => void = () => undefined
    vi.stubGlobal('fetch', vi.fn(async (url: string, init: RequestInit) => {
      if (init.method === 'POST') return new Promise<Response>(resolve => { answer = resolve })
      if (url === '/api/session') return json({ id: 'u', firstName: 'Anne', lastName: 'Martin', email: 'anne@ecole.test', isAdministrator: false })
      if (url === '/api/assignments') return json([assignment])
      return json({ assignment, referenceText: '', copies: [], unassigned: [], areStarsOptional: false, questions: [] })
    }))
    render(<MemoryRouter initialEntries={['/envoi?devoir=7']}><App /></MemoryRouter>)
    await userEvent.upload(await screen.findByLabelText('Photos des copies'), [photo('a').file])
    await userEvent.click(screen.getByRole('button', { name: 'Envoyer 1 photo' }))
    const sendingBox = screen.getByText('Envoi en cours : 0 sur 1').closest('div')!
    expect(sendingBox.querySelectorAll('[data-spinner]')).toHaveLength(1)
    expect(screen.getByLabelText('Envoi de la photo a.jpg')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Envoyer 1 photo' })).toBeDisabled()
    answer(json({ id: 1, copyId: 50 }, 201))
    expect(await screen.findByText('1 photo envoyée.', { exact: false })).toBeInTheDocument()
    expect(screen.queryByText(/Envoi en cours/)).not.toBeInTheDocument()
  })
})
