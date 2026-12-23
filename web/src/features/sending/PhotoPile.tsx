import { PaperPlaneTilt } from '@phosphor-icons/react'
import { useEffect } from 'react'
import { Link } from 'react-router'
import type { AssignmentDetail, Copy } from '../../api'
import { Button, ErrorNote, ProgressBar, Working } from '../../components/ui'
import { count } from '../../format'
import { useDemo } from '../demo/demoContext'
import { CopyPile } from './CopyPile'
import type { PendingPhoto } from './distribute'
import { FilingChoice } from './FilingChoice'
import { PhotoPicker } from './PhotoPicker'
import { PhotoThumb } from './PhotoThumb'
import { usePhotoPile } from './usePhotoPile'
import type { Filing } from './usePhotoPile'

/** What the teacher has to do for each way of filing. */
const filingAdvice: Record<Filing, string> = {
  name: 'L’élève est retrouvé grâce au nom écrit sur sa copie, et ajouté à la classe s’il n’y est pas encore. En cas de doute, c’est vous qui choisissez.',
  order: 'Gardez la pile dans l’ordre alphabétique de la classe : chaque photo est rangée à la suite, chez l’élève suivant.',
}

/** The pile of photos before it is sent: by copy, or already sorted pupil by pupil. */
export function PhotoPile({ detail, onSent, onPending }: { detail: AssignmentDetail; onSent: () => Promise<void>; onPending: (pending: boolean) => void }) {
  // The pupils of a trial are only numbers: there is no name to read, and one photo each.
  const isFilingFixed = useDemo() !== null
  const pile = usePhotoPile(detail, onSent, isFilingFixed ? 'order' : 'name')
  const { progress, sentCount, readyCount } = pile
  const sending = progress !== undefined
  const pending = pile.photos.length > 0
  useEffect(() => onPending(pending), [pending, onPending])

  return (
    <>
      <PhotoPicker about={isFilingFixed ? undefined : filingAdvice[pile.filing]} disabled={sending} onAdd={pile.add}>
        {!isFilingFixed && <FilingChoice disabled={sending} filing={pile.filing} onFiling={pile.setFiling} pagesPerCopy={pile.pagesPerCopy} onPagesPerCopy={pile.setPagesPerCopy} />}
      </PhotoPicker>

      {sentCount > 0 && !sending && (
        <output className="mb-6 block rounded-md bg-done-soft px-4 py-3 font-semibold text-done">
          {count(sentCount, 'photo envoyée', 'photos envoyées')}. <Link className="underline" to={`/devoirs/${detail.assignment.id}`}>Voir les copies</Link>
        </output>
      )}
      {pile.photos.some(p => p.error) && !sending && <div className="mb-6"><ErrorNote>Certaines photos ne sont pas parties. Elles restent dans la liste, avec la raison : corrigez, puis renvoyez.</ErrorNote></div>}
      {pile.filing === 'name'
        ? <CopyPile copies={pile.copies} disabled={sending} sendingId={pile.sendingId} onRemove={pile.remove} />
        : <ClassPile detail={detail} pile={pile} sending={sending} canSkip={!isFilingFixed} />}

      {pending && (
        <div className="sticky bottom-20 mt-6 flex flex-wrap items-center justify-between gap-3 rounded-lg bg-ink p-3 pl-5 text-white lg:bottom-4">
          <p aria-live="polite">{progress ? <Working>Envoi en cours : {progress.done} sur {progress.total}</Working> : count(readyCount, 'photo prête', 'photos prêtes')}</p>
          <Button busy={sending} disabled={readyCount === 0} onClick={pile.send} className="text-ink"><PaperPlaneTilt size={20} aria-hidden />Envoyer {count(readyCount, 'photo')}</Button>
          {progress && <div className="w-full pr-2"><ProgressBar done={progress.done} total={progress.total} className="bg-white/25" fill="bg-white" /></div>}
        </div>
      )}
    </>
  )
}

/** The class list, with the photos filed under each pupil. `canSkip`: a pupil can be marked as having no copy. */
function ClassPile({ detail, pile, sending, canSkip }: { detail: AssignmentDetail; pile: ReturnType<typeof usePhotoPile>; sending: boolean; canSkip: boolean }) {
  const loose = pile.photosOf(null)
  const thumbs = (photos: PendingPhoto[], studentId: number | null) => photos.map(photo =>
    <PhotoThumb key={photo.id} photo={photo} disabled={sending} sending={photo.id === pile.sendingId} onRemove={pile.remove} filing={{ copies: detail.copies, studentId, onMove: pile.move }} />)
  return (
    <>
      {loose.length > 0 && (
        <section className="mb-8 rounded-lg bg-margin-soft p-5">
          <h2 className="text-xl">{count(loose.length, 'photo')} à attribuer</h2>
          <p className="mb-4">Il n'y a plus d'élève sans copie. Choisissez un élève, ou retirez la photo.</p>
          <div className="flex flex-wrap gap-4">{thumbs(loose, null)}</div>
        </section>
      )}

      {detail.copies.length === 0 && <p className="mb-4 text-pencil">Cette classe n’a pas encore d’élèves. <Link className="font-semibold text-ink underline" to={`/classes/${detail.assignment.classroomId}`}>Ajouter des élèves</Link></p>}
      <ul className="border-t border-violet">
        {detail.copies.map(copy => {
          const own = pile.photosOf(copy.studentId)
          const absent = pile.absent.has(copy.studentId)
          return (
            <li key={copy.studentId} className="flex min-h-14 flex-wrap items-center gap-x-4 gap-y-3 border-b border-rule py-2">
              <span className={`min-w-44 flex-1 font-school text-lg ${absent ? 'text-pencil line-through' : ''}`}><b>{copy.lastName}</b> {copy.firstName}</span>
              {own.length > 0 && <div className="flex flex-wrap gap-4">{thumbs(own, copy.studentId)}</div>}
              {copy.pageIds.length > 0
                ? <span className="rounded bg-done-soft px-2 py-0.5 text-sm font-semibold text-done">Reçue, {count(copy.pageIds.length, 'page')}</span>
                : canSkip && <AbsentToggle copy={copy} absent={absent} disabled={sending} onToggle={pile.toggleAbsent} />}
            </li>
          )
        })}
      </ul>
    </>
  )
}

function AbsentToggle({ copy, absent, disabled, onToggle }: { copy: Copy; absent: boolean; disabled: boolean; onToggle: (studentId: number) => void }) {
  return (
    <label className="flex min-h-11 items-center gap-2 text-pencil">
      <input type="checkbox" className="size-5 accent-ink" disabled={disabled} checked={absent}
        aria-label={`Pas de copie pour ${copy.firstName} ${copy.lastName}`} onChange={() => onToggle(copy.studentId)} />
      Pas de copie
    </label>
  )
}
