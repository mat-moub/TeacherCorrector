import type { Place } from '../api'

/** A point of a photo, in fractions of its width and height. */
export interface Point { x: number; y: number }
export type Corner = 'topLeft' | 'topRight' | 'bottomLeft' | 'bottomRight'

/** Below this share of the photo, the frame could no longer be grabbed, nor hold a line of text. */
export const minSide = 0.05

const clamp = (value: number, min: number, max: number) => Math.min(max, Math.max(min, value))

/** The frame drawn from one point to another, kept on the photo and large enough. */
export function spanning(a: Point, b: Point): Place {
  const side = (from: number, to: number) => {
    const size = clamp(Math.abs(clamp(to, 0, 1) - clamp(from, 0, 1)), minSide, 1)
    return { start: clamp(Math.min(from, to), 0, 1 - size), size }
  }
  const across = side(a.x, b.x)
  const down = side(a.y, b.y)
  return { left: across.start, top: down.start, width: across.size, height: down.size }
}

export const move = (area: Place, dx: number, dy: number): Place =>
  ({ ...area, left: clamp(area.left + dx, 0, 1 - area.width), top: clamp(area.top + dy, 0, 1 - area.height) })

export const cornerOf = (area: Place, corner: Corner): Point => ({
  x: corner.endsWith('Left') ? area.left : area.left + area.width,
  y: corner.startsWith('top') ? area.top : area.top + area.height,
})

/** Takes one corner to a point. The opposite corner does not move, and the sides never cross. */
export function resize(area: Place, corner: Corner, to: Point): Place {
  const isLeft = corner.endsWith('Left')
  const isTop = corner.startsWith('top')
  const fixed = cornerOf(area, `${isTop ? 'bottom' : 'top'}${isLeft ? 'Right' : 'Left'}`)
  const x = isLeft ? clamp(to.x, 0, fixed.x - minSide) : clamp(to.x, fixed.x + minSide, 1)
  const y = isTop ? clamp(to.y, 0, fixed.y - minSide) : clamp(to.y, fixed.y + minSide, 1)
  return spanning(fixed, { x, y })
}
