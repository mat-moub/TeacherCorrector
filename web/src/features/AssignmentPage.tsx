import { ArrowLeft, Camera, PencilSimple, Plus, SealCheck, Trash } from '@phosphor-icons/react'
import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { api, kindLabels, pageUrl } from '../api'
import { buttonClass } from '../components/buttonClass'
import { ConfirmDialog, Dialog } from '../components/dialogs'
import { PageTurner } from '../components/PageTurner'
import { Button, ErrorNote, Extra, Loading, PageHead, ProgressBar, Received, Working } from '../components/ui'
import { count, formatDay, fullName } from '../format'
import { useLoad, useRefresh } from '../useLoad'
import { AssignmentForm } from './AssignmentForm'
import { CopyGrade } from './CopyGrade'
import { CopyReading } from './CopyReading'
import { useDemo } from './demo/demoContext'
import { PageThumbs } from './PageThumbs'
import { UnassignedCopies } from './UnassignedCopies'

export function AssignmentPage() {
  const id = Number(useParams().id)
  const navigate = useNavigate()
  const demo = useDemo()
  const { data, error, reload } = useLoad(() => api.assignment(id), String(id))
  const [open, setOpen] = useState<'edit' | 'delete'>()
  const [viewing, setViewing] = useState<Viewing>()
  useRefresh(data && [...data.copies, ...data.unassigned].some(c => c.reading === 'Pending') || false, reload)
  if (!data) return error ? <ErrorNote>{error}</ErrorNote> : <Loading />
  const { assignment, copies, unassigned, referenceText, isReadingPaused } = data
  const photographed = assignment.received + unassigned.length
  const approved = copies.filter(c => c.score?.isApproved).length
  const sent = [...copies.filter(c => c.pageIds.length > 0), ...unassigned]
  const beingRead = isReadingPaused ? 0 : sent.filter(c => c.reading === 'Pending').length
  return (
    <>
      <PageHead title={assignment.title} note={`${kindLabels[assignment.kind]}, ${assignment.classroomName}, ${formatDay(assignment.givenOn)}, noté sur ${assignment.maxScore}`}>
        {demo
          ? <Link to="/demo" className={buttonClass()}><ArrowLeft size={20} aria-hidden /><span>Étapes <Extra>de l’essai</Extra></span></Link>
          : (
            <>
              <Button onClick={() => setOpen('edit')}><PencilSimple size={20} aria-hidden /><Extra>Modifier</Extra></Button>
              <Button tone="danger" onClick={() => setOpen('delete')}><Trash size={20} aria-hidden /><Extra>Supprimer</Extra></Button>
            </>
          )}
        {!demo && !assignment.isExample && <Link to={`/envoi?devoir=${id}`} className={buttonClass('primary')}><Camera size={20} aria-hidden /><span>Envoyer <Extra>des copies</Extra></span></Link>}
      </PageHead>
      <ErrorNote>{error}</ErrorNote>
      {isReadingPaused && (
        <p role="status" className="mb-6 rounded-md bg-margin-soft px-4 py-3 text-alert">
          {demo
            ? 'La lecture s’arrête ici : l’aide automatique prévue pour les essais est épuisée. Vous pouvez encore corriger les copies déjà lues.'
            : 'La lecture des copies est en attente : il n’y a plus de crédit IA cette semaine. Elle reprendra lundi, ou dès que l’administrateur en attribue.'}
        </p>
      )}
      {beingRead > 0 && (
        <div role="status" className="mb-6 grid gap-2 rounded-lg bg-blotter px-5 py-4">
          <Working className="font-semibold">Lecture des copies : {sent.length - beingRead} sur {sent.length}</Working>
          <ProgressBar done={sent.length - beingRead} total={sent.length} />
        </div>
      )}
      <details className="mb-8 rounded-lg bg-blotter px-5 py-3">
        <summary className="py-1 font-semibold">{assignment.kind === 'Dictation' ? 'Texte dicté' : 'Énoncé et réponses attendues'}</summary>
        <p className="max-w-prose py-2 whitespace-pre-wrap">{referenceText || 'Pas encore renseigné. Choisissez « Modifier » pour l’ajouter.'}</p>
      </details>
      {assignment.kind === 'Dictation' && !referenceText && photographed > 0 && (
        <div className="mb-8 flex flex-wrap items-center gap-x-4 gap-y-2">
          <p>Il manque le texte dicté pour corriger les copies.</p>
          <Button onClick={() => setOpen('edit')}><Plus size={20} aria-hidden />Ajouter le texte dicté</Button>
        </div>
      )}
      <UnassignedCopies unassigned={unassigned} copies={copies} paused={isReadingPaused} onChanged={reload} onView={(c, page) => setViewing({ name: 'Copie à attribuer', pageIds: c.pageIds, page })} />
      <div className="mb-4 flex flex-wrap items-end justify-between gap-4">
        <h2 className="text-xl">Copies de la classe</h2>
        {approved > 0 && <p className="flex items-center gap-1.5 font-semibold text-done"><SealCheck size={20} aria-hidden />{count(approved, 'note validée', 'notes validées')} sur {assignment.received}</p>}
        <Received received={assignment.received} students={assignment.students} />
      </div>
      {copies.length === 0 && <p className="text-pencil">Cette classe n'a pas encore d'élèves. <Link className="font-semibold text-ink underline" to={`/classes/${assignment.classroomId}`}>Ajouter des élèves</Link></p>}
      <ul className="border-t border-violet">
        {copies.map(c => (
          <li key={c.studentId} className="flex min-h-16 flex-wrap items-center gap-x-4 gap-y-2 border-b border-rule py-2">
            <span className="min-w-44 flex-1 font-school text-lg"><b>{c.lastName}</b> {c.firstName}</span>
            {c.pageIds.length === 0
              ? <span className="text-pencil">Pas encore reçue</span>
              : (
                <>
                  <PageThumbs pageIds={c.pageIds} owner={`de ${fullName(c)}`} onView={page => setViewing({ name: fullName(c), pageIds: c.pageIds, page })} />
                  <div className="flex flex-wrap items-center gap-x-4 gap-y-2 empty:hidden max-sm:w-full">
                    <CopyReading assignmentId={id} copy={c} paused={isReadingPaused} onChanged={reload} />
                    {assignment.kind === 'Dictation' && <CopyGrade assignment={assignment} copy={c} />}
                  </div>
                </>
              )}
          </li>
        ))}
      </ul>
      {viewing && <CopyViewer {...viewing} onDeleted={demo ? undefined : reload} onClose={() => setViewing(undefined)} />}
      {open === 'edit' && <AssignmentForm detail={data} classrooms={[]} onSaved={() => reload()} onClose={() => setOpen(undefined)} />}
      {open === 'delete' && (
        <ConfirmDialog title={`Supprimer « ${assignment.title} » ?`} confirm="Supprimer le devoir" onClose={() => setOpen(undefined)}
          onConfirm={async () => { await api.deleteAssignment(id); await navigate('/devoirs') }}>
          {photographed > 0 ? `${count(photographed, 'copie')} et leurs photos seront supprimées aussi. ` : ''}Cette suppression est définitive.
        </ConfirmDialog>
      )}
    </>
  )
}

