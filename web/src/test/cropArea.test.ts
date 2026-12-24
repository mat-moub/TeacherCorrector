import { describe, expect, it } from 'vitest'
import { minSide, move, resize, spanning } from '../features/cropArea'

const area = { left: 0.2, top: 0.2, width: 0.4, height: 0.4 }

describe('the frame drawn on a photo', () => {
  it('can be drawn in any direction, and stays on the photo', () => {
    expect(spanning({ x: 0.75, y: 1.5 }, { x: 0.25, y: 0.5 })).toEqual({ left: 0.25, top: 0.5, width: 0.5, height: 0.5 })
  })

  it('stops at the edges when moved', () => {
    expect(move(area, 1, -1)).toEqual({ left: 0.6, top: 0, width: 0.4, height: 0.4 })
  })

  it('keeps its opposite corner when one corner is dragged past it', () => {
    const resized = resize(area, 'topLeft', { x: 0.9, y: 0.9 })
    expect(resized.width).toBeCloseTo(minSide)
    expect(resized.height).toBeCloseTo(minSide)
    expect(resized.left + resized.width).toBeCloseTo(0.6)
    expect(resized.top + resized.height).toBeCloseTo(0.6)
  })
})
