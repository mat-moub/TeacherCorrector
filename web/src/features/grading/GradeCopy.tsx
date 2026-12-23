import { ArrowLeft, ArrowRight, BookOpenText } from '@phosphor-icons/react'
import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { api } from '../../api'
import type { Copy } from '../../api'
import { buttonClass } from '../../components/buttonClass'
import { PagePhoto } from '../../components/PagePhoto'
import { Empty, ErrorNote, Extra, Loading, PageHead } from '../../components/ui'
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
  if (!copy || copy.pageIds.length === 0) return <Empty title="Copie introuvable" action={<Link to={`/devoirs/${id}`} className={buttonClass()}><ArrowLeft size={20} aria-hidden />Retour au devoir</Link>}>Cet élève n'a pas de copie pour ce devoir. Elle a peut-être été supprimée.</Empty>

  const next = nextCopy(data.copies, studentId, isToGrade)
  const goOn = async () => {
    // Loaded again: other copies were checked, or approved, in the meantime. The assignment page shows what is left.
    const waiting = nextCopy(await api.assignment(id).then(d => d.copies, () => []), studentId, isToGrade)
    await navigate(waiting ? `/devoirs/${id}/copies/${waiting.studentId}/correction` : `/devoirs/${id}`)
  }
  return (
    <>
      <PageHead title={fullName(copy)} note={`${data.assignment.title}, correction`} back={{ to: `/devoirs/${id}`, label: 'Retour au devoir' }}>
        <Link to={`/devoirs/${id}/copies/${studentId}?retour=correction`} className={buttonClass()}><BookOpenText size={20} aria-hidden /><Extra>Revoir la lecture</Extra></Link>
        {next && <Link to={`/devoirs/${id}/copies/${next.studentId}/correction`} className={buttonClass()}><Extra>Copie suivante</Extra><ArrowRight size={20} aria-hidden /></Link>}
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
    <div className="grid gap-3 lg:grid-cols-2 lg:gap-8">
      <PagePhoto pageId={pageId} label={`Copie de ${fullName(copy)}, page ${page + 1}`} spot={target?.pageId === pageId ? target.spot : undefined}
        pages={{ index: page, count: copy.pageIds.length, onTurn: setPage }} />
      <div className="min-w-0">
        {!data && (error ? <ErrorNote>{error}</ErrorNote> : <Loading />)}
        {data && <GradingPanel assignmentId={assignmentId} studentId={copy.studentId} proposed={data} onLook={look} onApproved={onApproved} />}
      </div>
    </div>
  )
}
