import type { PageZone } from '../api'
import { freshPlace, isSamePlace, withFresh } from './frames'
import type { Numbered } from './frames'

/** What a teacher says of a frame. The readers tell more of them apart, but only these change what is graded. */
export type FrameRole = 'Answers' | 'BlankSheet' | 'Around'
export const frameRoles: Record<FrameRole, string> = { Answers: 'Réponses de l’élève', BlankSheet: 'Énoncé sans réponse', Around: 'À ignorer' }

export const roleOf = ({ kind }: PageZone): FrameRole => kind === 'FilledSheet' ? 'Answers' : kind === 'OtherSheet' ? 'Around' : kind

const isRead = (zone: PageZone) => roleOf(zone) !== 'Around'
const isSame = (a: PageZone, b: PageZone) => a.kind === b.kind && a.exercise === b.exercise
  && isSamePlace(a.place, b.place)

/** How many frames have to be read again to go from some zones to others. */
export const countToRead = (before: PageZone[], after: PageZone[]) => after.filter(zone => isRead(zone) && !before.some(b => isSame(b, zone))).length

export const areSame = (a: PageZone[], b: PageZone[]) => a.length === b.length && a.every(zone => b.some(other => isSame(zone, other)))

/** A zone being changed. */
export type Draft = Numbered<PageZone>
export const withFreshZone = (drafts: Draft[]): Draft[] => withFresh(drafts, { kind: 'Answers', exercise: null, place: freshPlace })
export const zonesOf = (drafts: Draft[]): PageZone[] => drafts.map(({ kind, exercise, place }) => ({ kind, exercise, place }))
