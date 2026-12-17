import { useState } from 'react'
import type { FormEvent } from 'react'
import { Field } from '../../components/fields'
import { Button } from '../../components/ui'
import type { Word } from './words'

interface Props {
  word: Word
  onReplace: (text: string) => void
  onAdd: (text: string) => void
  onRemoveLine: () => void
}

/** Settles one word: keep it, take what the second reader saw, or type what the pupil wrote. */
export function WordEditor({ word, onReplace, onAdd, onRemoveLine }: Props) {
  const [adding, setAdding] = useState(false)
  const [text, setText] = useState(word.text)
  const submit = (e: FormEvent) => {
    e.preventDefault()
    if (!text.trim()) return
    if (adding) onAdd(text)
    else onReplace(text)
  }
  return (
    <div className="my-2 grid gap-3 rounded-lg bg-blotter p-4">
      {!adding && (
        <div className="flex flex-wrap gap-2">
          {/* Enter keeps the word and moves to the next doubt; a focused field would open the keyboard on a phone. */}
          <Button tone="primary" autoFocus className="scroll-mt-[45dvh] scroll-mb-72 lg:scroll-mt-16" onClick={() => onReplace(word.text)}>Garder « {word.text} »</Button>
          {word.alternative && <Button onClick={() => onReplace(word.alternative!)}>Choisir « {word.alternative} »</Button>}
          <Button tone="danger" onClick={() => onReplace('')}>Effacer le mot</Button>
        </div>
      )}
      <form onSubmit={submit} className="flex flex-wrap items-end gap-2">
        <div className="min-w-40 flex-1">
          <Field key={String(adding)} label={adding ? `Mot à ajouter après « ${word.text} »` : 'Ou écrire ce que l’élève a écrit'} value={text} maxLength={100} autoFocus={adding}
            autoComplete="off" autoCapitalize="off" autoCorrect="off" spellCheck={false} onChange={e => setText(e.target.value)} />
        </div>
        <Button type="submit" disabled={!text.trim()}>{adding ? 'Ajouter' : 'Corriger'}</Button>
      </form>
      <div className="flex flex-wrap gap-2">
        {adding
          ? <Button onClick={() => { setAdding(false); setText(word.text) }}>Annuler l’ajout</Button>
          : <Button onClick={() => { setAdding(true); setText('') }}>Ajouter un mot après</Button>}
        <Button tone="danger" onClick={onRemoveLine}>Effacer toute la ligne</Button>
      </div>
    </div>
  )
}
