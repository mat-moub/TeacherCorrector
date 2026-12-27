import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useState } from 'react'
import { expect, it, vi } from 'vitest'
import type { AnswerKeyDraft } from '../api'
import { AnswerKeyField } from '../features/AnswerKeyField'

// jsdom cannot draw: the framed part is made up.
vi.mock('../features/cropPhoto', () => ({ cropPhoto: async () => new File(['cadre'], 'texte.jpg', { type: 'image/jpeg' }) }))

const draft: AnswerKeyDraft = {
  text: '1. Calcule\n1a) 18/3 = 6\n1b) 25 - 8 = 17\n1c) 17/5 = …',
  questions: [{ label: '1a', source: 'Photo' }, { label: '1b', source: 'Replaced' }, { label: '1c', source: 'Missing' }],
}

function Form({ initial }: { initial: string }) {
  const [text, setText] = useState(initial)
  return <AnswerKeyField value={text} onChange={setText} />
}

/** Opens the field and sends a photo. The addresses called are returned. */
async function read(initial: string, answer: () => Response = () => new Response(JSON.stringify(draft))) {
  const sent: string[] = []
  vi.stubGlobal('fetch', vi.fn(async (url: string) => { sent.push(url); return answer() }))
  render(<Form initial={initial} />)
  await userEvent.upload(screen.getByLabelText('Photo de l’exercice'), new File(['x'], 'fiche.jpg', { type: 'image/jpeg' }))
  expect(sent).toEqual([])
  expect(screen.getByText(/sans le nom de l’élève/)).toBeInTheDocument()
  await userEvent.click(screen.getByRole('button', { name: 'Lire ces exercices' }))
  await waitFor(() => expect(sent).toEqual(['/api/answer-key/photo']))
}
const field = () => screen.getByLabelText('Énoncé et réponses attendues')

it('fills in the questions of a photo, and says which ones to look at', async () => {
  await read('')
  await waitFor(() => expect(field()).toHaveValue(draft.text))
  expect(screen.getByText(/3 questions lues/)).toBeInTheDocument()
  expect(screen.getAllByRole('listitem').map(item => item.textContent)).toEqual([
    '1c : à compléter, à la place de « … ».',
    expect.stringMatching(/^1b : réponse fausse sur la photo/),
  ])
})

it('adds a photo below what is typed, points out a label used twice, and can take it back', async () => {
  await read('1a) 2 + 2 = 4\n')
  await waitFor(() => expect(field()).toHaveValue(`1a) 2 + 2 = 4\n${draft.text}`))
  expect(screen.getByText(/numéro déjà utilisé/)).toHaveTextContent(/^1a :/)
  await userEvent.click(screen.getByRole('button', { name: 'Retirer ce qui a été lu' }))
  expect(field()).toHaveValue('1a) 2 + 2 = 4\n')
  expect(screen.queryByText(/questions lues/)).not.toBeInTheDocument()
})

it('no longer offers to go back once the text is changed by hand', async () => {
  await read('')
  await userEvent.type(await screen.findByDisplayValue(/Calcule/), ' ')
  expect(screen.queryByRole('button', { name: 'Retirer ce qui a été lu' })).not.toBeInTheDocument()
})

it('keeps what was typed when nothing could be read', async () => {
  await read('1a) 2 + 2 = 4', () => new Response(JSON.stringify({ detail: 'Reprenez la photo.' }), { status: 400 }))
  expect(await screen.findByRole('alert')).toHaveTextContent('Reprenez la photo.')
  expect(field()).toHaveValue('1a) 2 + 2 = 4')
})
