import type { Place, ReadWord } from '../../api'
import { beside, between } from '../../components/spot'
import type { Spot } from '../../components/spot'

/** A word on the screen. Its id follows it while words are added or removed around it. */
export interface Word extends ReadWord { id: number }
export type Lines = Word[][]

/** A word typed by the teacher, in the same zone of the page as the one it comes with. */
const sure = (id: number, text: string, { zone }: Word, place?: Place, wasDoubtful?: boolean): Word => ({ id, text, alternative: null, isDoubtful: false, isSetAside: false, place, wasDoubtful, zone })
/** Remembers the doubt: the teacher may want to come back to the word. */
const settle = (word: Word): Word => ({ ...word, isDoubtful: false, wasDoubtful: word.isDoubtful || word.wasDoubtful })
/** Keeps what the text replaces, to be chosen again. */
const rewrite = (word: Word, text: string): Word => text === word.text ? settle(word) : { ...settle(word), text, alternative: word.text }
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

/** Whether two texts have the same words, settled and set aside alike. */
export const isSameText = (a: ReadWord[][], b: ReadWord[][]) => {
  const summary = (lines: ReadWord[][]) => JSON.stringify(lines.map(line => line.map(w => [w.text, w.isDoubtful, w.isSetAside])))
  return summary(a) === summary(b)
}

export const keepAll = (lines: Lines): Lines => lines.map(line => line.map(w => isToSettle(w) ? settle(w) : w))

/** Erases the pupil's words of a line; those set aside stay there. */
export const removeLine = (lines: Lines, id: number): Lines =>
  lines.map(line => line.some(w => w.id === id) ? line.filter(w => w.isSetAside) : line).filter(line => line.length > 0)

/** What the pupil really wrote: several words when the readers had joined them, nothing to erase the word. */
export const replaceWord = (lines: Lines, id: number, text: string): Lines => edit(lines, id, (word, fresh) => {
  const parts = split(text)
  if (parts.length === 1) return [rewrite(word, parts[0])]
  return parts.map((part, i) => sure(i === 0 ? id : fresh + i, part, word, word.place, settle(word).wasDoubtful))
})

export const addAfter = (lines: Lines, id: number, text: string): Lines => edit(lines, id, (word, fresh) =>
  [word, ...split(text).map((part, i) => sure(fresh + i, part, word))])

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

/** Where to look on the photo for a word: at its place or, when it is unknown, between the pupil's words around it. The teacher's marks stand anywhere. */
export function findSpot(lines: Lines, id?: number): Spot | undefined {
  const line = lines.find(l => l.some(w => w.id === id))
  if (!line) return undefined
  const index = line.findIndex(w => w.id === id)
  const { place } = line[index]
  if (place) return { place, isExact: true }
  const before = line.findLastIndex((w, i) => i < index && w.place && !w.isSetAside)
  const after = line.findIndex((w, i) => i > index && w.place && !w.isSetAside)
  if (before < 0 && after >= 0) return beside(line[after].place!, 'left', widthOf(line.slice(index, after), line[after]))
  if (after < 0 && before >= 0) return beside(line[before].place!, 'right', widthOf(line.slice(before + 1, index + 1), line[before]))
  return between(line[before]?.place, line[after]?.place)
}

/** Pupils leave wide spaces and draw wide capitals: better a frame too large than a word cut. */
const spaceInLetters = 3

/** The width of some words with their spaces, when they are written as large as the given one. */
const widthOf = (words: Word[], model: Word) => words.reduce((letters, w) => letters + w.text.length + spaceInLetters, 0) * model.place!.width / model.text.length
