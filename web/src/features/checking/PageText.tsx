import { Fragment, useEffect, useMemo, useState } from 'react'
import type { ReadWord } from '../../api'
import type { Spot } from '../../components/PagePhoto'
import { Button, ErrorNote } from '../../components/ui'
import { count } from '../../format'
import { useChecking } from './useChecking'
import { WordEditor } from './WordEditor'
import { addAfter, countDoubts, countSetAside, findSpot, keepAll, putBack, removeLine, replaceWord } from './words'
import type { Word } from './words'

interface Props {
  pageId: number
  read: ReadWord[][]
  /** Tells where the selected word is on the photo. */
  onLook: (spot?: Spot) => void
  onApproved: () => Promise<void>
}

/** The text read on a page, word by word, until the teacher approves it. */
export function PageText({ pageId, read, onLook, onApproved }: Props) {
  const { lines, selected, select, change, undo, canUndo, error, approve } = useChecking(pageId, read)
  const [approving, setApproving] = useState(false)
  const [showAll, setShowAll] = useState(false)
  const spot = useMemo(() => findSpot(lines, selected), [lines, selected])
  useEffect(() => onLook(spot), [onLook, spot])
  const doubts = countDoubts(lines)
  const setAside = countSetAside(lines)
  const shown = showAll ? lines : lines.map(line => line.filter(w => !w.isSetAside)).filter(line => line.length > 0)
  const finish = async () => {
    setApproving(true)
    if (await approve()) await onApproved()
    setApproving(false)
  }
  return (
    <div>
      <div className="mb-3 flex flex-wrap items-center justify-between gap-2">
        <p aria-live="polite" className={`font-semibold ${doubts === 0 ? 'text-done' : ''}`}>{doubts === 0 ? 'Aucun mot à vérifier' : `Encore ${count(doubts, 'mot')} à vérifier`}</p>
        <Button disabled={!canUndo} onClick={undo}>Annuler</Button>
      </div>
      <ErrorNote>{error}</ErrorNote>
      {shown.length === 0 && <p className="text-pencil">Aucun texte sur cette page.</p>}
      {shown.map(line => {
        const current = line.find(w => w.id === selected)
        return (
          <Fragment key={line[0].id}>
            <p className="flex flex-wrap gap-x-1 border-b border-rule py-1">
              {line.map(w => w.isSetAside
                ? <SetAsideWord key={w.id} word={w} onPutBack={() => change(putBack(lines, w.id))} />
                : <WordButton key={w.id} word={w} selected={w.id === selected} onSelect={() => select(w.id === selected ? undefined : w.id)} />)}
            </p>
            {current && <WordEditor key={current.id} word={current}
              onReplace={text => change(replaceWord(lines, current.id, text))}
              onAdd={text => change(addAfter(lines, current.id, text))}
              onRemoveLine={() => change(removeLine(lines, current.id))} />}
          </Fragment>
        )
      })}
      {setAside > 0 && (
        <div className="mt-4 flex flex-wrap items-center gap-x-4 gap-y-2 text-pencil">
          <p>{count(setAside, 'mot écarté', 'mots écartés')} : nom, date, titre ou annotations.{showAll ? ' Touchez un mot barré pour le remettre dans le texte.' : ''}</p>
          <Button aria-pressed={showAll} onClick={() => setShowAll(s => !s)}>{showAll ? 'Masquer' : 'Afficher'}</Button>
        </div>
      )}
      <div className="mt-6 flex flex-wrap gap-2">
        <Button tone="primary" disabled={doubts > 0 || approving} onClick={() => void finish()}>Valider la lecture</Button>
        {doubts > 0 && <Button onClick={() => change(keepAll(lines))}>Garder {doubts === 1 ? 'le mot restant' : `les ${doubts} mots restants`}</Button>}
      </div>
    </div>
  )
}

function SetAsideWord({ word, onPutBack }: { word: Word; onPutBack: () => void }) {
  return (
    <button type="button" aria-label={`Remettre « ${word.text} » dans le texte`} onClick={onPutBack}
      className="min-h-10 rounded px-1.5 font-school text-lg text-pencil line-through hover:bg-blotter">
      {word.text}
    </button>
  )
}

function WordButton({ word, selected, onSelect }: { word: Word; selected: boolean; onSelect: () => void }) {
  const look = word.isDoubtful ? 'bg-margin-soft underline decoration-margin decoration-dashed underline-offset-4' : 'hover:bg-blotter'
  return (
    <button type="button" aria-pressed={selected} aria-label={word.isDoubtful ? `${word.text}, à vérifier` : word.text} onClick={onSelect}
      className={`min-h-10 rounded px-1.5 font-school text-lg ${look} ${selected ? 'ring-2 ring-ink' : ''}`}>
      {word.text}
    </button>
  )
}
