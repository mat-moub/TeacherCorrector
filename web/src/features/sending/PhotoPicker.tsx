import { Camera, Images } from '@phosphor-icons/react'
import { useRef, useState } from 'react'
import type { ReactNode } from 'react'
import { imageTypes } from '../../components/imageTypes'
import { Button, Extra } from '../../components/ui'

/** Adds photos from the camera, from files or by dropping them. `children`: how they are to be filed. */
export function PhotoPicker({ about, disabled, onAdd, children }:
  { about?: string; disabled: boolean; onAdd: (files: FileList | null) => void; children?: ReactNode }) {
  const [dragging, setDragging] = useState(false)
  const camera = useRef<HTMLInputElement>(null)
  const files = useRef<HTMLInputElement>(null)
  const pick = (input: HTMLInputElement) => {
    onAdd(input.files)
    // Lets the same photo be chosen again.
    input.value = ''
  }
  return (
    // oxlint-disable-next-line jsx-a11y/no-noninteractive-element-interactions -- dropping files is a shortcut; the buttons inside do the same
    <section aria-label="Ajouter des photos" onDragOver={e => { e.preventDefault(); setDragging(true) }} onDragLeave={() => setDragging(false)}
      onDrop={e => { e.preventDefault(); setDragging(false); if (!disabled) onAdd(e.dataTransfer.files) }}
      className={`mb-8 grid gap-5 rounded-lg border-2 border-dashed p-5 sm:p-6 ${dragging ? 'border-ink bg-blotter' : 'border-violet'}`}>
      {about && <p className="max-w-prose">{about}</p>}
      <div className="flex flex-wrap items-end gap-3">
        <Button tone="primary" disabled={disabled} onClick={() => camera.current?.click()}><Camera size={20} aria-hidden /><span><Extra>Prendre une</Extra> <span className="inline-block max-sm:first-letter:uppercase">photo</span></span></Button>
        <Button disabled={disabled} onClick={() => files.current?.click()}><Images size={20} aria-hidden /><span>Choisir <Extra>des photos</Extra></span></Button>
        <input ref={camera} hidden type="file" accept={imageTypes} capture="environment" onChange={e => pick(e.target)} />
        <input ref={files} hidden type="file" accept={imageTypes} multiple aria-label="Photos des copies" onChange={e => pick(e.target)} />
        {children}
      </div>
    </section>
  )
}
