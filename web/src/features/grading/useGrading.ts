import { useCallback, useEffect, useRef, useState } from 'react'
import { api } from '../../api'
import type { GradedWord, Grading, GradingInput, Mistake } from '../../api'
import { useSaves } from './useSaves'

const hasUnknown = (grading: Grading) => grading.words.some(w => w.mistake?.category === null)

/** A grading and the teacher's changes. The server computes the score, so that there is a single scale. */
export function useGrading(assignmentId: number, studentId: number, proposed: Grading) {
  const { current: grading, latest, saves, error, setError, show, send } = useSaves(proposed)
  const [classifying, setClassifying] = useState(() => hasUnknown(proposed))

  const change = (edit: Partial<GradingInput>) => {
    void send(() => {
      const { length, hasCareBonus } = latest.current
      return api.saveGrading(assignmentId, studentId, { length, hasCareBonus, mistakes: [], ...edit })
    })
  }

  const askCategories = useCallback(async () => {
    try {
      const answer = await api.classifyMistakes(assignmentId, studentId)
      await saves.current
      // Only the categories, and of the same words: the teacher may have changed the rest meanwhile.
      const categoryOf = (word: GradedWord, position: number) => {
        const answered = answer.words[position]
        return answered?.written === word.written && answered.expected === word.expected ? answered.mistake?.category ?? null : null
      }
      show({
        ...latest.current,
        words: latest.current.words.map((w, i) => w.mistake?.category === null ? { ...w, mistake: { ...w.mistake, category: categoryOf(w, i) } } : w),
      })
    } catch (e) {
      setError((e as Error).message)
    } finally {
      setClassifying(false)
    }
  }, [assignmentId, studentId, latest, saves, setError, show])

  const started = useRef(false)
  useEffect(() => {
    if (started.current || !hasUnknown(proposed)) return
    started.current = true
    void askCategories()
  }, [askCategories, proposed])

  const retryCategories = () => {
    setClassifying(true)
    void askCategories()
  }

  /** Returns the words of the new grading, or nothing when the correction is refused. */
  const rewriteWord = async (position: number, formerText: string, text: string) => {
    if (!await send(() => api.rewriteWord(assignmentId, studentId, position, formerText, text))) return undefined
    if (hasUnknown(latest.current)) retryCategories()
    return latest.current.words
  }

  return {
    grading, classifying, error, rewriteWord, retryCategories,
    hasUnknown: hasUnknown(grading),
    changeMistake: (position: number, mistake: Mistake) => change({ mistakes: [{ ...mistake, position }] }),
    changeLength: (length: number) => change({ length }),
    changeCare: (hasCareBonus: boolean) => change({ hasCareBonus }),
    approve: () => send(() => api.approveGrading(assignmentId, studentId)),
    reopen: () => send(() => api.reopenGrading(assignmentId, studentId)),
  }
}
