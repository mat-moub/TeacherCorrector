import { TextAa } from '@phosphor-icons/react'
import { useEffect, useRef, useState } from 'react'
import type { Place } from '../api'
import { DialogActions, DialogStep } from '../components/dialogs'
import { Button, ErrorNote } from '../components/ui'
import { cropPhoto } from './cropPhoto'
import { MovableFrame } from './MovableFrame'

/** Leaves a margin to grab the corners. */
const firstArea: Place = { left: 0.08, top: 0.08, width: 0.84, height: 0.84 }

/** Lets the teacher frame what is to be read on a photo. Only what is inside the frame leaves the device. */
export function PhotoFrame({ photo, title, hint, action, onFramed, onClose }:
  { photo: File; title: string; hint: string; action: string; onFramed: (part: File) => void; onClose: () => void }) {
  const image = useRef<HTMLImageElement>(null)
  const [area, setArea] = useState(firstArea)
  const [error, setError] = useState<string>()

  useEffect(() => {
    const url = URL.createObjectURL(photo)
    image.current!.src = url
    return () => URL.revokeObjectURL(url)
  }, [photo])

  const confirm = async () => {
    try {
      onFramed(await cropPhoto(image.current!, area))
    } catch (e) {
      setError((e as Error).message)
    }
  }
  return (
    <DialogStep title={title} onClose={onClose} wide>
      <div className="grid gap-4">
        <p className="text-pencil">{hint}</p>
        <div className="relative mx-auto w-fit overflow-hidden">
          <img ref={image} alt="Feuille à encadrer" draggable={false} className="block max-h-[55dvh] max-w-full select-none"
            onError={() => setError('Cette photo ne peut pas être affichée. Essayez avec une autre.')} />
          <MovableFrame area={area} onChange={setArea} canRedraw className="outline-2 outline-paper shadow-[0_0_0_100vmax] shadow-ink/60" />
        </div>
        <ErrorNote>{error}</ErrorNote>
        <DialogActions onClose={onClose}>
          <Button tone="primary" disabled={!!error} onClick={() => void confirm()}><TextAa size={20} aria-hidden />{action}</Button>
        </DialogActions>
      </div>
    </DialogStep>
  )
}
