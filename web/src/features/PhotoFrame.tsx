import { TextAa } from '@phosphor-icons/react'
import { useEffect, useRef, useState } from 'react'
import type { KeyboardEvent, PointerEvent } from 'react'
import type { Place } from '../api'
import { DialogStep } from '../components/dialogs'
import { Button, ErrorNote } from '../components/ui'
import { cornerOf, move, resize, spanning } from './cropArea'
import type { Corner, Point } from './cropArea'
import { cropPhoto } from './cropPhoto'

const corners: Record<Corner, { label: string; className: string }> = {
  topLeft: { label: 'Coin en haut à gauche', className: 'cursor-nwse-resize' },
  topRight: { label: 'Coin en haut à droite', className: 'cursor-nesw-resize' },
  bottomLeft: { label: 'Coin en bas à gauche', className: 'cursor-nesw-resize' },
  bottomRight: { label: 'Coin en bas à droite', className: 'cursor-nwse-resize' },
}
const arrows: Record<string, Point> = { ArrowLeft: { x: -1, y: 0 }, ArrowRight: { x: 1, y: 0 }, ArrowUp: { x: 0, y: -1 }, ArrowDown: { x: 0, y: 1 } }
const keyStep = 0.02
/** A shorter move is a tap: it does not draw a new frame. */
const minDrag = 0.02
/** Leaves a margin to grab the corners. */
const firstArea: Place = { left: 0.08, top: 0.08, width: 0.84, height: 0.84 }

const percent = (fraction: number) => `${fraction * 100}%`

/** Lets the teacher frame the text on a photo. Only what is inside the frame leaves the device. */
export function PhotoFrame({ photo, onFramed, onClose }: { photo: File; onFramed: (part: File) => void; onClose: () => void }) {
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
    <DialogStep title="Encadrez le texte" onClose={onClose} wide>
      <div className="grid gap-4">
        <p className="text-pencil">Déplacez le cadre et ses coins autour du texte dicté. Seul ce qui est dedans sera lu.</p>
        <div className="relative mx-auto w-fit overflow-hidden">
          <img ref={image} alt="Texte à encadrer" draggable={false} className="block max-h-[55dvh] max-w-full select-none"
            onError={() => setError('Cette photo ne peut pas être affichée. Essayez avec une autre.')} />
          <Frame area={area} onChange={setArea} />
        </div>
        <ErrorNote>{error}</ErrorNote>
        <div className="flex flex-wrap justify-end gap-2">
          <Button onClick={onClose}>Annuler</Button>
          <Button tone="primary" disabled={!!error} onClick={() => void confirm()}><TextAa size={20} aria-hidden />Lire ce texte</Button>
        </div>
      </div>
    </DialogStep>
  )
}

/** The frame over the photo: dragged by its corners or its middle, drawn again from outside, or moved with the arrows. */
function Frame({ area, onChange }: { area: Place; onChange: (area: Place) => void }) {
  const drag = useRef<(to: Point) => void>(undefined)

  const at = (e: PointerEvent<HTMLElement>): Point => {
    const box = e.currentTarget.getBoundingClientRect()
    return { x: (e.clientX - box.left) / box.width, y: (e.clientY - box.top) / box.height }
  }
  const start = (e: PointerEvent<HTMLDivElement>) => {
    const from = at(e)
    const { corner, middle } = (e.target as HTMLElement).dataset
    if (corner) drag.current = to => onChange(resize(area, corner as Corner, to))
    else if (middle) drag.current = to => onChange(move(area, to.x - from.x, to.y - from.y))
    else drag.current = to => { if (Math.hypot(to.x - from.x, to.y - from.y) > minDrag) onChange(spanning(from, to)) }
    e.currentTarget.setPointerCapture(e.pointerId)
  }
  const byArrow = (e: KeyboardEvent, change: (step: Point) => Place) => {
    const arrow = arrows[e.key]
    if (!arrow) return
    e.preventDefault()
    onChange(change({ x: arrow.x * keyStep, y: arrow.y * keyStep }))
  }
  return (
    <div className="absolute inset-0 cursor-crosshair touch-none" onPointerDown={start} onPointerMove={e => drag.current?.(at(e))}
      onPointerUp={() => { drag.current = undefined }} onPointerCancel={() => { drag.current = undefined }}>
      <div className="absolute outline-2 outline-paper shadow-[0_0_0_100vmax] shadow-ink/60"
        style={{ left: percent(area.left), top: percent(area.top), width: percent(area.width), height: percent(area.height) }}>
        <button type="button" data-middle aria-label="Déplacer le cadre avec les flèches" className="absolute inset-0 cursor-move"
          onKeyDown={e => byArrow(e, step => move(area, step.x, step.y))} />
        {(Object.keys(corners) as Corner[]).map(corner => (
          <button key={corner} type="button" data-corner={corner} aria-label={corners[corner].label}
            className={`absolute grid size-11 -translate-1/2 place-items-center ${corners[corner].className}`}
            style={{ left: corner.endsWith('Left') ? 0 : '100%', top: corner.startsWith('top') ? 0 : '100%' }}
            onKeyDown={e => byArrow(e, step => {
              const point = cornerOf(area, corner)
              return resize(area, corner, { x: point.x + step.x, y: point.y + step.y })
            })}>
            <span aria-hidden className="pointer-events-none size-4 rounded-full border-2 border-ink bg-paper" />
          </button>
        ))}
      </div>
    </div>
  )
}
