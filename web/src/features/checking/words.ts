import type { Place, ReadWord } from '../../api'
import type { Spot } from '../../components/PagePhoto'

/** A word on the screen. Its id follows it while words are added or removed around it. */
export interface Word extends ReadWord { id: number }
export type Lines = Word[][]

const sure = (id: number, text: string, place?: Place): Word => ({ id, text, alternative: null, isDoubtful: false, isSetAside: false, place })
const split = (text: string) => text.split(/\s+/).filter(Boolean)

export function numberWords(lines: ReadWord[][]): Lines {
  let id = 0
  return lines.map(line => line.map(word => ({ ...word, id: id++ })))
}

/** Nobody has to check a word that is not graded. */
const isToSettle = (word: ReadWord) => word.isDoubtful && !word.isSetAside

export const countDoubts = (lines: Lines) => lines.flat().filter(isToSettle).length

export const countSetAside = (lines: Lines) => lines.flat().filter(w => w.isSetAside).length

/** Puts back in the text a word that was taken for something else. */
export const putBack = (lines: Lines, id: number): Lines => lines.map(line => line.map(w => w.id === id ? { ...w, isSetAside: false } : w))

export const keepAll = (lines: Lines): Lines => lines.map(line => line.map(w => isToSettle(w) ? sure(w.id, w.text, w.place) : w))

/** Erases the pupil's words of a line; those set aside stay there. */
export const removeLine = (lines: Lines, id: number): Lines =>
  lines.map(line => line.some(w => w.id === id) ? line.filter(w => w.isSetAside) : line).filter(line => line.length > 0)

/** What the pupil really wrote: several words when the readers had joined them, nothing to erase the word. */
export const replaceWord = (lines: Lines, id: number, text: string): Lines => edit(lines, id, (word, fresh) =>
  split(text).map((part, i) => sure(i === 0 ? id : fresh + i, part, word.place)))

export const addAfter = (lines: Lines, id: number, text: string): Lines => edit(lines, id, (word, fresh) =>
  [word, ...split(text).map((part, i) => sure(fresh + i, part))])

function edit(lines: Lines, id: number, change: (word: Word, freshId: number) => Word[]): Lines {
  const freshId = Math.max(...lines.flat().map(w => w.id)) + 1
  return lines.map(line => line.flatMap(w => w.id === id ? change(w, freshId) : [w])).filter(line => line.length > 0)
}

/** The doubtful word that comes after the one just settled, starting over from the top at the end of the page. */
export function nextDoubt(before: Lines, after: Lines, id?: number): number | undefined {
  const doubts = new Set(after.flat().filter(isToSettle).map(w => w.id))
  const order = before.flat().map(w => w.id)
  const start = id === undefined ? 0 : order.indexOf(id) + 1
  return [...order.slice(start), ...order.slice(0, start)].find(w => doubts.has(w))
}

/** Where to look on the photo for a word: at its place or, when it is unknown, from the word before it to the one after. */
export function findSpot(lines: Lines, id?: number): Spot | undefined {
  const line = lines.find(l => l.some(w => w.id === id))
  if (!line) return undefined
  const index = line.findIndex(w => w.id === id)
  const { place } = line[index]
  if (place) return { place, isExact: true }
  const around = [line.slice(0, index).findLast(w => w.place), line.slice(index + 1).find(w => w.place)].flatMap(w => w?.place ?? [])
  return around.length > 0 ? { place: surround(around), isExact: false } : undefined
}

function surround(places: Place[]): Place {
  const left = Math.min(...places.map(p => p.left))
  const top = Math.min(...places.map(p => p.top))
  const right = Math.max(...places.map(p => p.left + p.width))
  const bottom = Math.max(...places.map(p => p.top + p.height))
  return { left, top, width: right - left, height: bottom - top }
}
