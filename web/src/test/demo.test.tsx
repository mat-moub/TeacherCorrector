import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import App from '../App'
import type { AssignmentDetail, Copy, Session } from '../api'

const json = (body: unknown, status = 200) => new Response(JSON.stringify(body), { status })
const visitor: Session = { id: 'v', firstName: 'Essai', lastName: '', email: '', isAdministrator: false, isHead: false, isDemo: true }
const pupil = (number: number, change: Partial<Copy> = {}): Copy =>
  ({ copyId: null, studentId: number, firstName: `Élève ${number}`, lastName: '', status: null, reading: null, score: null, pageIds: [], ...change })
const received = (number: number, change: Partial<Copy> = {}) => pupil(number, { copyId: number, status: 'Received', reading: 'Done', pageIds: [number], ...change })

/** Opens a page during a trial, or before it. `refuse` answers instead of accepting what is sent. What was sent is returned. */
function open(path: string, { session = visitor as Session | null, text = 'Le chat dort.', copies = [pupil(1), pupil(2), pupil(3)], canTryDemo = true, isOver = false, isReadingPaused = false,
  refuse = undefined as ((sent: string) => Response | undefined) | undefined } = {}) {
  const sent: string[] = []
  let signedIn = session
  let referenceText = text
  vi.stubGlobal('fetch', vi.fn(async (url: string, init: RequestInit) => {
    const address = url.replace('/api/', '')
    if (init.method !== 'GET') {
      const request = `${init.method} ${address}`
      sent.push(request)
      const refused = refuse?.(request)
      if (refused) return refused
      if (request === 'POST demo') signedIn = visitor
      if (request === 'PUT assignments/7') referenceText = (JSON.parse(String(init.body)) as { referenceText: string }).referenceText
      if (request === 'DELETE copies/1') copies = copies.map(c => c.studentId === 1 ? pupil(1) : c)
      const student = /students\/(\d)\/pages/.exec(address)
      if (student) copies = copies.map(c => c.studentId === Number(student[1]) ? received(c.studentId, { reading: 'Pending' }) : c)
      return new Response(null, { status: 204 })
    }
    if (address === 'session') return signedIn ? json(signedIn) : new Response(null, { status: 204 })
    if (address === 'account/options') return json({ canSignUp: false, canResetPassword: false, contact: 'contact@site.test', canTryDemo })
    if (isOver) return json({}, 401)
    const sentCopies = copies.filter(c => c.pageIds.length > 0).length
    if (address === 'demo') return json({ assignmentId: 7, photosLeft: 3 - sentCopies, endsAtUtc: '2026-12-24T14:40:00Z' })
    const detail: AssignmentDetail = {
      assignment: { id: 7, title: 'Dictée d’essai', kind: 'Dictation', givenOn: '2026-12-24', maxScore: 20, classroomId: 1, classroomName: 'Classe d’essai', students: 3, received: sentCopies, isExample: false },
      referenceText, copies, unassigned: [], results: null, isReadingPaused, areStarsOptional: false, questions: [],
    }
    return json(detail)
  }))
  render(<MemoryRouter initialEntries={[path]}><App /></MemoryRouter>)
  return sent
}

const file = (name: string) => new File(['x'], name, { type: 'image/jpeg' })

it('starts from the sign-in page, without an account', async () => {
  const sent = open('/', { session: null })
  await userEvent.click(await screen.findByRole('link', { name: 'Essayer sans compte' }))
  await userEvent.click(await screen.findByRole('button', { name: 'Commencer l’essai' }))
  expect(await screen.findByRole('heading', { name: 'Corriger une dictée' })).toBeInTheDocument()
  expect(screen.queryByRole('navigation')).not.toBeInTheDocument()
  expect(sent).toEqual(['POST demo'])
})

it('is not offered while it is closed', async () => {
  open('/', { session: null, canTryDemo: false })
  expect(await screen.findByText(/Pas encore de compte/)).toBeInTheDocument()
  expect(screen.queryByRole('link', { name: 'Essayer sans compte' })).not.toBeInTheDocument()
})

it('tells when to come back', async () => {
  open('/demo', { session: null, refuse: () => json({ detail: 'Vous avez déjà fait un essai il y a peu. Réessayez dans 12 minutes.' }, 429) })
  await userEvent.click(await screen.findByRole('button', { name: 'Commencer l’essai' }))
  expect(await screen.findByRole('alert')).toHaveTextContent('Réessayez dans 12 minutes.')
})

it('goes from the dictated text to the photos, then to the copies', async () => {
  const sent = open('/demo', { text: '' })
  await userEvent.type(await screen.findByLabelText('Texte dicté'), 'Le chat dort.')
  await userEvent.click(screen.getByRole('button', { name: 'Utiliser ce texte' }))
  await userEvent.upload(await screen.findByLabelText('Photos des copies'), [file('a.jpg'), file('b.jpg')])
  // The pupils are only numbers: no name to look for.
  expect(screen.queryByLabelText('Ranger les copies')).not.toBeInTheDocument()
  await userEvent.click(screen.getByRole('button', { name: 'Envoyer 2 photos' }))
  expect(await screen.findByRole('link', { name: 'Voir les copies' })).toHaveAttribute('href', '/devoirs/7')
  expect(sent).toEqual(['PUT assignments/7', 'POST assignments/7/students/1/pages', 'POST assignments/7/students/2/pages'])
  await userEvent.click(screen.getByRole('button', { name: 'Ajouter une copie' }))
  expect(screen.getByText(/Il vous reste 1 photo\./)).toBeInTheDocument()
})

