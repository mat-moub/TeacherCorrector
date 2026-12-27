import { api } from '../../api'
import type { MathsGrading, MathsGradingInput } from '../../api'
import { useSaves } from './useSaves'

/** The grading of a maths copy and the teacher's changes. The server computes the score, so that there is a single scale. */
export function useMathsGrading(assignmentId: number, studentId: number, proposed: MathsGrading) {
  const { current: grading, latest, error, send } = useSaves(proposed)
  const change = (edit: Partial<MathsGradingInput>) => {
    void send(() => api.saveMathsGrading(assignmentId, studentId, { hasCareBonus: latest.current.hasCareBonus, questions: [], ...edit }))
  }
  return {
    grading, error,
    decide: (label: string, isRight: boolean) => change({ questions: [{ label, isRight }] }),
    changeCare: (hasCareBonus: boolean) => change({ hasCareBonus }),
    chooseSheet: (sheet: string) => { void send(() => api.chooseSheet(assignmentId, studentId, sheet)) },
    approve: () => send(() => api.approveMathsGrading(assignmentId, studentId)),
    reopen: () => send(() => api.reopenMathsGrading(assignmentId, studentId)),
  }
}
