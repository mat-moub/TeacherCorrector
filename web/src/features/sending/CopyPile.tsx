import type { PendingPhoto } from './distribute'
import { PhotoThumb } from './PhotoThumb'

/** The photos grouped by copy, before the names on them are read. */
export function CopyPile({ copies, disabled, sendingId, onRemove }: { copies: PendingPhoto[][]; disabled: boolean; sendingId?: string; onRemove: (photo: PendingPhoto) => void }) {
  if (copies.length === 0) return null
  return (
    <ul className="border-t border-violet">
      {copies.map((photos, i) => (
        <li key={photos[0].id} className="flex min-h-14 flex-wrap items-center gap-x-4 gap-y-3 border-b border-rule py-2">
          <span className="min-w-28 flex-1 font-school text-lg">{photos[0].copyId ? 'Suite d’une copie envoyée' : `Copie ${i + 1}`}</span>
          <div className="flex flex-wrap gap-4">{photos.map(photo => <PhotoThumb key={photo.id} photo={photo} disabled={disabled} sending={photo.id === sendingId} onRemove={onRemove} />)}</div>
        </li>
      ))}
    </ul>
  )
}
