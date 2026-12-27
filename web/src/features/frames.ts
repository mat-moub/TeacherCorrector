import type { Place } from '../api'

/** Something framed on a photo, while the frames are being changed. Its number follows it while others are added or deleted. */
export type Numbered<T> = T & { id: number }

export const numbered = <T extends object>(items: T[]): Numbered<T>[] => items.map((item, id) => ({ ...item, id }))

/** With a frame of its own number after the others. */
export const withFresh = <T extends object>(items: Numbered<T>[], fresh: T): Numbered<T>[] => [...items, { ...fresh, id: Math.max(-1, ...items.map(i => i.id)) + 1 }]

export const isSamePlace = (a: Place, b: Place) => (['left', 'top', 'width', 'height'] as const).every(side => a[side] === b[side])

/** In the middle of the photo, large enough to be grabbed. */
export const freshPlace: Place = { left: 0.2, top: 0.4, width: 0.6, height: 0.2 }

export const wholePhoto: Place = { left: 0, top: 0, width: 1, height: 1 }

/** The smallest place that holds all of them. */
export function around(places: Place[]): Place {
  const left = Math.min(...places.map(p => p.left))
  const top = Math.min(...places.map(p => p.top))
  return { left, top, width: Math.max(...places.map(p => p.left + p.width)) - left, height: Math.max(...places.map(p => p.top + p.height)) - top }
}
