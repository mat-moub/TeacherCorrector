import { ArrowCounterClockwise, MagicWand } from '@phosphor-icons/react'
import { useState } from 'react'
import { api } from '../api'
import type { AnswerKeyDraft, AnswerSource } from '../api'
import { TextArea } from '../components/fields'
import { Button, ErrorNote, Working } from '../components/ui'
import { placeDraft } from './answerSheets'
import { PhotoButtons } from './PhotoButtons'
import { PhotoFrame } from './PhotoFrame'
import { useProposal } from './useProposal'

/** What the teacher has to know of the answers that were not simply read on the photo, the most urgent first. */
const remarks: { source: AnswerSource; text: string }[] = [
  { source: 'Missing', text: 'à compléter, à la place de « … »' },
  { source: 'Unverified', text: 'à vérifier, car l’application ne sait pas faire ce calcul' },
  { source: 'Replaced', text: 'réponse fausse sur la photo, remplacée par le bon résultat. Vérifiez aussi le calcul lu' },
  { source: 'Computed', text: 'sans réponse sur la photo, calculé par l’application' },
  { source: 'Ungradable', text: 'ne sera pas corrigé, car ce n’est pas un calcul' },
]

/** The questions of a maths assignment with their answers: typed, read on a photo or found on the copies, and read over here before they are saved. */
export function AnswerKeyField({ value, onChange, assignmentId, canFind = false }:
  { value: string; onChange: (text: string) => void; assignmentId?: number; canFind?: boolean }) {
  const { busy, error, propose } = useProposal()
  const [picked, setPicked] = useState<File>()
  const [read, setRead] = useState<Reading>()
  /** The text before the last photo, until something else is typed. */
  const [before, setBefore] = useState<string>()

  const add = (drafts: AnswerKeyDraft[]) => {
    let text = value
    const reading: Reading = { questions: [], repeated: [], sheets: [] }
    for (const draft of drafts) {
      const placed = placeDraft(text, draft)
      const name = (label: string) => placed.sheet ? `${label} (fiche ${placed.sheet})` : label
      text = placed.text
      reading.questions.push(...draft.questions.map(q => ({ ...q, label: name(q.label) })))
      reading.repeated.push(...placed.repeated)
      if (placed.sheet) reading.sheets.push(placed.sheet)
    }
    onChange(text)
    setBefore(value)
    setRead(reading)
  }
  const undo = () => {
    onChange(before!)
    setBefore(undefined)
    setRead(undefined)
  }
  return (
    <div className="grid gap-3">
      <TextArea label="Énoncé et réponses attendues" maxLength={20000} rows={8} placeholder={'2a) 18/3 = 6\n2b) 17/5 = 3 u + 2/5\n3a*) 3 + 1/4 = 13/4'} disabled={!!busy}
        hint="Une question par ligne : son numéro, le calcul, puis la réponse après « = ». Ajoutez * au numéro d’une question avec une étoile. Les autres lignes ne sont pas corrigées. Si des élèves ont une autre fiche, écrivez « Fiche B » sur une ligne, puis ses questions."
        value={value} onChange={e => { onChange(e.target.value); setBefore(undefined) }} />
      <p className="text-pencil">Ou photographiez la fiche vierge, son corrigé ou une copie déjà corrigée, en cachant le nom de l’élève : l’application remplit les questions et leurs réponses.</p>
      <div className="flex flex-wrap gap-2">
        <PhotoButtons label="Photo de l’exercice" disabled={!!busy} onAdd={files => { if (files?.[0]) setPicked(files[0]) }} />
        {canFind && assignmentId !== undefined && (
          <Button disabled={!!busy} onClick={() => void propose('Recherche de la fiche sur les copies…', () => api.findAnswerKeys(assignmentId), add)}><MagicWand size={20} aria-hidden />Trouver la fiche sur les copies</Button>
        )}
        {before !== undefined && !busy && <Button onClick={undo}><ArrowCounterClockwise size={20} aria-hidden />Retirer ce qui a été lu</Button>}
      </div>
      {picked && <PhotoFrame photo={picked} title="Exercices à lire" hint="L’application cherche les énoncés et les réponses sur la photo. Seul ce qui est dans un cadre sera lu."
        action="Lire ces exercices" find={api.findExercises} onClose={() => setPicked(undefined)} onFramed={part => {
          setPicked(undefined)
          void propose('Lecture de la photo…', () => api.readAnswerKey(part), draft => add([draft]))
        }} />}
      {busy && <output className="text-pencil"><Working>{busy}</Working></output>}
      {read && !busy && <ReadOver {...read} />}
      <ErrorNote>{error}</ErrorNote>
    </div>
  )
}

/** `repeated`: the labels already used in the same worksheet. `sheets`: the worksheets that were started for what was read. */
interface Reading { questions: AnswerKeyDraft['questions']; repeated: string[]; sheets: string[] }

function ReadOver({ questions, repeated, sheets }: Reading) {
  const groups = [
    { text: 'numéro déjà utilisé plus haut. Changez-le, ou retirez l’une des deux questions', labels: repeated },
    ...remarks.map(({ source, text }) => ({ text, labels: questions.filter(q => q.source === source).map(q => q.label) })),
  ].filter(g => g.labels.length > 0)
  return (
    <div className="grid gap-2 rounded-md bg-blotter px-4 py-3">
      <p>{questions.length === 1 ? '1 question lue' : `${questions.length} questions lues`}. Comparez-les avec la photo ou la fiche avant d’enregistrer : toutes les notes en dépendent.</p>
      {sheets.length > 0 && <p>Les mêmes numéros servent à d’autres calculs : {sheets.length > 1 ? 'ce sont donc d’autres fiches' : 'c’est donc une autre fiche'}, {sheets.map(sheet => `« Fiche ${sheet} »`).join(', ')}. Chaque copie sera corrigée avec la fiche dont elle reprend les calculs.</p>}
      {groups.length > 0 && <ul className="grid list-disc gap-1 pl-5">{groups.map(g => <li key={g.text}><strong>{g.labels.join(', ')}</strong> : {g.text}.</li>)}</ul>}
    </div>
  )
}
