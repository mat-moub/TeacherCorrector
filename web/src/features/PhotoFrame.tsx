import { ArrowCounterClockwise, Plus, TextAa, Trash } from '@phosphor-icons/react'
import { useEffect, useRef, useState } from 'react'
import type { Place, SourceFrame, SourceFrameKind } from '../api'
import { DialogActions, DialogStep } from '../components/dialogs'
import { Button, ErrorNote, Working } from '../components/ui'
import { cropPhoto } from './cropPhoto'
import { FramedPhoto } from './FramedPhoto'
import { freshPlace, isSamePlace, numbered, wholePhoto, withFresh } from './frames'
import type { Numbered } from './frames'

/** Until something is found. Leaves a margin to grab the corners. */
const firstFrame: Frame = { place: { left: 0.08, top: 0.08, width: 0.84, height: 0.84 } }

/** Longest side of the photo on which the frames are looked for: enough to read it, and quick to send from a phone. */
const searchSide = 2400

const names: Record<SourceFrameKind, string> = { Text: 'Texte', Questions: 'Énoncé', AnsweredQuestions: 'Énoncé et réponses', Answers: 'Réponses' }
const look = { frame: 'outline-marker', label: 'bg-ink text-white' }

/** `kind` is missing on a frame added by the teacher. */
interface Frame { kind?: SourceFrameKind; place: Place }

interface Props {
  photo: File
  title: string
  hint: string
  action: string
  /** Looks for what is to be read on the photo. */
  find: (photo: File) => Promise<SourceFrame[]>
  onFramed: (part: File) => void
  onClose: () => void
}

/** Shows what will be read on a photo, as found by the application, and lets the teacher change it. Only what is in the frames is then read. */
export function PhotoFrame({ photo, title, hint, action, find, onFramed, onClose }: Props) {
  const image = useRef<HTMLImageElement>(null)
  const isTouched = useRef(false)
  const [frames, setFrames] = useState(() => numbered([firstFrame]))
  const [selected, setSelected] = useState<number | undefined>(0)
  const [found, setFound] = useState<SourceFrame[]>()
  const [search, setSearch] = useState<'waiting' | 'running' | 'done' | 'failed'>('waiting')
  const [error, setError] = useState<string>()

  useEffect(() => {
    const url = URL.createObjectURL(photo)
    image.current!.src = url
    return () => URL.revokeObjectURL(url)
  }, [photo])

  const show = (next: Numbered<Frame>[], id = next.length === 1 ? next[0].id : undefined) => {
    setFrames(next)
    setSelected(id)
  }
  const change = (next: Numbered<Frame>[], id?: number) => {
    isTouched.current = true
    show(next, id)
  }
  const findFrames = async () => {
    if (search !== 'waiting') return
    setSearch('running')
    try {
      const places = await find(await cropPhoto(image.current!, [wholePhoto], searchSide))
      setSearch(places.length > 0 ? 'done' : 'failed')
      if (places.length === 0) return
      setFound(places)
      // What the teacher framed in the meantime stays.
      if (!isTouched.current) show(numbered(places))
    } catch {
      // Not an error for the teacher: the frame is placed by hand, as said below the photo.
      setSearch('failed')
    }
  }
  const add = () => {
    const next = withFresh<Frame>(frames, { place: freshPlace })
    change(next, next.at(-1)!.id)
  }
  const confirm = async () => {
    try {
      onFramed(await cropPhoto(image.current!, frames.map(f => f.place)))
    } catch (e) {
      setError((e as Error).message)
    }
  }
  const isAsFound = found?.length === frames.length && found.every((f, i) => isSamePlace(f.place, frames[i].place))
  return (
    <DialogStep title={title} onClose={onClose} wide>
      <div className="grid gap-4">
        <p className="text-pencil">{hint}</p>
        <FramedPhoto isRestDark canRedraw={frames.length === 1} selected={selected} onSelect={setSelected}
          photo={{ ref: image, alt: 'Feuille à encadrer', className: 'max-h-[50dvh]', onLoad: () => void findFrames(), onError: () => setError('Cette photo ne peut pas être affichée. Essayez avec une autre.') }}
          frames={frames.map(({ id, place, kind }) => ({ id, place, name: kind ? names[kind] : 'À lire', look }))}
          onMove={place => change(frames.map(f => f.id === selected ? { ...f, place } : f), selected)} />
        <output className="text-pencil">
          {search === 'running' && <Working>Recherche de ce qu’il faut lire…</Working>}
          {search === 'failed' && 'Rien n’a été trouvé automatiquement. Placez le cadre vous-même.'}
          {search === 'done' && (frames.length > 1 ? 'Touchez un cadre pour le déplacer ou l’agrandir.' : 'Déplacez le cadre ou ses coins s’il manque quelque chose.')}
        </output>
        <div className="flex flex-wrap gap-2">
          <Button onClick={add}><Plus size={20} aria-hidden />Ajouter un cadre</Button>
          {frames.length > 1 && selected !== undefined && <Button tone="danger" onClick={() => change(frames.filter(f => f.id !== selected))}><Trash size={20} aria-hidden />Supprimer ce cadre</Button>}
          {found && !isAsFound && <Button onClick={() => show(numbered(found))}><ArrowCounterClockwise size={20} aria-hidden />Revenir aux cadres trouvés</Button>}
        </div>
        <ErrorNote>{error}</ErrorNote>
        <DialogActions onClose={onClose}>
          <Button tone="primary" disabled={!!error} onClick={() => void confirm()}><TextAa size={20} aria-hidden />{action}</Button>
        </DialogActions>
      </div>
    </DialogStep>
  )
}
