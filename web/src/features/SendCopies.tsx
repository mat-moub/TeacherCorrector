import { Camera, Images, X } from '@phosphor-icons/react'
import { useEffect, useRef, useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { api, kindLabels } from '../api'
import type { AssignmentDetail, Copy } from '../api'
import { buttonClass } from '../components/buttonClass'
import { Button, Empty, ErrorNote, IconButton, Loading, PageHead, Select } from '../components/ui'
import { count } from '../format'
import { useLoad } from '../useLoad'
import { distribute } from './distribute'
import type { PendingPhoto } from './distribute'

// Naming these types also makes an iPhone convert its HEIC photos to JPEG.
const imageTypes = 'image/jpeg,image/png,image/webp'

export function SendCopies() {
  const [params, setParams] = useSearchParams()
  const { data: assignments, error } = useLoad(api.assignments)
  const selected = Number(params.get('devoir')) || 0
  const detail = useLoad(() => selected ? api.assignment(selected) : Promise.resolve(undefined), String(selected))
  const [locked, setLocked] = useState(false)

  if (!assignments) return error ? <ErrorNote>{error}</ErrorNote> : <Loading />
  if (assignments.length === 0) {
    return (
      <>
        <PageHead title="Envoyer des copies" />
        <Empty title="Préparez d'abord le devoir" action={<Link to="/devoirs" className={buttonClass('primary')}>Voir les devoirs</Link>}>Les photos sont rangées par devoir et par élève.</Empty>
      </>
    )
  }
  return (
    <>
      <PageHead title="Envoyer des copies" />
      <div className="mb-8 max-w-lg">
        <Select label="Devoir" disabled={locked} value={selected || ''} hint={locked ? 'Envoyez ou retirez les photos en attente pour changer de devoir.' : undefined}
          onChange={e => setParams({ devoir: e.target.value }, { replace: true })}>
          <option value="" disabled>Choisir un devoir</option>
          {assignments.map(a => <option key={a.id} value={a.id}>{a.title} ({kindLabels[a.kind]}, {a.classroomName})</option>)}
        </Select>
      </div>
      <ErrorNote>{detail.error}</ErrorNote>
      {selected > 0 && !detail.data && !detail.error && <Loading />}
      {detail.data && (detail.data.copies.length === 0
        ? <Empty title="Cette classe n'a pas encore d'élèves" action={<Link to={`/classes/${detail.data.assignment.classroomId}`} className={buttonClass('primary')}>Ajouter des élèves</Link>}>Les photos sont rangées par élève.</Empty>
        : <Pile key={selected} detail={detail.data} onSent={detail.reload} onPending={setLocked} />)}
    </>
  )
}

/** The pile of photos being sorted, pupil by pupil, before it is sent. */
function Pile({ detail, onSent, onPending }: { detail: AssignmentDetail; onSent: () => Promise<void>; onPending: (pending: boolean) => void }) {
  const [photos, setPhotos] = useState<PendingPhoto[]>([])
  const [absent, setAbsent] = useState<ReadonlySet<number>>(new Set())
  const [pagesPerCopy, setPagesPerCopy] = useState(1)
  const [progress, setProgress] = useState<{ done: number; total: number }>()
  const [sent, setSent] = useState(0)
  const [dragging, setDragging] = useState(false)
  const camera = useRef<HTMLInputElement>(null)
  const files = useRef<HTMLInputElement>(null)
  const urls = useRef(new Set<string>())
  const sending = progress !== undefined
  const pending = photos.length > 0

  useEffect(() => onPending(pending), [pending, onPending])
  useEffect(() => {
    if (!pending) return
    const warn = (e: BeforeUnloadEvent) => e.preventDefault()
    window.addEventListener('beforeunload', warn)
    return () => window.removeEventListener('beforeunload', warn)
  }, [pending])
  useEffect(() => {
    const created = urls.current
    return () => { for (const url of created) URL.revokeObjectURL(url); created.clear() }
  }, [])

  const seats = detail.copies.map(c => ({ studentId: c.studentId, received: c.pageIds.length }))
  const places = distribute(photos, seats, absent, pagesPerCopy)
  const ready = photos.filter(p => places.get(p.id) != null)
  const loose = photos.filter(p => places.get(p.id) == null)

  const add = (list: FileList | null) => {
    const added = Array.from(list ?? []).filter(f => f.type.startsWith('image/')).map(file => {
      const url = URL.createObjectURL(file)
      urls.current.add(url)
      return { id: crypto.randomUUID(), file, url, studentId: null }
    })
    setSent(0)
    setPhotos(p => [...p, ...added])
  }
  const remove = (photo: PendingPhoto) => {
    URL.revokeObjectURL(photo.url)
    urls.current.delete(photo.url)
    setPhotos(p => p.filter(x => x.id !== photo.id))
  }
  const move = (id: string, studentId: number) => setPhotos(p => p.map(x => x.id === id ? { ...x, studentId, error: undefined } : x))

  const send = async () => {
    // The places are fixed first: they would shift as soon as a sent photo leaves the pile.
    const queue = ready.map(p => ({ ...p, studentId: places.get(p.id)! }))
    const fixed = new Map(queue.map(p => [p.id, p.studentId]))
    setPhotos(p => p.map(x => ({ ...x, studentId: fixed.get(x.id) ?? x.studentId, error: undefined })))
    setProgress({ done: 0, total: queue.length })
    let succeeded = 0
    // One at a time, so that the pages of a copy keep their order.
    for (const [index, photo] of queue.entries()) {
      try {
        await api.sendPage(detail.assignment.id, photo.studentId, photo.file)
        succeeded++
        remove(photo)
      } catch (e) {
        setPhotos(p => p.map(x => x.id === photo.id ? { ...x, error: (e as Error).message } : x))
      }
      setProgress({ done: index + 1, total: queue.length })
    }
    await onSent()
    setSent(succeeded)
    setProgress(undefined)
  }

  const thumb = (photo: PendingPhoto) => <Thumb key={photo.id} photo={photo} copies={detail.copies} place={places.get(photo.id) ?? null} disabled={sending} onMove={move} onRemove={remove} />
  return (
    <>
      {/* oxlint-disable-next-line jsx-a11y/no-noninteractive-element-interactions -- dropping files is a shortcut; the buttons inside do the same */}
      <section aria-label="Ajouter des photos" onDragOver={e => { e.preventDefault(); setDragging(true) }} onDragLeave={() => setDragging(false)}
        onDrop={e => { e.preventDefault(); setDragging(false); if (!sending) add(e.dataTransfer.files) }}
        className={`mb-8 grid gap-5 rounded-lg border-2 border-dashed p-5 sm:p-6 ${dragging ? 'border-ink bg-blotter' : 'border-violet'}`}>
        <p className="max-w-prose">Gardez la pile dans l'ordre alphabétique de la classe : chaque photo est rangée à la suite, chez l'élève suivant.</p>
        <div className="flex flex-wrap items-end gap-3">
          <Button tone="primary" disabled={sending} onClick={() => camera.current?.click()}><Camera size={20} aria-hidden />Prendre une photo</Button>
          <Button disabled={sending} onClick={() => files.current?.click()}><Images size={20} aria-hidden />Choisir des photos</Button>
          <input ref={camera} hidden type="file" accept={imageTypes} capture="environment" onChange={e => { add(e.target.files); e.target.value = '' }} />
          <input ref={files} hidden type="file" accept={imageTypes} multiple aria-label="Photos des copies" onChange={e => { add(e.target.files); e.target.value = '' }} />
          <div className="w-44">
            <Select label="Pages par copie" disabled={sending} value={pagesPerCopy} onChange={e => setPagesPerCopy(Number(e.target.value))}>
              {[1, 2, 3, 4].map(n => <option key={n} value={n}>{count(n, 'page')}</option>)}
            </Select>
          </div>
        </div>
      </section>

      {sent > 0 && !sending && (
        <output className="mb-6 block rounded-md bg-done-soft px-4 py-3 font-semibold text-done">
          {count(sent, 'photo envoyée', 'photos envoyées')}. <Link className="underline" to={`/devoirs/${detail.assignment.id}`}>Voir les copies</Link>
        </output>
      )}
      {photos.some(p => p.error) && !sending && <div className="mb-6"><ErrorNote>Certaines photos ne sont pas parties. Elles restent dans la liste, avec la raison : corrigez, puis renvoyez.</ErrorNote></div>}
      {loose.length > 0 && (
        <section className="mb-8 rounded-lg bg-margin-soft p-5">
          <h2 className="text-xl">{count(loose.length, 'photo')} à attribuer</h2>
          <p className="mb-4">Il n'y a plus d'élève sans copie. Choisissez un élève, ou retirez la photo.</p>
          <div className="flex flex-wrap gap-4">{loose.map(thumb)}</div>
        </section>
      )}

      <ul className="border-t border-violet">
        {detail.copies.map(c => {
          const own = photos.filter(p => places.get(p.id) === c.studentId)
          const away = absent.has(c.studentId)
          return (
            <li key={c.studentId} className="flex min-h-14 flex-wrap items-center gap-x-4 gap-y-3 border-b border-rule py-2">
              <span className={`min-w-44 flex-1 font-school text-lg ${away ? 'text-pencil line-through' : ''}`}><b>{c.lastName}</b> {c.firstName}</span>
              {own.length > 0 && <div className="flex flex-wrap gap-4">{own.map(thumb)}</div>}
              {c.pageIds.length > 0 && <span className="rounded bg-done-soft px-2 py-0.5 text-sm font-semibold text-done">Reçue, {count(c.pageIds.length, 'page')}</span>}
              {c.pageIds.length === 0 && (
                <label className="flex min-h-11 items-center gap-2 text-pencil">
                  <input type="checkbox" className="size-5 accent-ink" disabled={sending} checked={away} aria-label={`Pas de copie pour ${c.firstName} ${c.lastName}`}
                    onChange={e => setAbsent(s => { const next = new Set(s); if (e.target.checked) next.add(c.studentId); else next.delete(c.studentId); return next })} />
                  Pas de copie
                </label>
              )}
            </li>
          )
        })}
      </ul>

      {pending && (
        <div className="sticky bottom-20 mt-6 flex flex-wrap items-center justify-between gap-3 rounded-lg bg-ink p-3 pl-5 text-white lg:bottom-4">
          <p aria-live="polite">{progress ? `Envoi en cours : ${progress.done} sur ${progress.total}` : count(ready.length, 'photo prête', 'photos prêtes')}</p>
          <Button disabled={sending || ready.length === 0} onClick={send} className="text-ink">Envoyer {count(ready.length, 'photo')}</Button>
        </div>
      )}
    </>
  )
}

function Thumb({ photo, copies, place, disabled, onMove, onRemove }:
  { photo: PendingPhoto; copies: Copy[]; place: number | null; disabled: boolean; onMove: (id: string, studentId: number) => void; onRemove: (photo: PendingPhoto) => void }) {
  return (
    <div className="w-64">
      <div className="flex items-center gap-1">
        <a href={photo.url} target="_blank" rel="noreferrer" aria-label={`Agrandir la photo ${photo.file.name}`} className="h-16 w-12 shrink-0 overflow-hidden rounded-sm border border-rule">
          <img src={photo.url} alt="" className="size-full object-cover" />
        </a>
        <select aria-label={`Élève de la photo ${photo.file.name}`} disabled={disabled} value={place ?? ''} onChange={e => onMove(photo.id, Number(e.target.value))}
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
