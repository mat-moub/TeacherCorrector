/** A photo waiting to be sent. `studentId` is set when the teacher chose the pupil themself. */
export interface PendingPhoto { id: string; file: File; url: string; studentId: number | null; error?: string }
export interface Seat { studentId: number; received: number }

/**
 * Files an ordered pile of photos under the pupils, in class order. A pupil who is absent, whose copy already
 * arrived, or whose photos were chosen by hand is skipped. Photos left over are mapped to null.
 */
export function distribute(photos: PendingPhoto[], seats: Seat[], absent: ReadonlySet<number>, pagesPerCopy: number): Map<string, number | null> {
  const chosen = new Set(photos.map(p => p.studentId))
  const slots = seats
    .filter(s => s.received === 0 && !absent.has(s.studentId) && !chosen.has(s.studentId))
    .flatMap(s => Array.from({ length: pagesPerCopy }, () => s.studentId))
  let next = 0
  return new Map(photos.map(p => [p.id, p.studentId ?? slots[next++] ?? null]))
}
