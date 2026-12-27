import { act, fireEvent, render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { Place, SourceFrame } from '../api'
import { cropPhoto } from '../features/cropPhoto'
import { around, wholePhoto } from '../features/frames'
import { PhotoFrame } from '../features/PhotoFrame'

// jsdom cannot draw: the framed part is made up.
vi.mock('../features/cropPhoto', () => ({ cropPhoto: vi.fn(async () => new File(['cadre'], 'texte.jpg', { type: 'image/jpeg' })) }))
beforeEach(() => vi.mocked(cropPhoto).mockClear())

const left: SourceFrame = { kind: 'Text', place: { left: 0.1, top: 0.2, width: 0.4, height: 0.5 } }
const right: SourceFrame = { kind: 'Text', place: { left: 0.6, top: 0.2, width: 0.3, height: 0.4 } }

/** Opens the photo, once shown by the browser. `answer` tells what is found on it. */
function open(find: () => Promise<SourceFrame[]>) {
  const onFramed = vi.fn()
  const finder = vi.fn(find)
  render(<PhotoFrame photo={new File(['x'], 'page.jpg')} title="Texte à lire" hint="" action="Lire" find={finder} onFramed={onFramed} onClose={() => {}} />)
  fireEvent.load(screen.getByAltText('Feuille à encadrer'))
  return { onFramed, finder }
}
const areas = (call: number): Place[] => vi.mocked(cropPhoto).mock.calls[call][1]
const button = (name: string | RegExp) => screen.queryByRole('button', { name })

it('proposes the frames found on the photo, and reads them together', async () => {
  const { onFramed, finder } = open(async () => [left, right])
  await userEvent.click(await screen.findByRole('button', { name: 'Choisir le cadre 1 : Texte' }))
  expect(button('Revenir aux cadres trouvés')).not.toBeInTheDocument()
  await userEvent.click(button('Lire')!)
  await waitFor(() => expect(onFramed).toHaveBeenCalledOnce())
  expect(finder).toHaveBeenCalledOnce()
  expect(areas(0)).toEqual([wholePhoto])
  expect(areas(1)).toEqual([left.place, right.place])
})

it('lets the teacher delete, add and move a frame, then go back', async () => {
  open(async () => [left, right])
  await userEvent.click(await screen.findByRole('button', { name: 'Choisir le cadre 2 : Texte' }))
  await userEvent.click(button('Supprimer ce cadre')!)
  // The last one cannot be deleted: there would be nothing to read.
  expect(button('Supprimer ce cadre')).not.toBeInTheDocument()
  await userEvent.click(button('Ajouter un cadre')!)
  button('Déplacer le cadre avec les flèches')!.focus()
  await userEvent.keyboard('{ArrowDown}')
  await userEvent.click(button('Lire')!)
  await waitFor(() => expect(cropPhoto).toHaveBeenCalledTimes(2))
  expect(areas(1)[0]).toEqual(left.place)
  expect(areas(1)[1].top).toBeCloseTo(0.42)

  await userEvent.click(button('Revenir aux cadres trouvés')!)
  expect(button('Choisir le cadre 2 : Texte')).toBeInTheDocument()
  expect(button('Revenir aux cadres trouvés')).not.toBeInTheDocument()
})

it('keeps what the teacher framed while the text was looked for', async () => {
  let answer: (found: SourceFrame[]) => void = () => {}
  open(() => new Promise(resolve => { answer = resolve }))
  expect(await screen.findByText(/Recherche de ce qu’il faut lire/)).toBeInTheDocument()
  button('Déplacer le cadre avec les flèches')!.focus()
  await userEvent.keyboard('{ArrowDown}')
  await waitFor(() => expect(cropPhoto).toHaveBeenCalledOnce())
  await act(async () => answer([left, right]))
  expect(button(/Choisir le cadre/)).not.toBeInTheDocument()
  await userEvent.click(await screen.findByRole('button', { name: 'Revenir aux cadres trouvés' }))
  expect(button('Choisir le cadre 2 : Texte')).toBeInTheDocument()
})

it.each([
  ['nothing is found', async () => []],
  ['the search fails', async () => { throw new Error('Service indisponible') }],
])('leaves the frame to the teacher when %s', async (_, find) => {
  const { onFramed } = open(find)
  expect(await screen.findByText(/Placez le cadre vous-même/)).toBeInTheDocument()
  expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  await userEvent.click(button('Lire')!)
  await waitFor(() => expect(onFramed).toHaveBeenCalledOnce())
})

describe('the place around several frames', () => {
  it('goes from the first side to the last one', () => {
    const place = around([left.place, right.place])
    expect([place.left, place.top]).toEqual([0.1, 0.2])
    expect(place.width).toBeCloseTo(0.8)
    expect(place.height).toBeCloseTo(0.5)
  })
})
