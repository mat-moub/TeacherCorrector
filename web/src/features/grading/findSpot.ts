import type { GradedWord } from '../../api'
import { between } from '../../components/spot'
import type { Spot } from '../../components/spot'

/** The page of a graded word, and where to look on it when the place of the word, or of its neighbours, is known. */
export interface PageSpot { pageId: number; spot?: Spot }

/** A forgotten word is looked for between the words written around it. */
export function findSpot(words: GradedWord[], position: number): PageSpot | undefined {
  const { spot } = words[position]
  const before = words.slice(0, position).flatMap(w => w.spot ?? [])
  const after = words.slice(position + 1).flatMap(w => w.spot ?? [])
  const pageId = (spot ?? before.at(-1) ?? after.at(0))?.pageId
  if (pageId === undefined) return undefined
  if (spot?.place) return { pageId, spot: { place: spot.place, isExact: true } }
  const isPlaced = (s: NonNullable<GradedWord['spot']>) => s.pageId === pageId && s.place !== null
  return { pageId, spot: between(before.findLast(isPlaced)?.place ?? undefined, after.find(isPlaced)?.place ?? undefined) }
}
