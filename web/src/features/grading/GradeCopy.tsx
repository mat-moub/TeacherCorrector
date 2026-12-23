import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { api } from '../../api'
import type { Copy } from '../../api'
import { buttonClass } from '../../components/buttonClass'
import { PagePhoto } from '../../components/PagePhoto'
import { Button, Empty, ErrorNote, Loading, PageHead } from '../../components/ui'
import { fullName } from '../../format'
import { useLoad } from '../../useLoad'
import { isToGrade, nextCopy } from '../nextCopy'
import type { PageSpot } from './findSpot'
import { GradingPanel } from './GradingPanel'

/** Where the teacher goes over the mistakes of a dictation and its score. */
export function GradeCopy() {
  const params = useParams()
  const id = Number(params.id)
  const studentId = Number(params.studentId)
  const navigate = useNavigate()
  const { data, error } = useLoad(() => api.assignment(id), `${id}/${studentId}`)
  if (!data) return error ? <ErrorNote>{error}</ErrorNote> : <Loading />

  const copy = data.copies.find(c => c.studentId === studentId)
  const backLink = <Link to={`/devoirs/${id}`} className={buttonClass()}>Retour au devoir</Link>
  if (!copy || copy.pageIds.length === 0) return <Empty title="Copie introuvable" action={backLink}>Cet élève n'a pas de copie pour ce devoir. Elle a peut-être été supprimée.</Empty>

  const next = nextCopy(data.copies, studentId, isToGrade)
  const goOn = async () => {
    // Loaded again: other copies were checked, or approved, in the meantime. The assignment page shows what is left.
    const waiting = nextCopy(await api.assignment(id).then(d => d.copies, () => []), studentId, isToGrade)
    await navigate(waiting ? `/devoirs/${id}/copies/${waiting.studentId}/correction` : `/devoirs/${id}`)
  }
  return (
    <>
      <PageHead title={fullName(copy)} note={`${data.assignment.title}, correction`}>
        {backLink}
        <Link to={`/devoirs/${id}/copies/${studentId}`} className={buttonClass()}>Revoir la lecture</Link>
        {next && <Link to={`/devoirs/${id}/copies/${next.studentId}/correction`} className={buttonClass()}>Copie suivante</Link>}
      </PageHead>
      <CopyGrading key={studentId} assignmentId={id} copy={copy} onApproved={goOn} />
    </>
  )
}

function CopyGrading({ assignmentId, copy, onApproved }: { assignmentId: number; copy: Copy; onApproved: () => Promise<void> }) {
  const { data, error } = useLoad(() => api.grading(assignmentId, copy.studentId))
  const [page, setPage] = useState(0)
  const [target, setTarget] = useState<PageSpot>()
  const pageId = copy.pageIds[page]
  const look = (next?: PageSpot) => {
    setTarget(next)
    if (next) setPage(Math.max(0, copy.pageIds.indexOf(next.pageId)))
  }
  return (
    <div className="grid gap-6 lg:grid-cols-2 lg:gap-8">
      <PagePhoto pageId={pageId} label={`Copie de ${fullName(copy)}, page ${page + 1}`} spot={target?.pageId === pageId ? target.spot : undefined} />
      <div className="min-w-0">
        {copy.pageIds.length > 1 && (
          <div className="mb-4 flex flex-wrap items-center gap-2">
            <Button disabled={page === 0} onClick={() => setPage(p => p - 1)}>Page précédente</Button>
            <Button disabled={page === copy.pageIds.length - 1} onClick={() => setPage(p => p + 1)}>Page suivante</Button>
            <span className="text-pencil">Page {page + 1} sur {copy.pageIds.length}</span>
          </div>
        )}
        {!data && (error ? <ErrorNote>{error}</ErrorNote> : <Loading />)}
        {data && <GradingPanel assignmentId={assignmentId} studentId={copy.studentId} proposed={data} onLook={look} onApproved={onApproved} />}
      </div>
    </div>
  )
}
