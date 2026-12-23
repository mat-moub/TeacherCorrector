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
