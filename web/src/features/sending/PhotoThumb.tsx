import { X } from '@phosphor-icons/react'
import type { Copy } from '../../api'
import { IconButton } from '../../components/ui'
import type { PendingPhoto } from './distribute'

/** One unsent photo: its preview, the pupil it goes to, and the reason when it could not be sent. */
export function PhotoThumb({ photo, copies, studentId, disabled, onMove, onRemove }: {
  photo: PendingPhoto; copies: Copy[]; studentId: number | null; disabled: boolean
  onMove: (id: string, studentId: number) => void; onRemove: (photo: PendingPhoto) => void
}) {
  return (
    <div className="w-64">
      <div className="flex items-center gap-1">
        <a href={photo.url} target="_blank" rel="noreferrer" aria-label={`Agrandir la photo ${photo.file.name}`} className="h-16 w-12 shrink-0 overflow-hidden rounded-sm border border-rule">
          <img src={photo.url} alt="" className="size-full object-cover" />
        </a>
        <select aria-label={`Élève de la photo ${photo.file.name}`} disabled={disabled} value={studentId ?? ''} onChange={e => onMove(photo.id, Number(e.target.value))}
          className="min-h-11 min-w-0 flex-1 rounded-md border border-rule bg-paper px-1 text-sm">
          <option value="" disabled>Choisir</option>
          {copies.map(c => <option key={c.studentId} value={c.studentId}>{c.lastName} {c.firstName}</option>)}
        </select>
        <IconButton label={`Retirer la photo ${photo.file.name}`} disabled={disabled} onClick={() => onRemove(photo)}><X size={18} aria-hidden /></IconButton>
      </div>
      {photo.error && <p className="mt-1 text-sm text-[#9c1638]">{photo.error}</p>}
    </div>
  )
}
