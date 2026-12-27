import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import App from '../App'
import type { AssignmentDetail, UnassignedCopy } from '../api'

// jsdom cannot draw: the framed part is made up.
vi.mock('../features/cropPhoto', () => ({ cropPhoto: async () => new File(['cadre'], 'texte.jpg', { type: 'image/jpeg' }) }))

const json = (body: unknown) => new Response(JSON.stringify(body))
const waiting: UnassignedCopy = { copyId: 50, firstName: 'Adem', lastName: '', suggestedStudentId: 2, reading: 'Done', pageIds: [3] }

/** Opens an assignment without its dictated text. What is posted or put is returned. */
function open(unassigned: UnassignedCopy[], deduce: () => Response = () => json({ text: 'Le chat dort.' })) {
  const sent: { url: string; body: unknown }[] = []
  let left = unassigned
  vi.stubGlobal('fetch', vi.fn(async (url: string, init: RequestInit) => {
    if (url === '/api/session') return json({ id: 'u', firstName: 'Anne', lastName: 'Martin', email: 'anne@ecole.test', isAdministrator: false })
    if (init.method !== 'GET') sent.push({ url, body: typeof init.body === 'string' ? JSON.parse(init.body) : undefined })
    if (init.method === 'DELETE') { left = left.map(c => ({ ...c, reading: 'Failed' })); return new Response(null, { status: 204 }) }
    if (url.endsWith('/student')) { left = []; return json({ studentId: 2 }) }
    if (url.endsWith('/reference-text')) return deduce()
    if (url.endsWith('/photo')) return json({ text: 'Lu sur la photo.' })
    if (init.method === 'PUT') return new Response(null, { status: 204 })
    const detail: AssignmentDetail = {
      assignment: { id: 7, title: 'Dictée 1', kind: 'Dictation', givenOn: '2026-12-01', maxScore: 20, classroomId: 1, classroomName: 'CE2 A', students: 2, received: 0, isExample: false },
      referenceText: '', unassigned: left, results: null, isReadingPaused: false, areStarsOptional: false, questions: [],
      copies: [[1, 'Zoé', 'Bernard'], [2, 'Adam', 'Petit']].map(([studentId, firstName, lastName]) =>
        ({ copyId: null, studentId: Number(studentId), firstName: String(firstName), lastName: String(lastName), status: null, reading: null, score: null, pageIds: [] })),
    }
    return json(detail)
  }))
  render(<MemoryRouter initialEntries={['/devoirs/7']}><App /></MemoryRouter>)
  return sent
}

it('gives a copy to the suggested pupil', async () => {
  const sent = open([waiting])
  await userEvent.click(await screen.findByRole('button', { name: 'Choisir l’élève de la copie à attribuer 1' }))
  expect(screen.getByLabelText('Élève')).toHaveValue('2')
  await userEvent.click(screen.getByRole('button', { name: 'Attribuer la copie' }))
  await waitFor(() => expect(screen.queryByText('1 copie à attribuer')).not.toBeInTheDocument())
  expect(sent).toEqual([{ url: '/api/copies/50/student', body: { studentId: 2 } }])
})

it('cancels the search for a name that takes too long', async () => {
  const sent = open([{ ...waiting, firstName: null, lastName: null, suggestedStudentId: null, reading: 'Pending' }])
  await userEvent.click(await screen.findByRole('button', { name: 'Annuler la lecture de la copie à attribuer 1' }))
  expect(await screen.findByText('Copie non lue')).toBeInTheDocument()
  expect(screen.queryByRole('button', { name: /Annuler la lecture/ })).not.toBeInTheDocument()
  expect(sent).toEqual([{ url: '/api/copies/50/reading', body: undefined }])
})

it('gives a copy to a pupil added for it', async () => {
  const sent = open([waiting])
  await userEvent.click(await screen.findByRole('button', { name: 'Choisir l’élève de la copie à attribuer 1' }))
  await userEvent.selectOptions(screen.getByLabelText('Élève'), 'new')
  expect(screen.getByLabelText('Prénom')).toHaveValue('Adem')
  await userEvent.type(screen.getByLabelText('Nom (facultatif)'), 'Roux')
  await userEvent.click(screen.getByRole('button', { name: 'Attribuer la copie' }))
  await waitFor(() => expect(sent).toEqual([{ url: '/api/copies/50/student', body: { firstName: 'Adem', lastName: 'Roux' } }]))
})

