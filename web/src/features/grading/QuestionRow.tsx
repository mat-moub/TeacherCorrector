import { Check, Star, X } from '@phosphor-icons/react'
import type { ReactNode } from 'react'
import type { AnswerFinding, GradedQuestion } from '../../api'
import { inSightClass, useInSight } from '../../components/useInSight'

/** What the comparison noticed, when the answer alone does not tell it. */
const notes: Partial<Record<AnswerFinding, string>> = {
  NoAnswer: 'Pas de réponse',
  NotFound: 'Pas trouvée sur la copie',
  OtherForm: 'Bonne valeur, écrite autrement',
  WrongStep: 'Bonne réponse, mais une étape est fausse',
  Unclear: 'Réponse à lire vous-même',
  Unnumbered: 'Réponse sans numéro : est-ce bien celle de cette question ?',
}

/** What to look at before deciding, when an answer may be somewhere else. */
function noteOf({ finding, isRight, writtenBeside, expectedBeside, otherReading }: GradedQuestion) {
  if (expectedBeside) return `C’est la réponse attendue en ${expectedBeside} : est-elle au bon endroit ?`
  if (writtenBeside) return `Peut-être écrite à côté de ${writtenBeside}`
  if (isRight === null && otherReading !== null) return otherReading ? `Lecture à confirmer, peut-être : ${otherReading.replaceAll('\n', ' ; ')}` : 'Lecture à confirmer : une partie de la réponse est peu lisible'
  if (finding === 'NotFound' && isRight === null) return 'Pas trouvée, mais une partie de la copie n’est pas corrigée : voyez sous les questions'
  return notes[finding]
}

interface Props {
  question: GradedQuestion
  selected: boolean
  locked: boolean
  /** Shows the answer on the photo. */
  onLook: () => void
  onDecide: (isRight: boolean) => void
}

/** The answer of the pupil next to the expected one, and whether it is right. */
export function QuestionRow({ question, selected, locked, onLook, onDecide }: Props) {
  const { label, isStarred, isOptional, expected, written, isRight } = question
  const note = noteOf(question)
  const ref = useInSight(selected)
  return (
    <li className={`flex flex-wrap items-center justify-between gap-x-3 gap-y-1 border-b border-rule py-2 ${isRight === null && !isOptional ? '-mx-2 rounded bg-margin-soft px-2' : ''}`}>
      <button ref={ref} type="button" aria-pressed={selected} onClick={onLook} disabled={!question.spot}
        className={`min-h-11 min-w-0 flex-1 basis-56 rounded px-1 text-left enabled:hover:bg-blotter ${inSightClass} ${selected ? 'ring-2 ring-ink' : ''}`}>
        <span className="font-school text-lg 2xl:text-xl">
          <b>{label}</b>{isStarred && <><Star size={14} weight="fill" aria-hidden className="ml-1 inline" /><span className="sr-only"> avec une étoile</span></>}{' '}
          <span className="whitespace-pre-line">{written ?? '…'}</span>
        </span>
        {isRight !== true && <span className="block text-sm">Attendu : <b className="font-school text-base">{expected}</b></span>}
        {note && <span className={`block text-sm font-semibold ${isRight === null ? 'text-alert' : 'text-pencil'}`}>{note}</span>}
        {isOptional && <span className="block text-sm text-pencil">Facultative : ne compte pas dans la note</span>}
      </button>
      <fieldset disabled={locked} className="flex gap-1">
        <legend className="sr-only">Question {label}</legend>
        <Verdict chosen={isRight === true} chosenClass="border-done bg-done text-white" onChoose={() => onDecide(true)}><Check size={18} weight="bold" aria-hidden />Juste</Verdict>
        <Verdict chosen={isRight === false} chosenClass="border-alert bg-alert text-white" onChoose={() => onDecide(false)}><X size={18} weight="bold" aria-hidden />Faux</Verdict>
      </fieldset>
    </li>
  )
}

function Verdict({ chosen, chosenClass, onChoose, children }: { chosen: boolean; chosenClass: string; onChoose: () => void; children: ReactNode }) {
  return (
    <button type="button" aria-pressed={chosen} onClick={() => { if (!chosen) onChoose() }}
      className={`flex min-h-11 items-center gap-1 rounded-md border px-2.5 text-sm font-semibold disabled:cursor-not-allowed ${chosen ? chosenClass : 'border-rule bg-paper enabled:hover:border-ink disabled:opacity-50'}`}>
      {children}
    </button>
  )
}
