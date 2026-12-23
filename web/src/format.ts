import type { StudentInput } from './api'

/** "3 élèves", "1 élève", "0 élève": French keeps the singular below two. */
export const count = (n: number, one: string, many = `${one}s`) => `${n} ${n < 2 ? one : many}`

/** The last name is missing for a pupil added from the first name on a copy. */
export const fullName = (pupil: StudentInput) => `${pupil.firstName} ${pupil.lastName}`.trim()

/** A name inside a sentence, never separated from its marks at the end of a line. */
export const quote = (name: string) => `«\u00a0${name}\u00a0»`

/** A score as teachers write it: 16,9. */
export const formatScore = (score: number) => score.toLocaleString('fr-FR', { maximumFractionDigits: 1 })

/** A calendar day from the API ("2026-12-17"), read as a local day so that no time zone shifts it. */
export const formatDay = (day: string) =>
  new Date(`${day}T00:00:00`).toLocaleDateString('fr-FR', { day: 'numeric', month: 'long', year: 'numeric' })

/** "8 déc.", under a bar of a chart. */
export const formatShortDay = (day: string) => new Date(`${day}T00:00:00`).toLocaleDateString('fr-FR', { day: 'numeric', month: 'short' })

/** "Mercredi 23 décembre", as pupils write it at the top of the page. */
export const formatWeekday = (day: string) => {
  const text = new Date(`${day}T00:00:00`).toLocaleDateString('fr-FR', { weekday: 'long', day: 'numeric', month: 'long' })
  return text[0].toUpperCase() + text.slice(1)
}

/** "16:40", on the clock of the reader, for a moment given by the API. */
export const formatTime = (moment: string) => new Date(moment).toLocaleTimeString('fr-FR', { hour: '2-digit', minute: '2-digit' })

export const today = () => new Date().toLocaleDateString('sv-SE')

/**
 * Reads a pasted class list, one pupil per line. "Nom;Prénom" (also with a tab or a comma, as copied from a
 * spreadsheet) or "Prénom Nom", where the first word is the first name.
 */
export function parseStudents(text: string): { students: StudentInput[]; rejected: string[] } {
  const students: StudentInput[] = []
  const rejected: string[] = []
  for (const line of text.split('\n').map(l => l.trim()).filter(Boolean)) {
    const columns = line.split(/[;\t,]/).map(c => c.trim()).filter(Boolean)
    const words = line.split(/\s+/)
    if (columns.length === 2) students.push({ lastName: columns[0], firstName: columns[1] })
    else if (columns.length === 1 && words.length > 1) students.push({ firstName: words[0], lastName: words.slice(1).join(' ') })
    else rejected.push(line)
  }
  return { students, rejected }
}
