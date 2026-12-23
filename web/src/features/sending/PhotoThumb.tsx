import { X } from '@phosphor-icons/react'
import type { Copy } from '../../api'
import { IconButton, Spinner } from '../../components/ui'
import type { PendingPhoto } from './distribute'

/** One unsent photo: its preview, the pupil it goes to when the teacher files it, and the reason when it could not be sent. */
export function PhotoThumb({ photo, filing, disabled, sending = false, onRemove }: {
  photo: PendingPhoto; disabled: boolean; sending?: boolean; onRemove: (photo: PendingPhoto) => void
  filing?: { copies: Copy[]; studentId: number | null; onMove: (id: string, studentId: number) => void }
}) {
  return (
    <div className={filing || photo.error ? 'w-64' : ''}>
      <div className="flex items-center gap-1">
        <a href={photo.url} target="_blank" rel="noreferrer" aria-label={`Agrandir la photo ${photo.file.name}`} className="relative h-16 w-12 shrink-0 overflow-hidden rounded-sm border border-rule">
          <img src={photo.url} alt="" className="size-full object-cover" />
          {sending && <output aria-label={`Envoi de la photo ${photo.file.name}`} className="absolute inset-0 grid place-items-center bg-ink/60 text-white"><Spinner size={24} /></output>}
        </a>
        {filing && (
          <select aria-label={`Élève de la photo ${photo.file.name}`} disabled={disabled} value={filing.studentId ?? ''} onChange={e => filing.onMove(photo.id, Number(e.target.value))}
            className="min-h-11 min-w-0 flex-1 rounded-md border border-rule bg-paper px-1 text-sm">
            <option value="" disabled>Choisir</option>
            {filing.copies.map(c => <option key={c.studentId} value={c.studentId}>{c.lastName} {c.firstName}</option>)}
          </select>
        )}
        <IconButton label={`Retirer la photo ${photo.file.name}`} disabled={disabled} onClick={() => onRemove(photo)}><X size={18} aria-hidden /></IconButton>
      </div>
      {photo.error && <p className="mt-1 text-sm text-[#9c1638]">{photo.error}</p>}
    </div>
  )
}
