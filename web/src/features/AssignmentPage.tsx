import { Camera } from '@phosphor-icons/react'
import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { api, kindLabels, pageUrl } from '../api'
import type { Copy } from '../api'
import { buttonClass } from '../components/buttonClass'
import { ConfirmDialog, Dialog } from '../components/dialogs'
import { Button, ErrorNote, Loading, PageHead, Received } from '../components/ui'
import { count, formatDay } from '../format'
import { useLoad, useRefresh } from '../useLoad'
import { AssignmentForm } from './AssignmentForm'
import { CopyGrade } from './CopyGrade'
import { CopyReading } from './CopyReading'

export function AssignmentPage() {
  const id = Number(useParams().id)
  const navigate = useNavigate()
  const { data, error, reload } = useLoad(() => api.assignment(id), String(id))
  const [open, setOpen] = useState<'edit' | 'delete'>()
  const [viewing, setViewing] = useState<{ copy: Copy; page: number }>()
  useRefresh(data?.copies.some(c => c.reading === 'Pending') ?? false, reload)
  if (!data) return error ? <ErrorNote>{error}</ErrorNote> : <Loading />
  const { assignment, copies, referenceText } = data
  const approved = copies.filter(c => c.score?.isApproved).length
  return (
    <>
      <PageHead title={assignment.title} note={`${kindLabels[assignment.kind]}, ${assignment.classroomName}, ${formatDay(assignment.givenOn)}, noté sur ${assignment.maxScore}`}>
        <Button onClick={() => setOpen('edit')}>Modifier</Button>
        <Button tone="danger" onClick={() => setOpen('delete')}>Supprimer</Button>
        <Link to={`/envoi?devoir=${id}`} className={buttonClass('primary')}><Camera size={20} aria-hidden />Envoyer des copies</Link>
      </PageHead>
      <ErrorNote>{error}</ErrorNote>
      <details className="mb-8 rounded-lg bg-blotter px-5 py-3">
        <summary className="py-1 font-semibold">{assignment.kind === 'Dictation' ? 'Texte dicté' : 'Énoncé et réponses attendues'}</summary>
        <p className="max-w-prose py-2 whitespace-pre-wrap">{referenceText || 'Pas encore renseigné. Choisissez « Modifier » pour l’ajouter.'}</p>
      </details>
      <div className="mb-4 flex flex-wrap items-end justify-between gap-4">
        <h2 className="text-xl">Copies de la classe</h2>
        {approved > 0 && <p className="font-semibold text-done">{count(approved, 'note validée', 'notes validées')} sur {assignment.received}</p>}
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
                  <span className="rounded bg-done-soft px-2 py-0.5 text-sm font-semibold text-done">Reçue, {count(c.pageIds.length, 'page')}</span>
                  <CopyReading assignmentId={id} copy={c} onRetried={reload} />
                  {assignment.kind === 'Dictation' && <CopyGrade assignment={assignment} copy={c} />}
                  <span className="flex gap-2">
                    {c.pageIds.map((page, i) => (
                      <button key={page} type="button" aria-label={`Voir la page ${i + 1} de ${c.firstName} ${c.lastName}`} onClick={() => setViewing({ copy: c, page: i })}
                        className="h-14 w-11 overflow-hidden rounded-sm border border-rule hover:border-ink">
                        <img src={pageUrl(page)} alt="" loading="lazy" className="size-full object-cover" />
                      </button>
                    ))}
                  </span>
                </>
              )}
          </li>
        ))}
      </ul>
      {viewing && <CopyViewer {...viewing} onDeleted={reload} onClose={() => setViewing(undefined)} />}
      {open === 'edit' && <AssignmentForm detail={data} classrooms={[]} onSaved={() => reload()} onClose={() => setOpen(undefined)} />}
      {open === 'delete' && (
        <ConfirmDialog title={`Supprimer « ${assignment.title} » ?`} confirm="Supprimer le devoir" onClose={() => setOpen(undefined)}
          onConfirm={async () => { await api.deleteAssignment(id); await navigate('/devoirs') }}>
          {assignment.received > 0 ? `${count(assignment.received, 'copie')} et leurs photos seront supprimées aussi. ` : ''}Cette suppression est définitive.
        </ConfirmDialog>
      )}
    </>
  )
}

function CopyViewer({ copy, page, onDeleted, onClose }: { copy: Copy; page: number; onDeleted: () => Promise<void>; onClose: () => void }) {
  const [index, setIndex] = useState(page)
  const [confirming, setConfirming] = useState(false)
  const name = `${copy.firstName} ${copy.lastName}`
  if (confirming) {
    return (
      <ConfirmDialog title={`Supprimer la page ${index + 1} de ${name} ?`} confirm="Supprimer la page" onClose={onClose}
        onConfirm={async () => { await api.deletePage(copy.pageIds[index]); await onDeleted() }}>
        La photo sera supprimée définitivement. Vous pourrez en envoyer une autre.
      </ConfirmDialog>
    )
  }
  return (
    <Dialog wide title={`${name}, page ${index + 1} sur ${copy.pageIds.length}`} onClose={onClose}>
      <img src={pageUrl(copy.pageIds[index])} alt={`Copie de ${name}, page ${index + 1}`} className="mx-auto max-h-[65dvh] max-w-full" />
      <div className="mt-5 flex flex-wrap justify-between gap-2">
        <Button tone="danger" onClick={() => setConfirming(true)}>Supprimer cette page</Button>
        {copy.pageIds.length > 1 && (
          <div className="flex gap-2">
            <Button disabled={index === 0} onClick={() => setIndex(i => i - 1)}>Page précédente</Button>
            <Button disabled={index === copy.pageIds.length - 1} onClick={() => setIndex(i => i + 1)}>Page suivante</Button>
          </div>
        )}
      </div>
    </Dialog>
  )
}
