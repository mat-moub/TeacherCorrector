import { ArrowLeft, ArrowRight, BookOpenText } from '@phosphor-icons/react'
import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { api } from '../../api'
import type { Assignment, Copy } from '../../api'
import { barItemClass, buttonClass } from '../../components/buttonClass'
import { PagePhoto } from '../../components/PagePhoto'
import { Empty, ErrorNote, Extra, Loading, PageHead } from '../../components/ui'
import { fullName } from '../../format'
import { useLoad } from '../../useLoad'
import { isToGrade, nextCopy } from '../nextCopy'
import { PageActions } from '../PageActions'
import { PageFrames } from '../PageFrames'
import { ClassProgress } from './ClassProgress'
import type { PageSpot } from './findSpot'
import { GradingPanel } from './GradingPanel'
import { MathsGradingPanel } from './MathsGradingPanel'

/** Where the teacher goes over the mistakes of a copy and its score. */
export function GradeCopy() {
  const params = useParams()
  const id = Number(params.id)
  const studentId = Number(params.studentId)
  const navigate = useNavigate()
  const { data, error, reload } = useLoad(() => api.assignment(id), `${id}/${studentId}`)
  if (!data) return error ? <ErrorNote>{error}</ErrorNote> : <Loading />

  const copy = data.copies.find(c => c.studentId === studentId)
  if (!copy || copy.pageIds.length === 0) return <Empty title="Copie introuvable" action={<Link to={`/devoirs/${id}`} className={buttonClass()}><ArrowLeft size={20} aria-hidden />Retour au devoir</Link>}>Cet élève n'a pas de copie pour ce devoir. Elle a peut-être été supprimée.</Empty>

  const isWaiting = isToGrade(data.assignment.kind)
  const next = nextCopy(data.copies, studentId, isWaiting)
  const goOn = async () => {
    // Loaded again: other copies were checked, or approved, in the meantime. The assignment page shows what is left.
    const waiting = nextCopy(await api.assignment(id).then(d => d.copies, () => []), studentId, isWaiting)
    await navigate(waiting ? `/devoirs/${id}/copies/${waiting.studentId}/correction` : `/devoirs/${id}`)
  }
  return (
    <>
      <PageHead title={fullName(copy)} note={`${data.assignment.title}, correction`} back={{ to: `/devoirs/${id}`, label: 'Retour au devoir' }}>
        {next && <Link to={`/devoirs/${id}/copies/${next.studentId}/correction`} className={buttonClass()}><Extra>Copie suivante</Extra><ArrowRight size={20} aria-hidden /></Link>}
      </PageHead>
      <ClassProgress detail={data} />
      {/* Without one of its pages, the copy has another text: its grading starts anew. */}
      <CopyGrading key={`${studentId} ${copy.pageIds.join()}`} assignment={data.assignment} copy={copy} onApproved={goOn} onReopened={reload} onPageDeleted={reload} />
    </>
  )
}

function CopyGrading({ assignment, copy, onApproved, onReopened, onPageDeleted }: { assignment: Assignment; copy: Copy; onApproved: () => Promise<void>; onReopened: () => Promise<void>; onPageDeleted: () => Promise<void> }) {
  const navigate = useNavigate()
  const [page, setPage] = useState(0)
  const [target, setTarget] = useState<PageSpot>()
  /** Counts the changes of the frames: the copy is graded anew after each one. */
  const [cuts, setCuts] = useState(0)
  const pageId = copy.pageIds[page]
  const look = (next?: PageSpot) => {
    setTarget(next)
    if (next) setPage(Math.max(0, copy.pageIds.indexOf(next.pageId)))
  }
  const Panel = assignment.kind === 'Maths' ? MathsPanel : DictationPanel
  const back = `/devoirs/${assignment.id}`
  return (
    <div className="grid gap-3 lg:grid-cols-2 lg:gap-8">
      <PagePhoto pageId={pageId} label={`Copie de ${fullName(copy)}, page ${page + 1}`} spot={target?.pageId === pageId ? target.spot : undefined}
        pages={{ index: page, count: copy.pageIds.length, onTurn: setPage }} />
      <div className="min-w-0">
        {copy.copyId !== null && (
          <div className="mb-3">
            {/* A new photo has to be read before it is graded. */}
            <PageActions page={{ copyId: copy.copyId, name: fullName(copy), pageIds: copy.pageIds, index: page, isExample: assignment.isExample }}
              onReplaced={async () => { await navigate(`${back}/copies/${copy.studentId}?page=${page + 1}`, { replace: true }) }}
              onDeleted={async whole => { await (whole ? navigate(back, { replace: true }) : onPageDeleted()) }}>
              <Link to={`${back}/copies/${copy.studentId}?retour=correction`} className={barItemClass()}><BookOpenText size={20} aria-hidden />Revoir la lecture</Link>
              {assignment.kind === 'Maths' && <PageFrames pageId={pageId} onChanged={() => { look(); setCuts(n => n + 1) }} />}
            </PageActions>
          </div>
        )}
        <Panel key={cuts} assignmentId={assignment.id} studentId={copy.studentId} onLook={look} onApproved={onApproved} onReopened={onReopened} />
      </div>
    </div>
  )
}

interface PanelProps { assignmentId: number; studentId: number; onLook: (target?: PageSpot) => void; onApproved: () => Promise<void>; onReopened: () => Promise<void> }

function DictationPanel(props: PanelProps) {
  const { data, waiting, restart } = useProposal(api.grading, api.restartGrading, props)
  return data ? <GradingPanel {...props} proposed={data} onRestart={restart} /> : waiting
}

function MathsPanel(props: PanelProps) {
  const { data, waiting, restart } = useProposal(api.mathsGrading, api.restartMathsGrading, props)
  return data ? <MathsGradingPanel {...props} proposed={data} onRestart={restart} /> : waiting
}

type OfCopy<T> = (assignmentId: number, studentId: number) => Promise<T>

/** The grading proposed for a copy, prepared anew after each restart. `waiting` is what to show without it. */
function useProposal<T>(propose: OfCopy<T>, forget: OfCopy<void>, { assignmentId, studentId, onLook }: PanelProps) {
  const [restarts, setRestarts] = useState(0)
  const { data, error } = useLoad(() => propose(assignmentId, studentId), String(restarts))
  const restart = async () => {
    await forget(assignmentId, studentId)
    onLook()
    setRestarts(n => n + 1)
  }
  return { data, restart, waiting: error ? <ErrorNote>{error}</ErrorNote> : <Loading /> }
}
