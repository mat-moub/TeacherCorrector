import { useState } from 'react'
import type { GradedQuestion, MathsGrading } from '../../api'
import { ErrorNote } from '../../components/ui'
import { count } from '../../format'
import { CheckField } from './CheckField'
import type { PageSpot } from './findSpot'
import { GradingActions } from './GradingActions'
import { QuestionRow } from './QuestionRow'
import { ScoreHead } from './ScoreHead'
import { SheetChoice } from './SheetChoice'
import { useMathsGrading } from './useMathsGrading'

interface Props {
  assignmentId: number
  studentId: number
  proposed: MathsGrading
  /** Tells where the chosen answer is on the photos. */
  onLook: (target?: PageSpot) => void
  onApproved: () => Promise<void>
  onReopened: () => Promise<void>
  onRestart: () => Promise<void>
}

const spotOf = ({ spot }: GradedQuestion): PageSpot | undefined => spot ? { pageId: spot.pageId, spot: spot.place ? { place: spot.place, isExact: true } : undefined } : undefined

/** The proposed grading of a maths copy, question by question, which the teacher adjusts, then approves. */
export function MathsGradingPanel({ assignmentId, studentId, proposed, onLook, onApproved, onReopened, onRestart }: Props) {
  const { grading, error, decide, changeCare, chooseSheet, approve, reopen } = useMathsGrading(assignmentId, studentId, proposed)
  const [selected, setSelected] = useState<string>()
  const locked = grading.isApproved
  const undecided = grading.questions.filter(q => !q.isOptional && q.isRight === null).length
  const blocked = !grading.isSheetSure
    ? 'Choisissez la fiche de cette copie avant de valider.'
    : undecided > 0 ? `${count(undecided, 'question')} à décider avant de valider : juste ou faux ?` : undefined
  const changeSheet = (sheet: string) => {
    setSelected(undefined)
    onLook()
    chooseSheet(sheet)
  }
  const look = (question: GradedQuestion) => {
    const isClosing = question.label === selected
    setSelected(isClosing ? undefined : question.label)
    onLook(isClosing ? undefined : spotOf(question))
  }
  return (
    <div>
      <ScoreHead grading={grading}>
        <p className="mt-1">{count(grading.right, 'réponse juste', 'réponses justes')} sur {grading.counted}{grading.hasCareBonus ? ', +1 pour le soin' : ''}</p>
      </ScoreHead>
      <ErrorNote>{error}</ErrorNote>
      {grading.sheets.length > 1 && <SheetChoice sheets={grading.sheets} chosen={grading.sheet} isSure={grading.isSheetSure} locked={locked} onChoose={changeSheet} />}
      <ul className="border-t border-rule">
        {grading.questions.map(q => (
          <QuestionRow key={q.label} question={q} selected={q.label === selected} locked={locked} onLook={() => look(q)} onDecide={isRight => decide(q.label, isRight)} />
        ))}
      </ul>
      {grading.outside.length > 0 && <p className="mt-4 text-sm text-pencil">Hors des questions, non corrigé : {grading.outside.join(' ; ')}</p>}
      <div className="mt-4"><CheckField label="1 point pour le soin" checked={grading.hasCareBonus} disabled={locked} onChange={changeCare} /></div>
      <GradingActions isApproved={locked} blocked={blocked}
        approve={approve} reopen={reopen} onApproved={onApproved} onReopened={onReopened} onRestart={onRestart}
        restartNote="Vos choix sur les réponses, la fiche et le soin seront oubliés, et la correction proposée à nouveau. Le texte de la copie ne change pas." />
    </div>
  )
}
