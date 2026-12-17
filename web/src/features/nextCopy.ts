import type { Copy } from '../api'

export const isToCheck = (copy: Copy) => copy.reading === 'Done'
export const isToGrade = (copy: Copy) => copy.reading === 'Checked' && !copy.score?.isApproved

/** The next pupil of the class whose copy is waiting for this step, starting over from the top of the list. */
export function nextCopy(copies: Copy[], studentId: number, isWaiting: (copy: Copy) => boolean): Copy | undefined {
  const start = copies.findIndex(c => c.studentId === studentId) + 1
  return [...copies.slice(start), ...copies.slice(0, start)].find(c => c.studentId !== studentId && isWaiting(c))
}
