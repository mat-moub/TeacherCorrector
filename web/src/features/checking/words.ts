import type { ReadWord } from '../../api'

/** A word on the screen. Its id follows it while words are added or removed around it. */
export interface Word extends ReadWord { id: number }
export type Lines = Word[][]

const sure = (id: number, text: string): Word => ({ id, text, alternative: null, isDoubtful: false })
const split = (text: string) => text.split(/\s+/).filter(Boolean)

export function numberWords(lines: ReadWord[][]): Lines {
  let id = 0
  return lines.map(line => line.map(word => ({ ...word, id: id++ })))
}

export const countDoubts = (lines: Lines) => lines.flat().filter(w => w.isDoubtful).length

export const keepAll = (lines: Lines): Lines => lines.map(line => line.map(w => w.isDoubtful ? sure(w.id, w.text) : w))

export const removeLine = (lines: Lines, id: number): Lines => lines.filter(line => line.every(w => w.id !== id))

/** What the pupil really wrote: several words when the readers had joined them, nothing to erase the word. */
export const replaceWord = (lines: Lines, id: number, text: string): Lines => edit(lines, id, (_, fresh) =>
  split(text).map((part, i) => sure(i === 0 ? id : fresh + i, part)))

export const addAfter = (lines: Lines, id: number, text: string): Lines => edit(lines, id, (word, fresh) =>
  [word, ...split(text).map((part, i) => sure(fresh + i, part))])

function edit(lines: Lines, id: number, change: (word: Word, freshId: number) => Word[]): Lines {
  const freshId = Math.max(...lines.flat().map(w => w.id)) + 1
  return lines.map(line => line.flatMap(w => w.id === id ? change(w, freshId) : [w])).filter(line => line.length > 0)
}

/** The doubtful word that comes after the one just settled, starting over from the top at the end of the page. */
export function nextDoubt(before: Lines, after: Lines, id?: number): number | undefined {
  const doubts = new Set(after.flat().filter(w => w.isDoubtful).map(w => w.id))
  const order = before.flat().map(w => w.id)
  const start = id === undefined ? 0 : order.indexOf(id) + 1
  return [...order.slice(start), ...order.slice(0, start)].find(w => doubts.has(w))
}