it('does not add a pupil twice by default', async () => {
  open([{ ...waiting, suggestedStudentId: null }])
  expect(await screen.findByText(/peut-être déjà une copie/)).toBeInTheDocument()
  await userEvent.click(screen.getByRole('button', { name: 'Choisir l’élève de la copie à attribuer 1' }))
  expect(screen.getByLabelText('Élève')).toHaveValue('')
})

it('proposes the dictated text from the copies or a photo, and saves it only when asked', async () => {
  const sent = open([waiting])
  await userEvent.click(await screen.findByRole('button', { name: 'Ajouter le texte dicté' }))
  await userEvent.click(screen.getByRole('button', { name: 'Déduire des copies' }))
  await waitFor(() => expect(screen.getByLabelText('Texte dicté')).toHaveValue('Le chat dort.'))
  expect(screen.getByText(/Relisez bien ce texte/)).toBeInTheDocument()
  await userEvent.upload(screen.getByLabelText('Photo du texte dicté'), new File(['x'], 'texte.jpg', { type: 'image/jpeg' }))
  expect(sent).toHaveLength(1)
  await userEvent.click(screen.getByRole('button', { name: 'Lire ce texte' }))
  await waitFor(() => expect(screen.getByLabelText('Texte dicté')).toHaveValue('Lu sur la photo.'))
  expect(sent.map(s => s.url)).toEqual(['/api/assignments/7/reference-text', '/api/reference-text/photo'])

  await userEvent.click(screen.getByRole('button', { name: 'Enregistrer' }))
  await waitFor(() => expect(sent.at(-1)).toMatchObject({ url: '/api/assignments/7', body: { referenceText: 'Lu sur la photo.' } }))
})

it('takes the photo of the dictated text with the camera or among the files', async () => {
  open([waiting])
  await userEvent.click(await screen.findByRole('button', { name: 'Ajouter le texte dicté' }))
  expect(screen.getByRole('button', { name: 'Prendre une photo' })).toBeInTheDocument()
  expect(screen.getByRole('button', { name: 'Choisir une photo' })).toBeInTheDocument()
  // Only the camera opens at once: the other one shows the files already there.
  expect(screen.getByLabelText('Photo du texte dicté')).not.toHaveAttribute('capture')
})

it('keeps what was typed when no text could be proposed', async () => {
  open([waiting], () => new Response(JSON.stringify({ detail: 'Réessayez.' }), { status: 503 }))
  await userEvent.click(await screen.findByRole('button', { name: 'Ajouter le texte dicté' }))
  await userEvent.type(screen.getByLabelText('Texte dicté'), 'Le chat')
  await userEvent.click(screen.getByRole('button', { name: 'Déduire des copies' }))
  expect(await screen.findByRole('alert')).toHaveTextContent('Réessayez.')
  expect(screen.getByLabelText('Texte dicté')).toHaveValue('Le chat')
})

it('frames a photo in the dialog of the form, and sends nothing when it is given up', async () => {
  const sent = open([waiting])
  await userEvent.click(await screen.findByRole('button', { name: 'Ajouter le texte dicté' }))
  await userEvent.type(screen.getByLabelText('Texte dicté'), 'Le chat')
  await userEvent.upload(screen.getByLabelText('Photo du texte dicté'), new File(['x'], 'texte.jpg', { type: 'image/jpeg' }))
  expect(screen.getAllByRole('dialog')).toHaveLength(1)
  expect(screen.queryByRole('button', { name: 'Enregistrer' })).not.toBeInTheDocument()
  await userEvent.click(within(screen.getByRole('dialog', { name: 'Encadrez le texte' })).getByRole('button', { name: 'Annuler' }))
  expect(screen.queryByRole('dialog', { name: 'Encadrez le texte' })).not.toBeInTheDocument()
  expect(screen.getByRole('dialog', { name: 'Modifier le devoir' })).toBeInTheDocument()
  expect(screen.getByLabelText('Texte dicté')).toHaveValue('Le chat')
  expect(sent).toEqual([])
})

it('warns that the copies are read again when the kind of the assignment changes', async () => {
  const sent = open([waiting])
  await userEvent.click(await screen.findByRole('button', { name: 'Modifier' }))
  const warning = /seront lues à nouveau, comme des maths/
  expect(screen.queryByText(warning)).not.toBeInTheDocument()
  await userEvent.selectOptions(screen.getByLabelText('Type'), 'Maths')
  expect(screen.getByText(warning)).toBeInTheDocument()
  await userEvent.click(screen.getByRole('button', { name: 'Enregistrer' }))
  await waitFor(() => expect(sent).toEqual([{ url: '/api/assignments/7', body: expect.objectContaining({ kind: 'Maths' }) }]))
})
