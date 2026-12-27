import { ArrowCounterClockwise } from '@phosphor-icons/react'
import { useState } from 'react'
import { api } from '../api'
import type { AnswerKeyDraft, AnswerSource } from '../api'
import { TextArea } from '../components/fields'
import { Button, ErrorNote, Working } from '../components/ui'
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

/** Whether a question of the text already has this label. */
const isUsed = (label: string, text: string) => new RegExp(`^\\s*${label}\\*?\\)`, 'm').test(text)

/** The questions of a maths assignment with their answers: typed, or read on a photo and read over here before they are saved. */
export function AnswerKeyField({ value, onChange }: { value: string; onChange: (text: string) => void }) {
  const { busy, error, propose } = useProposal()
  const [picked, setPicked] = useState<File>()
  const [read, setRead] = useState<{ draft: AnswerKeyDraft; repeated: string[] }>()
  /** The text before the last photo, until something else is typed. */
  const [before, setBefore] = useState<string>()

  /** Added below what is already there: a worksheet may take several photos. */
  const add = (draft: AnswerKeyDraft) => {
    onChange([value.trimEnd(), draft.text].filter(Boolean).join('\n'))
    setBefore(value)
    setRead({ draft, repeated: draft.questions.map(q => q.label).filter(label => isUsed(label, value)) })
  }
  const undo = () => {
    onChange(before!)
    setBefore(undefined)
    setRead(undefined)
  }
  return (
    <div className="grid gap-3">
      <TextArea label="Énoncé et réponses attendues" maxLength={20000} rows={8} placeholder={'2a) 18/3 = 6\n2b) 17/5 = 3 u + 2/5\n3a*) 3 + 1/4 = 13/4'} disabled={!!busy}
        hint="Une question par ligne : son numéro, le calcul, puis la réponse après « = ». Ajoutez * au numéro d’une question avec une étoile. Les autres lignes ne sont pas corrigées."
        value={value} onChange={e => { onChange(e.target.value); setBefore(undefined) }} />
      <p className="text-pencil">Ou photographiez la fiche vierge, son corrigé ou une copie déjà corrigée : l’application remplit les questions et leurs réponses.</p>
      <div className="flex flex-wrap gap-2">
        <PhotoButtons label="Photo de l’exercice" disabled={!!busy} onAdd={files => { if (files?.[0]) setPicked(files[0]) }} />
        {before !== undefined && !busy && <Button onClick={undo}><ArrowCounterClockwise size={20} aria-hidden />Retirer ce qui a été lu</Button>}
      </div>
      {picked && <PhotoFrame photo={picked} title="Encadrez les exercices" hint="Déplacez le cadre et ses coins autour des exercices, sans le nom de l’élève. Seul ce qui est dedans sera lu."
        action="Lire ces exercices" onClose={() => setPicked(undefined)} onFramed={part => {
          setPicked(undefined)
          void propose('Lecture de la photo…', () => api.readAnswerKey(part), add)
        }} />}
      {busy && <output className="text-pencil"><Working>{busy}</Working></output>}
      {read && !busy && <ReadOver {...read} />}
      <ErrorNote>{error}</ErrorNote>
    </div>
  )
}

/** `repeated`: the labels that the text already had. Only its first question with a label is graded. */
function ReadOver({ draft, repeated }: { draft: AnswerKeyDraft; repeated: string[] }) {
  const groups = [
    { text: 'numéro déjà utilisé plus haut. Changez-le, ou retirez l’une des deux questions', labels: repeated },
    ...remarks.map(({ source, text }) => ({ text, labels: draft.questions.filter(q => q.source === source).map(q => q.label) })),
  ].filter(g => g.labels.length > 0)
  return (
    <div className="grid gap-2 rounded-md bg-blotter px-4 py-3">
      <p>{draft.questions.length === 1 ? '1 question lue' : `${draft.questions.length} questions lues`}. Comparez-les avec la photo avant d’enregistrer : toutes les notes en dépendent.</p>
      {groups.length > 0 && <ul className="grid list-disc gap-1 pl-5">{groups.map(g => <li key={g.text}><strong>{g.labels.join(', ')}</strong> : {g.text}.</li>)}</ul>}
    </div>
  )
}
