import { MagicWand } from '@phosphor-icons/react'
import { useState } from 'react'
import { api } from '../api'
import { TextArea } from '../components/fields'
import { Button, ErrorNote, Working } from '../components/ui'
import { PhotoButtons } from './PhotoButtons'
import { PhotoFrame } from './PhotoFrame'

/** The dictated text: typed, read on a photo, or found from the copies. Proposed texts are always read over here before they are saved. */
export function ReferenceTextField({ value, onChange, assignmentId, canDeduce }:
  { value: string; onChange: (text: string) => void; assignmentId?: number; canDeduce: boolean }) {
  const [busy, setBusy] = useState<string>()
  const [error, setError] = useState<string>()
  const [proposed, setProposed] = useState(false)
  const [picked, setPicked] = useState<File>()

  const propose = async (message: string, ask: () => Promise<{ text: string }>) => {
    setBusy(message)
    setError(undefined)
    try {
      onChange((await ask()).text)
      setProposed(true)
    } catch (e) {
      setError((e as Error).message)
    } finally {
      setBusy(undefined)
    }
  }
  return (
    <div className="grid gap-3">
      <TextArea label="Texte dicté" maxLength={20000} disabled={!!busy} value={value} onChange={e => onChange(e.target.value)}
        hint="Il servira de référence pour repérer les fautes. Vous pouvez le compléter plus tard. Si vous le changez, les corrections pas encore validées seront à refaire." />
      <div className="flex flex-wrap gap-2">
        <PhotoButtons label="Photo du texte dicté" tone="plain" disabled={!!busy} onAdd={files => { if (files?.[0]) setPicked(files[0]) }} />
        {canDeduce && assignmentId !== undefined && (
          <Button disabled={!!busy} onClick={() => void propose('Comparaison des copies…', () => api.deduceText(assignmentId))}><MagicWand size={20} aria-hidden />Déduire des copies</Button>
        )}
      </div>
      {picked && <PhotoFrame photo={picked} onClose={() => setPicked(undefined)} onFramed={part => {
        setPicked(undefined)
        void propose('Lecture de la photo…', () => api.readText(part))
      }} />}
      {busy && <output className="text-pencil"><Working>{busy}</Working></output>}
      {proposed && !busy && <p className="rounded-md bg-blotter px-4 py-3">Relisez bien ce texte avant d’enregistrer : toutes les notes en dépendent. Retirez le titre s’il n’a pas été dicté.</p>}
      <ErrorNote>{error}</ErrorNote>
    </div>
  )
}