interface Viewing { name: string; pageIds: number[]; page: number }

/** Without `onDeleted`, the pages can only be looked at. */
function CopyViewer({ name, pageIds, page, onDeleted, onClose }: Viewing & { onDeleted?: () => Promise<void>; onClose: () => void }) {
  const [index, setIndex] = useState(page)
  const [confirming, setConfirming] = useState(false)
  if (confirming && onDeleted) {
    return (
      <ConfirmDialog title={`${name} : supprimer la page ${index + 1} ?`} confirm="Supprimer la page" onClose={onClose}
        onConfirm={async () => { await api.deletePage(pageIds[index]); await onDeleted() }}>
        La photo sera supprimée définitivement. Vous pourrez en envoyer une autre.
      </ConfirmDialog>
    )
  }
  return (
    <Dialog wide title={`${name}, page ${index + 1} sur ${pageIds.length}`} onClose={onClose}>
      <img src={pageUrl(pageIds[index])} alt={`${name}, page ${index + 1}`} className="mx-auto max-h-[65dvh] max-w-full" />
      <div className="mt-5 flex flex-wrap justify-between gap-2">
        {onDeleted && <Button tone="danger" onClick={() => setConfirming(true)}><Trash size={20} aria-hidden /><span>Supprimer <Extra>cette page</Extra></span></Button>}
        {pageIds.length > 1 && <PageTurner index={index} count={pageIds.length} onTurn={setIndex} />}
      </div>
    </Dialog>
  )
}
