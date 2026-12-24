import { Camera, Trash } from '@phosphor-icons/react'
import { useEffect, useRef, useState } from 'react'
import type { ReactNode } from 'react'
import { api } from '../api'
import { barItemClass } from '../components/buttonClass'
import { FormDialog } from '../components/dialogs'
import { count } from '../format'
import { useDemo } from './demo/demoContext'
import { PhotoButtons } from './PhotoButtons'

/** A page of a copy, and the copy it belongs to. `index` starts at 0. `isExample`: a copy given to practice, whose photos stay. */
export interface CopyPage { copyId: number; name: string; pageIds: number[]; index: number; isExample: boolean }

interface Props {
  page: CopyPage
  /** Another action on the page, first in the bar. */
  children?: ReactNode
  onReplaced: () => Promise<void> | void
  /** `isWholeCopy`: nothing is left of the copy. */
  onDeleted: (isWholeCopy: boolean) => Promise<void> | void
}

/** Mends a mistake on a copy: another photo in the place of the page, or no page, or no copy at all. */
export function PageActions({ page, children, onReplaced, onDeleted }: Props) {
  const demo = useDemo()
  const [open, setOpen] = useState<'replace' | 'delete'>()
  const close = () => setOpen(undefined)
  return (
    <>
      <div className="flex grow divide-x divide-rule rounded-md border border-rule">
        {children}
        {!page.isExample && <button type="button" className={barItemClass()} onClick={() => setOpen('replace')}><Camera size={20} aria-hidden />Changer la photo</button>}
        <button type="button" className={barItemClass('danger')} onClick={() => setOpen('delete')}><Trash size={20} aria-hidden />Supprimer</button>
      </div>
      {open === 'replace' && <ReplacePhoto page={page} onReplaced={onReplaced} onClose={close} />}
      {/* A photo deleted from a trial can be sent again: its count changes. */}
      {open === 'delete' && <DeletePages page={page} onDeleted={async whole => { await demo?.reload(); await onDeleted(whole) }} onClose={close} />}
    </>
  )
}

function ReplacePhoto({ page: { name, pageIds, index }, onReplaced, onClose }: { page: CopyPage; onReplaced: Props['onReplaced']; onClose: () => void }) {
  const [photo, setPhoto] = useState<File>()
  return (
    <FormDialog title={pageIds.length > 1 ? `${name} : changer la photo de la page ${index + 1}` : `${name} : changer la photo`} save="Utiliser cette photo" ready={!!photo} onClose={onClose}
      onSave={async () => { await api.replacePage(pageIds[index], photo!); await onReplaced() }}>
      <p className="text-pencil">La nouvelle photo sera lue à la place de l’ancienne, qui sera effacée avec son texte et la correction de la copie.</p>
      {photo && <Preview photo={photo} />}
      <div className="flex flex-wrap gap-2"><PhotoButtons label="Nouvelle photo" tone={photo ? 'plain' : 'primary'} onAdd={files => { if (files?.[0]) setPhoto(files[0]) }} /></div>
    </FormDialog>
  )
}

function Preview({ photo }: { photo: File }) {
  const image = useRef<HTMLImageElement>(null)
  useEffect(() => {
    const url = URL.createObjectURL(photo)
    image.current!.src = url
    return () => URL.revokeObjectURL(url)
  }, [photo])
  return <img ref={image} alt="Aperçu avant l’envoi" className="mx-auto max-h-[45dvh] max-w-full rounded-sm border border-rule" />
}

function DeletePages({ page: { copyId, name, pageIds, index, isExample }, onDeleted, onClose }: { page: CopyPage; onDeleted: (isWholeCopy: boolean) => Promise<void>; onClose: () => void }) {
  const hasOthers = pageIds.length > 1
  const [isWhole, setIsWhole] = useState(!hasOthers)
  return (
    <FormDialog title={hasOthers ? `${name} : que supprimer ?` : `${name} : supprimer la copie ?`} save={isWhole ? 'Supprimer la copie' : 'Supprimer la page'} saveIcon={Trash} onClose={onClose}
      onSave={async () => { await (isWhole ? api.deleteCopy(copyId) : api.deletePage(pageIds[index])); await onDeleted(isWhole) }}>
      {hasOthers && (
        <fieldset>
          <legend className="sr-only">Ce qui sera supprimé</legend>
          <Choice label={`La page ${index + 1} seulement`} checked={!isWhole} onChoose={() => setIsWhole(false)} />
          <Choice label={`Toute la copie, ${count(pageIds.length, 'page')}`} checked={isWhole} onChoose={() => setIsWhole(true)} />
        </fieldset>
      )}
      <p className="text-pencil">
        {isWhole ? 'Les photos, le texte lu et la correction seront effacés définitivement.' : 'La photo de cette page, son texte et la correction de la copie seront effacés définitivement.'}
        {!isExample && ' L’élève reste dans la classe : vous pourrez envoyer une autre photo.'}
      </p>
    </FormDialog>
  )
}

const Choice = ({ label, checked, onChoose }: { label: string; checked: boolean; onChoose: () => void }) => (
  <label className="flex min-h-11 items-center gap-3"><input type="radio" name="what" checked={checked} onChange={onChoose} className="size-5 accent-ink" />{label}</label>
)
