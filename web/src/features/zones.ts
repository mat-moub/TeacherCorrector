import type { PageZone, Place } from '../api'

/** What a teacher says of a frame. The readers tell more of them apart, but only these change what is graded. */
export type FrameRole = 'Answers' | 'BlankSheet' | 'Around'
export const frameRoles: Record<FrameRole, string> = { Answers: 'Réponses de l’élève', BlankSheet: 'Énoncé sans réponse', Around: 'À ignorer' }

export const roleOf = ({ kind }: PageZone): FrameRole => kind === 'FilledSheet' ? 'Answers' : kind === 'OtherSheet' ? 'Around' : kind

const isRead = (zone: PageZone) => roleOf(zone) !== 'Around'
const isSame = (a: PageZone, b: PageZone) => a.kind === b.kind && a.exercise === b.exercise
  && (['left', 'top', 'width', 'height'] as const).every(side => a.place[side] === b.place[side])

/** How many frames have to be read again to go from some zones to others. */
export const countToRead = (before: PageZone[], after: PageZone[]) => after.filter(zone => isRead(zone) && !before.some(b => isSame(b, zone))).length

export const areSame = (a: PageZone[], b: PageZone[]) => a.length === b.length && a.every(zone => b.some(other => isSame(zone, other)))

/** In the middle of the page, large enough to be grabbed. */
const freshPlace: Place = { left: 0.2, top: 0.4, width: 0.6, height: 0.2 }

/** A zone being changed. Its number follows it while others are added or deleted. */
export interface Draft extends PageZone { id: number }
export const draftsOf = (zones: PageZone[]): Draft[] => zones.map((zone, id) => ({ ...zone, id }))
export const freshDraft = (drafts: Draft[]): Draft => ({ id: Math.max(-1, ...drafts.map(d => d.id)) + 1, kind: 'Answers', exercise: null, place: freshPlace })
export const zonesOf = (drafts: Draft[]): PageZone[] => drafts.map(({ kind, exercise, place }) => ({ kind, exercise, place }))
