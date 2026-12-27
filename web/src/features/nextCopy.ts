import type { AssignmentKind, Copy } from '../api'

/** Every doubt of a dictation is settled first. In maths, the grading itself shows those that can change an answer. */
export const isReadyToGrade = (kind: AssignmentKind) => (copy: Copy) => copy.reading === 'Checked' || (kind === 'Maths' && copy.reading === 'Done')
export const isToCheck = (kind: AssignmentKind) => (copy: Copy) => copy.reading === 'Done' && !isReadyToGrade(kind)(copy)
export const isToGrade = (kind: AssignmentKind) => (copy: Copy) => isReadyToGrade(kind)(copy) && !copy.score?.isApproved

/** The next pupil of the class whose copy is waiting for this step, starting over from the top of the list. */
export function nextCopy(copies: Copy[], studentId: number, isWaiting: (copy: Copy) => boolean): Copy | undefined {
  const start = copies.findIndex(c => c.studentId === studentId) + 1
  return [...copies.slice(start), ...copies.slice(0, start)].find(c => c.studentId !== studentId && isWaiting(c))
}
