import type { Place } from '../api'

/** Longest side of what is cut out: phones refuse larger canvases. */
const maxSide = 4000
const quality = 0.92

/** The framed part of a loaded photo, as a new JPEG photo. */
export function cropPhoto(photo: HTMLImageElement, area: Place): Promise<File> {
  const width = area.width * photo.naturalWidth
  const height = area.height * photo.naturalHeight
  const scale = Math.min(1, maxSide / Math.max(width, height))
  const canvas = document.createElement('canvas')
  canvas.width = Math.round(width * scale)
  canvas.height = Math.round(height * scale)
  const failure = () => new Error('La photo n’a pas pu être découpée. Essayez avec une autre.')
  const context = canvas.getContext('2d')
  if (!context) return Promise.reject(failure())
  context.drawImage(photo, area.left * photo.naturalWidth, area.top * photo.naturalHeight, width, height, 0, 0, canvas.width, canvas.height)
  return new Promise((resolve, reject) => canvas.toBlob(
    blob => blob ? resolve(new File([blob], 'texte.jpg', { type: blob.type })) : reject(failure()), 'image/jpeg', quality))
}
