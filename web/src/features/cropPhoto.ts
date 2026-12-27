import type { Place } from '../api'
import { around } from './frames'

/** Longest side of what is cut out: phones refuse larger canvases. */
const maxSide = 4000
const quality = 0.92

/** The color of the paper, between the framed parts. */
const paper = '#d8dcd8'

/** The framed parts of a loaded photo, at the same place from each other, as a new JPEG photo. What is out of them is not on it. */
export function cropPhoto(photo: HTMLImageElement, areas: Place[], longestSide = maxSide): Promise<File> {
  const whole = around(areas)
  const width = whole.width * photo.naturalWidth
  const height = whole.height * photo.naturalHeight
  const scale = Math.min(1, longestSide / Math.max(width, height))
  const canvas = document.createElement('canvas')
  canvas.width = Math.round(width * scale)
  canvas.height = Math.round(height * scale)
  const failure = () => new Error('La photo n’a pas pu être découpée. Essayez avec une autre.')
  const context = canvas.getContext('2d')
  if (!context) return Promise.reject(failure())
  context.fillStyle = paper
  context.fillRect(0, 0, canvas.width, canvas.height)
  context.scale(scale, scale)
  for (const area of areas) {
    const [left, top, across, down] = [area.left * photo.naturalWidth, area.top * photo.naturalHeight, area.width * photo.naturalWidth, area.height * photo.naturalHeight]
    context.drawImage(photo, left, top, across, down, left - whole.left * photo.naturalWidth, top - whole.top * photo.naturalHeight, across, down)
  }
  return new Promise((resolve, reject) => canvas.toBlob(
    blob => blob ? resolve(new File([blob], 'texte.jpg', { type: blob.type })) : reject(failure()), 'image/jpeg', quality))
}
