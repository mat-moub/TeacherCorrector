import type { Place } from '../api'

/** What to look at on a photo. It is not exact when only the words around it could be found. */
export interface Spot { place: Place; isExact: boolean }

const right = (place: Place) => place.left + place.width
const bottom = (place: Place) => place.top + place.height

/** Where a word without a place must be: from the word before it to the one after, or next to the first when they are on two lines. */
export function between(before?: Place, after?: Place): Spot | undefined {
  if (!before || !after) {
    const place = before ?? after
    return place && { place, isExact: false }
  }
  const isSameLine = after.left > before.left && after.top < bottom(before) && before.top < bottom(after)
  if (!isSameLine) return { place: before, isExact: false }
  const top = Math.min(before.top, after.top)
  return {
    place: { left: before.left, top, width: Math.max(right(before), right(after)) - before.left, height: Math.max(bottom(before), bottom(after)) - top },
    isExact: false,
  }
}

/** Where a word at an end of its line must be: on the given side of the only word that could be found, or on that word when the photo ends there. */
export function beside(neighbour: Place, side: 'left' | 'right', width: number): Spot {
  const room = side === 'left' ? neighbour.left : 1 - right(neighbour)
  if (room < width) return { place: neighbour, isExact: false }
  return { place: { ...neighbour, left: side === 'left' ? neighbour.left - width : right(neighbour), width }, isExact: false }
}

const percent = (fraction: number) => `${fraction * 100}%`

/** Puts an element over a place of the photo it stands on. */
export const placeStyle = ({ left, top, width, height }: Place) => ({ left: percent(left), top: percent(top), width: percent(width), height: percent(height) })
