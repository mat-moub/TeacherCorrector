import type { AnswerKeyDraft } from '../api'

/** The line that starts a worksheet, as the server finds it (`Grading/Worksheet.cs`). */
const heading = /^[^\S\n]*fiche\s+([\p{L}\d]{1,20})\s*[:.]?\s*$/iu
/** The label of a question, with the star it may have. */
const question = /^\s*(\d*[a-z]?)\*?\)\s*(.+)$/i

export interface PlacedDraft {
  text: string
  /** The name of the worksheet started for the draft. */
  sheet?: string
  /** The labels that its worksheet already had. Only the first question with a label is graded. */
  repeated: string[]
}

const questionsOf = (lines: string[]) => lines.map(line => question.exec(line)).filter(m => m !== null).map(([, label, text]) => ({ label: label.toLowerCase(), text: text.trim() }))
const isMostOf = (part: number, whole: number) => part > 0 && part * 2 >= whole

/**
 * Adds what was read below what is already there: a worksheet may take several photos. When most of its labels are
 * already used for other questions, it is another worksheet, for the pupils of another level.
 */
export function placeDraft(text: string, draft: AnswerKeyDraft): PlacedDraft {
  const lines = text.split('\n')
  const start = lines.findLastIndex(line => heading.test(line))
  const [current, everything, added] = [questionsOf(lines.slice(start + 1)), questionsOf(lines), questionsOf(draft.text.split('\n'))]
  const repeated = draft.questions.map(q => q.label).filter(label => current.some(q => q.label === label))
  const isAlreadyThere = isMostOf(added.filter(q => everything.some(other => other.text === q.text)).length, added.length)
  if (!isMostOf(repeated.length, draft.questions.length) || isAlreadyThere) return { text: join(text, draft.text), repeated }

  const former = start < 0 ? join('Fiche A', text) : text
  const names = new Set(former.split('\n').map(line => heading.exec(line)?.[1].toUpperCase()))
  const sheet = [...'BCDEFGHIJKLMNOPQRSTUVWXYZ'].find(letter => !names.has(letter)) ?? 'Z'
  return { text: join(former, `Fiche ${sheet}`, draft.text), sheet, repeated: [] }
}

const join = (...parts: string[]) => parts.map(part => part.trimEnd()).filter(Boolean).join('\n')
