import { useState } from 'react'
import type { ReactNode } from 'react'
import { PhotoButtons } from '../PhotoButtons'

/** Adds photos from the camera, from files or by dropping them. `children`: how they are to be filed. */
export function PhotoPicker({ about, disabled, onAdd, children }:
  { about?: string; disabled: boolean; onAdd: (files: FileList | null) => void; children?: ReactNode }) {
  const [dragging, setDragging] = useState(false)
  return (
    // oxlint-disable-next-line jsx-a11y/no-noninteractive-element-interactions -- dropping files is a shortcut; the buttons inside do the same
    <section aria-label="Ajouter des photos" onDragOver={e => { e.preventDefault(); setDragging(true) }} onDragLeave={() => setDragging(false)}
      onDrop={e => { e.preventDefault(); setDragging(false); if (!disabled) onAdd(e.dataTransfer.files) }}
      className={`mb-8 grid gap-5 rounded-lg border-2 border-dashed p-5 sm:p-6 ${dragging ? 'border-ink bg-blotter' : 'border-violet'}`}>
      {about && <p className="max-w-prose">{about}</p>}
      <div className="flex flex-wrap items-end gap-3">
        <PhotoButtons multiple label="Photos des copies" disabled={disabled} onAdd={onAdd} />
        {children}
      </div>
    </section>
  )
}
