import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import App from '../App'
import type { AssignmentDetail, Grading } from '../api'

const json = (body: unknown, status = 200) => new Response(JSON.stringify(body), { status })
const grading: Grading = { words: [], outside: [], textWords: 2, length: 2, hasCareBonus: true, countedMistakes: 0, score: 20, maxScore: 20, percent: 100, isApproved: false }

/** Opens the copy of a pupil, of the given pages. What changes the server is returned; a new photo gets the number 99. */
function open(path: string, { pageIds = [10], isExample = false, refusal = '' } = {}) {
  const sent: string[] = []
  let pages = pageIds
  let proposed = grading
  vi.stubGlobal('fetch', vi.fn(async (url: string, init: RequestInit) => {
    const address = url.replace('/api/', '')
    if (address === 'session') return json({ id: 'u', firstName: 'Anne', lastName: 'Martin', email: 'anne@ecole.test', isAdministrator: false })
    if (address.endsWith('/grading') && init.method === 'POST') return json(proposed)
    if (address.endsWith('/reading')) return json({ status: 'Done', lines: [[{ text: `page${address.split('/')[1]}`, alternative: null, isDoubtful: false, isSetAside: false }]], original: null })
    if (init.method !== 'GET') {
      sent.push(`${init.method} ${address}`)
      if (refusal) return json({ detail: refusal }, 409)
      const page = Number(address.split('/')[1])
      if (init.method === 'PUT') { pages = pages.map(p => p === page ? 99 : p); return json({ id: 99 }) }
      if (address.startsWith('pages/')) pages = pages.filter(p => p !== page)
      if (address.startsWith('copies/')) pages = []
      if (address.endsWith('/grading')) proposed = { ...grading, hasCareBonus: false }
      return new Response(null, { status: 204 })
    }
    const detail: AssignmentDetail = {
      assignment: { id: 7, title: 'Dictée 1', kind: 'Dictation', givenOn: '2026-12-01', maxScore: 20, classroomId: 1, classroomName: 'CE2 A', students: 1, received: 1, isExample },
      referenceText: 'Le chat', unassigned: [], results: null, isReadingPaused: false, areStarsOptional: false, questions: [],
      copies: [{ copyId: pages.length ? 5 : null, studentId: 1, firstName: 'Zoé', lastName: 'Bernard', status: pages.length ? 'Received' : null, reading: pages.length ? 'Checked' : null, score: null, pageIds: pages }],
    }
    return json(detail)
  }))
  render(<MemoryRouter initialEntries={[path]}><App /></MemoryRouter>)
  return sent
}
const photo = () => new File(['x'], 'bonne.jpg', { type: 'image/jpeg' })

it('changes the photo of a page while checking, once the new one was looked at', async () => {
  const sent = open('/devoirs/7/copies/1')
  await userEvent.click(await screen.findByRole('button', { name: 'Changer la photo' }))
  expect(screen.getByRole('button', { name: 'Utiliser cette photo' })).toBeDisabled()
  await userEvent.upload(screen.getByLabelText('Nouvelle photo'), photo())
  expect(screen.getByRole('img', { name: 'Aperçu avant l’envoi' })).toBeInTheDocument()
  expect(sent).toEqual([])
  await userEvent.click(screen.getByRole('button', { name: 'Utiliser cette photo' }))
  expect(await screen.findByRole('button', { name: 'page99' })).toBeInTheDocument()
  expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
  expect(sent).toEqual(['PUT pages/10/image'])
})

it('goes back to the reading from beside the photo while grading', async () => {
  open('/devoirs/7/copies/1/correction')
  const link = await screen.findByRole('link', { name: 'Revoir la lecture' })
  expect(screen.getByRole('button', { name: 'Changer la photo' }).parentElement).toContainElement(link)
  await userEvent.click(link)
  expect(await screen.findByRole('button', { name: 'Valider la lecture' })).toBeInTheDocument()
})

it('sends to the new text when the photo is changed while grading', async () => {
  const sent = open('/devoirs/7/copies/1/correction')
  await userEvent.click(await screen.findByRole('button', { name: 'Changer la photo' }))
  await userEvent.upload(screen.getByLabelText('Nouvelle photo'), photo())
  await userEvent.click(screen.getByRole('button', { name: 'Utiliser cette photo' }))
  expect(await screen.findByRole('button', { name: 'Valider la lecture' })).toBeInTheDocument()
  expect(sent).toEqual(['PUT pages/10/image'])
})

it('deletes only the page in sight when there are others, and shows the one that is left', async () => {
  const sent = open('/devoirs/7/copies/1?page=2', { pageIds: [10, 11] })
  await userEvent.click(await screen.findByRole('button', { name: 'Supprimer' }))
  expect(screen.getByRole('radio', { name: 'La page 2 seulement' })).toBeChecked()
  await userEvent.click(screen.getByRole('button', { name: 'Supprimer la page' }))
  expect(await screen.findByRole('button', { name: 'page10' })).toBeInTheDocument()
  expect(sent).toEqual(['DELETE pages/11'])
})

it('deletes the whole copy, then goes back to the assignment', async () => {
  const sent = open('/devoirs/7/copies/1', { pageIds: [10, 11] })
  await userEvent.click(await screen.findByRole('button', { name: 'Supprimer' }))
  await userEvent.click(screen.getByRole('radio', { name: 'Toute la copie, 2 pages' }))
  await userEvent.click(screen.getByRole('button', { name: 'Supprimer la copie' }))
  expect(await screen.findByText('Pas encore reçue')).toBeInTheDocument()
  expect(sent).toEqual(['DELETE copies/5'])
})

it('says why a copy cannot be deleted, and leaves it there', async () => {
  open('/devoirs/7/copies/1', { refusal: 'Une note validée en dépend.' })
  await userEvent.click(await screen.findByRole('button', { name: 'Supprimer' }))
  await userEvent.click(screen.getByRole('button', { name: 'Supprimer la copie' }))
  expect(await screen.findByRole('alert')).toHaveTextContent('Une note validée en dépend.')
  await userEvent.click(screen.getByRole('button', { name: 'Annuler' }))
  expect(screen.getByRole('button', { name: 'page10' })).toBeInTheDocument()
})

it('starts a grading again without the changes made to it', async () => {
  const sent = open('/devoirs/7/copies/1/correction')
  expect(await screen.findByLabelText('+1 pour le soin')).toBeChecked()
  await userEvent.click(screen.getByRole('button', { name: 'Recommencer la correction' }))
  await userEvent.click(screen.getByRole('button', { name: 'Recommencer' }))
  await waitFor(() => expect(screen.getByLabelText('+1 pour le soin')).not.toBeChecked())
  expect(sent).toEqual(['DELETE assignments/7/students/1/grading'])
})

it('does not offer to change the photos of the example', async () => {
  open('/devoirs/7/copies/1', { isExample: true })
  expect(await screen.findByRole('button', { name: 'Supprimer' })).toBeInTheDocument()
  expect(screen.queryByRole('button', { name: 'Changer la photo' })).not.toBeInTheDocument()
})
