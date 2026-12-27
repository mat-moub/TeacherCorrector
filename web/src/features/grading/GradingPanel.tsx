import { ArrowClockwise, Eye, X } from '@phosphor-icons/react'
import { useState } from 'react'
import type { Grading } from '../../api'
import { Field } from '../../components/fields'
import { Button, ErrorNote, ToolButton, Working } from '../../components/ui'
import { count } from '../../format'
import { WordEditor } from '../checking/WordEditor'
import { CheckField } from './CheckField'
import type { PageSpot } from './findSpot'
import { GradedText } from './GradedText'
import { GradingActions } from './GradingActions'
import { MistakeEditor } from './MistakeEditor'
import { ScoreHead } from './ScoreHead'
import { uncertainWords } from './uncertainWords'
import { useChosenWord } from './useChosenWord'
import { useGrading } from './useGrading'

interface Props {
  assignmentId: number
  studentId: number
  proposed: Grading
  /** Tells where the chosen mistake is on the photos. */
  onLook: (target?: PageSpot) => void
  onApproved: () => Promise<void>
  /** The score no longer counts in the results of the class. */
  onReopened: () => Promise<void>
  /** Prepares the grading anew, without the teacher's changes. */
  onRestart: () => Promise<void>
}

/** The proposed grading of a dictation, which the teacher adjusts, then approves. */
export function GradingPanel({ assignmentId, studentId, proposed, onLook, onApproved, onReopened, onRestart }: Props) {
  const { grading, classifying, hasUnknown, error, rewriteWord, changeMistake, changeLength, changeCare, approve, reopen, retryCategories } = useGrading(assignmentId, studentId, proposed)
  const { selected, isRereading, rewriting, select, reread, rereadUncertain, stopRereading, settle } = useChosenWord(grading.words, rewriteWord, onLook)
  const locked = grading.isApproved
  const uncertain = uncertainWords(grading.words).length
  const word = selected === undefined ? undefined : grading.words[selected]
  const forgotten = grading.words.filter(w => w.isWithinLength && w.mistake?.category === 'Missing').length
  return (
    // While a word is being corrected, the others may move: nothing else can be changed.
    <div inert={rewriting}>
      <ScoreHead grading={grading} aside={<> <span className="text-lg text-pencil">({grading.percent} %)</span></>}>
        <p className="mt-1">{count(grading.length, 'mot')}, {count(grading.countedMistakes, 'erreur comptée', 'erreurs comptées')}{grading.hasCareBonus ? ', +1 pour le soin' : ''}</p>
        {forgotten > 0 && <p className="mt-1 font-semibold text-alert">{count(forgotten, 'mot oublié', 'mots oubliés')}</p>}
        {uncertain > 0 && !locked && (
          <div className="mt-2 flex flex-wrap items-center justify-between gap-x-3 gap-y-1">
            <p>{count(uncertain, 'mot incertain', 'mots incertains')} à la lecture</p>
            <Button aria-label="Revoir les mots incertains" onClick={rereadUncertain}><Eye size={20} aria-hidden />Revoir</Button>
          </div>
        )}
      </ScoreHead>
      <ErrorNote>{error}</ErrorNote>
      {classifying && <output className="mb-3 block text-pencil"><Working>Recherche du type des erreurs…{locked ? '' : ' Vous pouvez déjà corriger.'}</Working></output>}
      {!classifying && hasUnknown && (
        <div className="mb-3 flex flex-wrap items-center gap-3">
          <p>Certains types d’erreurs n’ont pas été trouvés.</p>
          <Button onClick={retryCategories}><ArrowClockwise size={20} aria-hidden />Réessayer</Button>
        </div>
      )}
      <GradedText words={grading.words} selected={selected} canReread={!locked} onSelect={select} />
      {word?.reading && isRereading && selected !== undefined && (
        <WordEditor key={`${selected} ${word.reading.text}`} word={word.reading} busy={rewriting} onReplace={text => void settle(selected, word.reading!.text, text)}
          tools={<ToolButton label="Fermer la lecture du mot" icon={<X size={22} aria-hidden />} onClick={stopRereading}>Fermer</ToolButton>} />
      )}
      {word?.mistake && !isRereading && selected !== undefined && (
        <MistakeEditor word={word} mistake={word.mistake} locked={locked} onChange={m => changeMistake(selected, m)} onReread={() => reread(selected)} />
      )}
      {grading.outside.length > 0 && <p className="mt-4 text-sm text-pencil">Hors de la dictée, non corrigé : {grading.outside.join(' ')}</p>}
      <div className="mt-6 grid gap-3 border-t border-rule pt-4">
        <LengthField key={grading.length} length={grading.length} max={grading.textWords} disabled={locked} onChange={changeLength} />
        <CheckField label="+1 pour le soin" checked={grading.hasCareBonus} disabled={locked} onChange={changeCare} />
      </div>
      <GradingActions isApproved={locked} approve={approve} reopen={reopen} onApproved={onApproved} onReopened={onReopened} onRestart={onRestart}
        restartNote="Vos choix sur les erreurs, le nombre de mots et le soin seront oubliés, et la correction proposée à nouveau. Le texte de la copie ne change pas." />
    </div>
  )
}

/** Saved when the teacher leaves the field or presses Enter: half a number is not a length. */
function LengthField({ length, max, disabled, onChange }: { length: number; max: number; disabled: boolean; onChange: (length: number) => void }) {
  const [text, setText] = useState(String(length))
  const value = Number(text)
  const valid = Number.isInteger(value) && value >= 1 && value <= max
  const save = () => {
    if (valid && value !== length) onChange(value)
    else setText(String(length))
  }
  return (
    <form onSubmit={e => { e.preventDefault(); save() }} noValidate className="max-w-sm">
      <Field label="Nombre de mots demandés à l’élève" type="number" min={1} max={max} disabled={disabled} value={text} onChange={e => setText(e.target.value)} onBlur={save}
        hint={`Le texte entier en compte ${max}. Les erreurs situées après ne comptent pas.`} />
    </form>
  )
}
