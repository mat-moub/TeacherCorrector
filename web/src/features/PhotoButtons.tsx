import { Camera, Images } from '@phosphor-icons/react'
import { useRef } from 'react'
import { imageTypes } from '../components/imageTypes'
import { Button, Extra } from '../components/ui'

/** Takes a photo, or chooses it among the files: two buttons that always share a line, closer to their words on a phone. Without `multiple`, one at a time. `label` names what is chosen. */
export function PhotoButtons({ label, tone = 'primary', multiple = false, disabled = false, onAdd }:
  { label: string; tone?: 'primary' | 'plain'; multiple?: boolean; disabled?: boolean; onAdd: (files: FileList | null) => void }) {
  const camera = useRef<HTMLInputElement>(null)
  const files = useRef<HTMLInputElement>(null)
  const pick = (input: HTMLInputElement) => {
    onAdd(input.files)
    // Lets the same photo be chosen again.
    input.value = ''
  }
  return (
    <div className="flex gap-2">
      <Button className="max-sm:px-3" tone={tone} disabled={disabled} onClick={() => camera.current?.click()}><Camera size={20} aria-hidden /><span><Extra>Prendre une</Extra> <span className="inline-block max-sm:first-letter:uppercase">photo</span></span></Button>
      <Button className="max-sm:px-3" disabled={disabled} onClick={() => files.current?.click()}><Images size={20} aria-hidden /><span>Choisir <Extra>{multiple ? 'des photos' : 'une photo'}</Extra></span></Button>
      <input ref={camera} hidden type="file" accept={imageTypes} capture="environment" onChange={e => pick(e.target)} />
      <input ref={files} hidden type="file" accept={imageTypes} multiple={multiple} aria-label={label} onChange={e => pick(e.target)} />
    </div>
  )
}
