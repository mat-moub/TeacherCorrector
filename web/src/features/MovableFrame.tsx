import { useRef } from 'react'
import type { KeyboardEvent, PointerEvent, ReactNode } from 'react'
import type { Place } from '../api'
import { placeStyle } from '../components/spot'
import { cornerOf, move, resize, spanning } from './cropArea'
import type { Corner, Point } from './cropArea'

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

interface Props {
  /** Without it, there is only what the photo already shows. */
  area?: Place
  onChange: (area: Place) => void
  /** Whether the frame is drawn again by dragging outside of it. */
  canRedraw?: boolean
  className: string
  /** What else is over the photo, under the frame. */
  children?: ReactNode
}

/** A frame over a photo: dragged by its corners or its middle, or moved with the arrows. */
export function MovableFrame({ area, onChange, canRedraw = false, className, children }: Props) {
  const drag = useRef<(to: Point) => void>(undefined)

  const at = (e: PointerEvent<HTMLElement>): Point => {
    const box = e.currentTarget.getBoundingClientRect()
    return { x: (e.clientX - box.left) / box.width, y: (e.clientY - box.top) / box.height }
  }
  const start = (e: PointerEvent<HTMLDivElement>) => {
    const from = at(e)
    const { corner, middle } = (e.target as HTMLElement).dataset
    if (area && corner) drag.current = to => onChange(resize(area, corner as Corner, to))
    else if (area && middle) drag.current = to => onChange(move(area, to.x - from.x, to.y - from.y))
    else if (canRedraw) drag.current = to => { if (Math.hypot(to.x - from.x, to.y - from.y) > minDrag) onChange(spanning(from, to)) }
    else return
    e.currentTarget.setPointerCapture(e.pointerId)
  }
  const byArrow = (e: KeyboardEvent, change: (step: Point) => Place) => {
    const arrow = arrows[e.key]
    if (!arrow) return
    e.preventDefault()
    onChange(change({ x: arrow.x * keyStep, y: arrow.y * keyStep }))
  }
  return (
    <div className={`absolute inset-0 touch-none ${canRedraw ? 'cursor-crosshair' : ''}`} onPointerDown={start} onPointerMove={e => drag.current?.(at(e))}
      onPointerUp={() => { drag.current = undefined }} onPointerCancel={() => { drag.current = undefined }}>
      {children}
      {area && (
        <div className={`absolute ${className}`} style={placeStyle(area)}>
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
      )}
    </div>
  )
}
