import { useId } from 'react'
import type { ComponentProps } from 'react'
import type { Place } from '../api'
import { placeStyle } from '../components/spot'
import { MovableFrame } from './MovableFrame'

export interface ShownFrame { id: number; place: Place; name: string; look: { frame: string; label: string } }

interface Props {
  photo: ComponentProps<'img'>
  frames: ShownFrame[]
  /** The one that can be moved. The others are chosen by touching them. */
  selected?: number
  onSelect: (id: number) => void
  onMove: (place: Place) => void
  canRedraw?: boolean
  /** Whether what is out of every frame is darkened: it will not be read. */
  isRestDark?: boolean
}

/** A photo with everything framed on it, each frame under its name. */
export function FramedPhoto({ photo, frames, selected, onSelect, onMove, canRedraw, isRestDark = false }: Props) {
  const current = frames.find(f => f.id === selected)
  return (
    <div className="relative mx-auto w-fit self-start overflow-hidden rounded-sm border border-rule">
      <img draggable={false} {...photo} alt={photo.alt} className={`block max-w-full select-none ${photo.className}`} />
      {isRestDark && <Dark places={frames.map(f => f.place)} />}
      <MovableFrame area={current?.place} onChange={onMove} canRedraw={canRedraw} className={`outline-3 ${current?.look.frame ?? ''}`}>
        {frames.map((f, i) => f.id !== selected && (
          <button key={f.id} type="button" aria-label={`Choisir le cadre ${i + 1} : ${f.name}`} onClick={() => onSelect(f.id)}
            className={`absolute outline-2 hover:bg-marker/30 ${f.look.frame}`} style={placeStyle(f.place)}>
            <span className={`absolute top-0 left-0 max-w-full truncate px-1 text-xs font-semibold ${f.look.label}`}>{f.name}</span>
          </button>
        ))}
      </MovableFrame>
    </div>
  )
}

function Dark({ places }: { places: Place[] }) {
  const mask = useId()
  return (
    <svg aria-hidden className="absolute inset-0 size-full text-ink" viewBox="0 0 1 1" preserveAspectRatio="none">
      <mask id={mask}>
        <rect width={1} height={1} fill="white" />
        {places.map(p => <rect key={`${p.left} ${p.top} ${p.width} ${p.height}`} x={p.left} y={p.top} width={p.width} height={p.height} fill="black" />)}
      </mask>
      <rect width={1} height={1} fill="currentColor" fillOpacity={0.6} mask={`url(#${mask})`} />
    </svg>
  )
}
