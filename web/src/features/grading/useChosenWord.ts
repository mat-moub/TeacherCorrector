import { useState } from 'react'
import type { GradedWord } from '../../api'
import { findSpot } from './findSpot'
import type { PageSpot } from './findSpot'
import { nextUncertain, uncertainWords } from './uncertainWords'

/** Rather than the mistake, the reading of the chosen word: of that one alone, or of all the uncertain ones in turn. */
type Rereading = 'one' | 'all'
type RewriteWord = (position: number, formerText: string, text: string) => Promise<GradedWord[] | undefined>

/** The word that the teacher looks at in a grading, for its mistake or for its reading. */
export function useChosenWord(words: GradedWord[], rewriteWord: RewriteWord, onLook: (target?: PageSpot) => void) {
  const [selected, setSelected] = useState<number>()
  const [rereading, setRereading] = useState<Rereading>()
  const [rewriting, setRewriting] = useState(false)

  const choose = (position?: number, reread?: Rereading, among = words) => {
    setSelected(position)
    setRereading(reread)
    onLook(position === undefined ? undefined : findSpot(among, position))
  }

  /** Keeps what was read for the chosen word, or corrects it, then goes on to the next uncertain one when they are all looked at. */
  const settle = async (position: number, formerText: string, text: string) => {
    let current: GradedWord[] | undefined = words
    if (text !== formerText) {
      setRewriting(true)
      current = await rewriteWord(position, formerText, text)
      setRewriting(false)
    }
    if (current) choose(rereading === 'all' ? nextUncertain(words, position, current) : undefined, rereading, current)
  }

  return {
    selected, rewriting, settle,
    isRereading: rereading !== undefined,
    select: (position: number) => {
      if (position === selected) choose()
      else choose(position, words[position].mistake ? undefined : 'one')
    },
    reread: (position: number) => choose(position, 'one'),
    rereadUncertain: () => choose(uncertainWords(words)[0], 'all'),
    stopRereading: () => choose(selected !== undefined && words[selected].mistake ? selected : undefined),
  }
}
