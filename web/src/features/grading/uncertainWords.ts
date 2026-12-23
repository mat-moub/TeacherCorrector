import type { GradedWord } from '../../api'

/** A word of the page can be graded in several parts: "s'installe", or a word and the mark after it. */
const isSameReading = (a?: GradedWord, b?: GradedWord) =>
  a?.reading && b?.reading ? a.spot?.pageId === b.spot?.pageId && a.reading.numbers[0] === b.reading.numbers[0] : false

/** Where the readers disagreed, in the order of the text. What was read as a single word is looked at once. */
export const uncertainWords = (words: GradedWord[]): number[] => words.flatMap((word, position) => {
  const before = words[position - 1]
  return word.reading?.isUncertain && !(before?.reading?.isUncertain && isSameReading(before, word)) ? [position] : []
})

/** The uncertain word that follows a given one, once that one is corrected: its correction may have added or removed words, but not after it. */
export function nextUncertain(before: GradedWord[], position: number, after: GradedWord[]): number | undefined {
  const wordsLeft = before.length - before.findLastIndex(word => isSameReading(word, before[position])) - 1
  return uncertainWords(after).find(p => p >= after.length - wordsLeft)
}
