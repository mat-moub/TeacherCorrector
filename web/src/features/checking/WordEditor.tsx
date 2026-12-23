import { Check, Eraser, Lightbulb, Plus, Trash, X } from '@phosphor-icons/react'
import { useLayoutEffect, useRef, useState } from 'react'
import type { FormEvent, ReactNode } from 'react'
import { Field } from '../../components/fields'
import { Button, Dock, ToolButton } from '../../components/ui'
import type { Word } from './words'

interface Props {
  word: Pick<Word, 'text' | 'alternative'>
  onReplace: (text: string) => void
  /** Without them, only the word itself can be changed. */
  onAdd?: (text: string) => void
  onRemoveLine?: () => void
  /** The tools of the screen, shown with those of the word. */
  tools: ReactNode
  /** The change is being saved. */
  busy?: boolean
}

/** Settles one word: keep it, take what the second reader saw, or type what the pupil wrote. */
export function WordEditor({ word, onReplace, onAdd, onRemoveLine, tools, busy }: Props) {
  const [adding, setAdding] = useState(false)
  const [text, setText] = useState(word.text)
  const confirm = useRef<HTMLButtonElement>(null)
  // Enter keeps the word and moves to the next doubt; a focused field would open the keyboard on a phone. Focused as soon as it is shown: a key pressed at once is not lost.
  useLayoutEffect(() => confirm.current?.focus({ preventScroll: true }), [])
  const isKept = !adding && text === word.text
  const submit = (e: FormEvent) => {
    e.preventDefault()
    if (!text.trim()) return
    if (adding) onAdd?.(text)
    else onReplace(text)
  }
  return (
    <Dock label="Mot choisi">
      {/* The tools come first: whatever their height, the button that is tapped word after word does not move. */}
      <div className="flex flex-wrap items-center justify-end gap-x-2 gap-y-1">
        {adding
          ? <ToolButton label="Annuler l’ajout" icon={<X size={22} aria-hidden />} onClick={() => { setAdding(false); setText(word.text) }}>Fermer</ToolButton>
          : (
            <>
              {word.alternative && (
                <Button aria-label={`Choisir « ${word.alternative} »`} className="mr-auto min-w-0 px-3 font-school text-lg max-sm:gap-1 max-sm:px-2" onClick={() => onReplace(word.alternative!)}>
                  <Lightbulb size={20} aria-hidden className="shrink-0" />{word.alternative}
                </Button>
              )}
              <div className="flex">
                {tools}
                {onAdd && <ToolButton label="Ajouter un mot après" icon={<Plus size={22} aria-hidden />} onClick={() => { setAdding(true); setText('') }}>Ajouter</ToolButton>}
                <ToolButton label="Effacer le mot" icon={<Eraser size={22} aria-hidden />} className="text-margin hover:text-margin" onClick={() => onReplace('')}>Effacer</ToolButton>
                {onRemoveLine && <ToolButton label="Effacer toute la ligne" icon={<Trash size={22} aria-hidden />} className="text-margin hover:text-margin" onClick={onRemoveLine}>Ligne</ToolButton>}
              </div>
            </>
          )}
      </div>
      <form onSubmit={submit} className="flex items-end gap-2">
        <div className="min-w-0 flex-1">
          <Field key={String(adding)} label={adding ? `Mot après «\u00a0${word.text}\u00a0»` : 'L’élève a écrit'} value={text} maxLength={100} autoFocus={adding}
            autoComplete="off" autoCapitalize="off" autoCorrect="off" spellCheck={false} onChange={e => setText(e.target.value)} />
        </div>
        <Button ref={confirm} type="submit" tone="primary" className="min-w-32" busy={busy} disabled={!text.trim()} aria-label={isKept ? `Garder « ${word.text} »` : undefined}>
          <Check size={20} weight="bold" aria-hidden />{adding ? 'Ajouter' : isKept ? 'Garder' : 'Corriger'}
        </Button>
      </form>
    </Dock>
  )
}
