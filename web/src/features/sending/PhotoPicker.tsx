import { Camera, Images } from '@phosphor-icons/react'
import { useRef, useState } from 'react'
import { Select } from '../../components/fields'
import { imageTypes } from '../../components/imageTypes'
import { Button, Extra } from '../../components/ui'
import { count } from '../../format'
import type { Filing } from './usePhotoPile'

/** Adds photos from the camera, from files or by dropping them. */
export function PhotoPicker({ disabled, filing, onFiling, pagesPerCopy, onPagesPerCopy, onAdd }:
  { disabled: boolean; filing: Filing; onFiling: (filing: Filing) => void; pagesPerCopy: number; onPagesPerCopy: (pages: number) => void; onAdd: (files: FileList | null) => void }) {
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
      <p className="max-w-prose">{filing === 'name'
        ? 'L’élève est retrouvé grâce au nom écrit sur sa copie, et ajouté à la classe s’il n’y est pas encore. En cas de doute, c’est vous qui choisissez.'
        : 'Gardez la pile dans l’ordre alphabétique de la classe : chaque photo est rangée à la suite, chez l’élève suivant.'}</p>
      <div className="flex flex-wrap items-end gap-3">
        <Button tone="primary" disabled={disabled} onClick={() => camera.current?.click()}><Camera size={20} aria-hidden /><span><Extra>Prendre une</Extra> <span className="inline-block max-sm:first-letter:uppercase">photo</span></span></Button>
        <Button disabled={disabled} onClick={() => files.current?.click()}><Images size={20} aria-hidden /><span>Choisir <Extra>des photos</Extra></span></Button>
        <input ref={camera} hidden type="file" accept={imageTypes} capture="environment" onChange={e => pick(e.target)} />
        <input ref={files} hidden type="file" accept={imageTypes} multiple aria-label="Photos des copies" onChange={e => pick(e.target)} />
        <div className="w-60">
          <Select label="Ranger les copies" disabled={disabled} value={filing} onChange={e => onFiling(e.target.value as Filing)}>
            <option value="name">Selon le nom sur la copie</option>
            <option value="order">Dans l’ordre de la classe</option>
          </Select>
        </div>
        <div className="w-44">
          <Select label="Pages par copie" disabled={disabled} value={pagesPerCopy} onChange={e => onPagesPerCopy(Number(e.target.value))}>
            {[1, 2, 3, 4].map(n => <option key={n} value={n}>{count(n, 'page')}</option>)}
          </Select>
        </div>
      </div>
    </section>
  )
}
