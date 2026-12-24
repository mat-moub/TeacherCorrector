import { useRef, useState } from 'react'
import { api } from '../../api'
import type { ReadWord } from '../../api'
import { nextDoubt, numberWords } from './words'
import type { Lines } from './words'

const forApi = (lines: Lines): ReadWord[][] => lines.map(line => line.map(({ text, alternative, isDoubtful, isSetAside, place, wasDoubtful }) => ({ text, alternative, isDoubtful, isSetAside, place, wasDoubtful })))

/** The text of a page being checked. Every change is saved at once, so that the teacher can stop and come back. */
export function useChecking(pageId: number, read: ReadWord[][]) {
  const [lines, setLines] = useState(() => numberWords(read))
  const [selected, setSelected] = useState(() => nextDoubt(lines, lines))
  const [history, setHistory] = useState<Lines[]>([])
  const [error, setError] = useState<string>()
  // One save after the other: an older text must not arrive last.
  const saves = useRef(Promise.resolve(true))

  const save = (text: Lines, isChecked: boolean) => {
    saves.current = saves.current.then(async () => {
      try {
        await api.saveReading(pageId, forApi(text), isChecked)
        setError(undefined)
        return true
      } catch (e) {
        setError(`Vos corrections ne sont pas enregistrées. ${(e as Error).message}`)
        return false
      }
    })
    return saves.current
  }

  const change = (next: Lines) => {
    setHistory(h => [...h, lines])
    setLines(next)
    setSelected(nextDoubt(lines, next, selected))
    void save(next, false)
  }

  const goBackTo = (text: Lines) => {
    setLines(text)
    setSelected(nextDoubt(text, text))
    void save(text, false)
  }

  const undo = () => {
    const previous = history.at(-1)
    if (!previous) return
    setHistory(h => h.slice(0, -1))
    goBackTo(previous)
  }

  /** Forgets every correction, those of another day too. Can be undone like one of them. */
  const restore = (original: ReadWord[][]) => {
    setHistory(h => [...h, lines])
    goBackTo(numberWords(original))
  }

  return { lines, selected, select: setSelected, change, undo, restore, canUndo: history.length > 0, error, approve: () => save(lines, true) }
}