it('waits for the reading as the guide does, then goes to the copy to check', async () => {
  open('/demo', { copies: [received(1, { reading: 'Pending' }), pupil(2), pupil(3)] })
  expect(await screen.findByText('Les copies sont en cours de lecture…')).toBeInTheDocument()
  expect(screen.getByRole('link', { name: 'Voir les copies' })).toHaveAttribute('href', '/devoirs/7')
})

it('goes to the copy that waits for the teacher', async () => {
  open('/demo', { copies: [received(1, { reading: 'Checked' }), received(2), pupil(3)] })
  expect(await screen.findByRole('link', { name: 'Vérifier une copie' })).toHaveAttribute('href', '/devoirs/7/copies/2')
})

it('lets the dictated text be corrected', async () => {
  const sent = open('/demo', { copies: [received(1), pupil(2), pupil(3)] })
  await userEvent.click(await screen.findByRole('button', { name: 'Modifier le texte' }))
  expect(screen.getByLabelText('Texte dicté')).toHaveValue('Le chat dort.')
  await userEvent.type(screen.getByLabelText('Texte dicté'), ' Il rêve.')
  await userEvent.click(screen.getByRole('button', { name: 'Utiliser ce texte' }))
  expect(await screen.findByText('Le chat dort. Il rêve.')).toBeInTheDocument()
  expect(sent).toEqual(['PUT assignments/7'])
})

it('keeps a refused photo on the screen, with the reason', async () => {
  open('/demo', { refuse: sent => sent.includes('students/2') ? json({ detail: 'L’essai est limité à 3 photos.' }, 409) : undefined })
  await userEvent.upload(await screen.findByLabelText('Photos des copies'), [file('a.jpg'), file('b.jpg')])
  await userEvent.click(screen.getByRole('button', { name: 'Envoyer 2 photos' }))
  expect(await screen.findByText('L’essai est limité à 3 photos.')).toBeInTheDocument()
  await waitFor(() => expect(screen.getByRole('button', { name: 'Envoyer 1 photo' })).toBeEnabled())
})

it('shows the copies without what a trial cannot do', async () => {
  open('/devoirs/7', { copies: [received(1), pupil(2), pupil(3)], isReadingPaused: true })
  expect(await screen.findByRole('link', { name: 'Vérifier la lecture de la copie de Élève 1' })).toBeInTheDocument()
  expect(screen.getByText(/aide automatique prévue pour les essais est épuisée/)).toBeInTheDocument()
  expect(screen.queryByRole('button', { name: 'Supprimer' })).not.toBeInTheDocument()
  expect(screen.queryByRole('link', { name: /Envoyer/ })).not.toBeInTheDocument()
})

it('lets a copy sent by mistake be deleted, then sent again', async () => {
  const sent = open('/devoirs/7', { copies: [received(1), pupil(2), pupil(3)] })
  await userEvent.click(await screen.findByRole('button', { name: 'Voir la page 1 de Élève 1' }))
  await userEvent.click(screen.getByRole('button', { name: 'Supprimer' }))
  // The step takes the place of the photo: dialogs never pile up.
  expect(screen.getAllByRole('dialog')).toHaveLength(1)
  await userEvent.click(screen.getByRole('button', { name: 'Supprimer la copie' }))
  await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
  expect(screen.getAllByText('Pas encore reçue')).toHaveLength(3)
  expect(sent).toEqual(['DELETE copies/1'])
  await userEvent.click(screen.getByRole('link', { name: /Étapes/ }))
  expect(await screen.findByText(/Il vous reste 3 photos\./)).toBeInTheDocument()
})

it('tells how to go further once a score is approved', async () => {
  open('/demo', { copies: [received(1, { reading: 'Checked', score: { value: 18, isApproved: true } }), pupil(2), pupil(3)] })
  expect(await screen.findByText('Vous savez corriger une dictée.')).toBeInTheDocument()
  expect(await screen.findByRole('link', { name: 'contact@site.test' })).toBeInTheDocument()
})

it('erases everything when asked', async () => {
  const sent = open('/demo')
  await userEvent.click(await screen.findByRole('button', { name: /Terminer/ }))
  await userEvent.click(screen.getByRole('button', { name: 'Tout effacer' }))
  expect(await screen.findByText('Votre essai est terminé.')).toBeInTheDocument()
  expect(sent).toEqual(['DELETE demo'])
})

it('says that the trial is over when its time has run out', async () => {
  open('/devoirs/7', { isOver: true })
  expect(await screen.findByText('Votre essai est terminé.')).toBeInTheDocument()
})
