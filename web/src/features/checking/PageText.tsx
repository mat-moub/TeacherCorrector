import { ArrowCounterClockwise, ArrowRight, Check, CheckCircle, Checks, ClockCounterClockwise, Eye, EyeSlash } from '@phosphor-icons/react'
import { useEffect, useMemo, useState } from 'react'
import type { ReadWord } from '../../api'
import type { Spot } from '../../components/spot'
import { Button, Dock, ErrorNote, Extra, ToolButton } from '../../components/ui'
import { uncertainClass } from '../../components/uncertainClass'
import { inSightClass, useInSight } from '../../components/useInSight'
import { count } from '../../format'
import { useChecking } from './useChecking'
import { WordEditor } from './WordEditor'
import { addAfter, countDoubts, countSetAside, findSpot, isSameText, keepAll, putBack, removeLine, replaceWord } from './words'
import type { Word } from './words'

interface Props {
  pageId: number
  read: ReadWord[][]
  /** What was read before any correction, when it was kept. */
  original: ReadWord[][] | null
  /** The doubts that matter are asked again while grading. */
  canLeaveDoubts: boolean
  /** Tells where the selected word is on the photo. */
  onLook: (spot?: Spot) => void
  onApproved: () => Promise<void>
}

/** The text read on a page, word by word, until the teacher approves it. */
export function PageText({ pageId, read, original, canLeaveDoubts, onLook, onApproved }: Props) {
  const { lines, selected, select, change, undo, restore, canUndo, error, finish: save } = useChecking(pageId, read, !canLeaveDoubts)
  const [approving, setApproving] = useState(false)
  const [showAll, setShowAll] = useState(false)
  const spot = useMemo(() => findSpot(lines, selected), [lines, selected])
  useEffect(() => onLook(spot), [onLook, spot])
  const doubts = countDoubts(lines)
  const setAside = countSetAside(lines)
  const shown = showAll ? lines : lines.map(line => line.filter(w => !w.isSetAside)).filter(line => line.length > 0)
  const finish = async () => {
    setApproving(true)
    if (await save()) await onApproved()
    setApproving(false)
  }
  const current = lines.flat().find(w => w.id === selected)
  const replace = (word: Word, text: string) => {
    // Looking again at a word changes nothing: saving would undo the approval of the page, and its grading.
    if (!word.isDoubtful && text === word.text) select(undefined)
    else change(replaceWord(lines, word.id, text))
  }
  const undoTool = <ToolButton label="Annuler la dernière correction" icon={<ArrowCounterClockwise size={22} aria-hidden />} disabled={!canUndo} onClick={undo}>Annuler</ToolButton>
  return (
    <div>
      <div className="mb-2 flex min-h-11 flex-wrap items-center justify-between gap-2">
        <p aria-live="polite" className={`flex items-center gap-1.5 font-semibold ${doubts === 0 ? 'text-done' : ''}`}>
          {doubts === 0 ? <><CheckCircle size={22} aria-hidden />Aucun mot à vérifier</> : `${count(doubts, 'mot')} à vérifier`}
        </p>
        {doubts > 1 && <Button onClick={() => change(keepAll(lines))}><Checks size={20} aria-hidden />Tout garder</Button>}
      </div>
      {canLeaveDoubts && doubts > 0 && <p className="mb-2 text-sm text-pencil">Vous pouvez passer à la correction : elle montre les mots qui peuvent changer une réponse.</p>}
      <ErrorNote>{error}</ErrorNote>
      {shown.length === 0 && <p className="text-pencil">Aucun texte sur cette page.</p>}
      {shown.map(line => (
        <p key={line[0].id} className="flex flex-wrap gap-x-1 border-b border-rule py-1">
          {line.map(w => w.isSetAside
            ? <SetAsideWord key={w.id} word={w} onPutBack={() => change(putBack(lines, w.id))} />
            : <WordButton key={w.id} word={w} selected={w.id === selected} onSelect={() => select(w.id === selected ? undefined : w.id)} />)}
        </p>
      ))}
      {doubts === 0 && lines.flat().some(w => w.wasDoubtful) && <p className="mt-4 text-pencil">Les mots soulignés en pointillé étaient incertains. Touchez un mot pour le reprendre.</p>}
      {setAside > 0 && (
        <div className="mt-4 flex flex-wrap items-center gap-x-4 gap-y-2 text-pencil">
          <p>{count(setAside, 'mot écarté', 'mots écartés')} : nom, date, titre, consigne ou annotations.{showAll ? ' Touchez un mot barré pour le remettre dans le texte.' : ''}</p>
          <Button aria-pressed={showAll} onClick={() => setShowAll(s => !s)}>{showAll ? <><EyeSlash size={20} aria-hidden />Masquer</> : <><Eye size={20} aria-hidden />Afficher</>}</Button>
        </div>
      )}
      {original && !isSameText(lines, original) && <Button className="mt-4" onClick={() => restore(original)}><ClockCounterClockwise size={20} aria-hidden />Revenir au texte lu</Button>}
      {current
        ? <WordEditor key={current.id} word={current} tools={undoTool}
            onReplace={text => replace(current, text)}
            onAdd={text => change(addAfter(lines, current.id, text))}
            onRemoveLine={() => change(removeLine(lines, current.id))} />
        : (
          <Dock label="Fin de la lecture">
            <div className="flex items-center gap-2">
              {undoTool}
              <Button tone="primary" className="flex-1" busy={approving} disabled={doubts > 0 && !canLeaveDoubts} onClick={() => void finish()}>
                {doubts > 0 && canLeaveDoubts
                  ? <><ArrowRight size={20} aria-hidden />Continuer</>
                  : <><Check size={20} weight="bold" aria-hidden /><span>Valider <Extra>la lecture</Extra></span></>}
              </Button>
            </div>
          </Dock>
        )}
    </div>
  )
}

function SetAsideWord({ word, onPutBack }: { word: Word; onPutBack: () => void }) {
  return (
    <button type="button" aria-label={`Remettre « ${word.text} » dans le texte`} onClick={onPutBack}
      className="min-h-10 rounded px-1.5 font-school text-lg 2xl:text-xl text-pencil line-through hover:bg-blotter">
      {word.text}
    </button>
  )
}

function WordButton({ word, selected, onSelect }: { word: Word; selected: boolean; onSelect: () => void }) {
  const ref = useInSight(selected)
  const { look, note } = word.isDoubtful
    ? { look: 'bg-margin-soft underline decoration-margin decoration-dashed underline-offset-4', note: ', à vérifier' }
    : { look: `hover:bg-blotter ${word.wasDoubtful ? uncertainClass : ''}`, note: word.wasDoubtful ? ', déjà vérifié' : '' }
  return (
    <button ref={ref} type="button" aria-pressed={selected} aria-label={word.text + note} onClick={onSelect}
      className={`min-h-10 rounded px-1.5 font-school text-lg 2xl:text-xl ${inSightClass} ${look} ${selected ? 'ring-2 ring-ink' : ''}`}>
      {word.text}
    </button>
  )
}
