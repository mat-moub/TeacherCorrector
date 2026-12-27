import { ArrowLeft, UserSwitch } from '@phosphor-icons/react'
import { useState } from 'react'
import type { ReactNode } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router'
import { api } from '../../api'
import type { Copy } from '../../api'
import { buttonClass } from '../../components/buttonClass'
import { PagePhoto } from '../../components/PagePhoto'
import type { Pages } from '../../components/PageTurner'
import type { Spot } from '../../components/spot'
import { Button, Empty, ErrorNote, Extra, Loading, PageHead, Working } from '../../components/ui'
import { fullName } from '../../format'
import { useLoad, useRefresh } from '../../useLoad'
import { ChooseStudent } from '../ChooseStudent'
import { useDemo } from '../demo/demoContext'
import { isToCheck, nextCopy } from '../nextCopy'
import { PageActions } from '../PageActions'
import { PageFrames } from '../PageFrames'
import { PageText } from './PageText'

/** Where the teacher compares a copy with what was read on it, one page at a time. */
export function CheckCopy() {
  const params = useParams()
  const [search, setSearch] = useSearchParams()
  const navigate = useNavigate()
  const demo = useDemo()
  const id = Number(params.id)
  const studentId = Number(params.studentId)
  const { data, error, reload } = useLoad(() => api.assignment(id), String(id))
  const [choosing, setChoosing] = useState(false)
  /** Counts the changes of the frames: each one gives the page another text. */
  const [cuts, setCuts] = useState(0)
  if (!data) return error ? <ErrorNote>{error}</ErrorNote> : <Loading />

  const back = `/devoirs/${id}`
  const grading = `${back}/copies/${studentId}/correction`
  const isFromGrading = search.get('retour') === 'correction'
  const isMaths = data.assignment.kind === 'Maths'
  const copy = data.copies.find(c => c.studentId === studentId)
  const page = Math.max(1, Number(search.get('page')) || 1)
  const pageId = copy?.pageIds[page - 1]
  if (!copy || pageId === undefined) return <Empty title="Page introuvable" action={<Link to={back} className={buttonClass()}><ArrowLeft size={20} aria-hidden />Retour au devoir</Link>}>Cette copie n'a pas cette page. Elle a peut-être été supprimée.</Empty>

  const turnTo = (next: number) => setSearch(current => { current.set('page', String(next)); return current })
  const deleted = async (isWholeCopy: boolean) => {
    if (isWholeCopy) return navigate(back, { replace: true })
    // First, so that the last page is not looked for once it is gone.
    if (page === copy.pageIds.length) turnTo(page - 1)
    await reload()
  }
  const goOn = async () => {
    if (page < copy.pageIds.length) return turnTo(page + 1)
    if (isFromGrading || isMaths) return navigate(grading)
    // Loaded again: other copies were read, or checked, in the meantime. The assignment page shows what is left.
    const copies = await api.assignment(id).then(d => d.copies, () => [])
    const next = nextCopy(copies, studentId, isToCheck(data.assignment.kind))
    void reload()
    return navigate(next ? `${back}/copies/${next.studentId}` : back)
  }
  return (
    <>
      <PageHead title={fullName(copy)} note={data.assignment.title} back={isFromGrading ? { to: grading, label: 'Retour à la correction' } : { to: back, label: 'Retour au devoir' }}>
        {!demo && !copy.score?.isApproved && <Button onClick={() => setChoosing(true)}><UserSwitch size={20} aria-hidden /><Extra>Changer d’élève</Extra></Button>}
      </PageHead>
      {choosing && copy.copyId !== null && (
        <ChooseStudent copyId={copy.copyId} copies={data.copies} onClose={() => setChoosing(false)}
          onChosen={async chosen => { await reload(); await navigate(`${back}/copies/${chosen}?page=${page}`, { replace: true }) }} />
      )}
      {copy.score?.isApproved && <p className="mb-4 rounded-md bg-blotter px-4 py-3">La note de cette copie est validée. Pour changer le texte, <Link className="font-semibold underline" to={grading}>rouvrez d’abord la note</Link>.</p>}
      <CheckPage key={`${pageId} ${cuts}`} pageId={pageId} copy={copy} canLeaveDoubts={isMaths} onApproved={async () => { await goOn() }}
        actions={copy.copyId !== null && <PageActions page={{ copyId: copy.copyId, name: fullName(copy), pageIds: copy.pageIds, index: page - 1, isExample: data.assignment.isExample }} onReplaced={reload} onDeleted={async whole => { await deleted(whole) }}>
          {isMaths && <PageFrames pageId={pageId} onChanged={async () => { setCuts(n => n + 1); await reload() }} />}
        </PageActions>}
        pages={{ index: page - 1, count: copy.pageIds.length, onTurn: index => turnTo(index + 1) }} />
    </>
  )
}

function CheckPage({ pageId, copy, canLeaveDoubts, pages, actions, onApproved }: { pageId: number; copy: Copy; canLeaveDoubts: boolean; pages: Pages; actions: ReactNode; onApproved: () => Promise<void> }) {
  const { data, error, reload } = useLoad(() => api.reading(pageId), String(pageId))
  const [spot, setSpot] = useState<Spot>()
  useRefresh(data?.status === 'Pending', reload)
  return (
    <div className="grid gap-2 lg:grid-cols-2 lg:gap-8">
      <PagePhoto pageId={pageId} label={`Copie de ${fullName(copy)}`} spot={spot} pages={pages} />
      <div className="min-w-0">
        <div className="mb-3">{actions}</div>
        <ErrorNote>{error}</ErrorNote>
        {!data && !error && <Loading />}
        {data?.status === 'Pending' && <p className="text-pencil"><Working>Cette page n'est pas encore lue. Le texte apparaîtra ici.</Working></p>}
        {data?.status === 'Failed' && <p>Cette page n'a pas pu être lue. Relancez la lecture depuis la page du devoir.</p>}
        {(data?.status === 'Done' || data?.status === 'Checked') && <PageText pageId={pageId} read={data.lines} original={data.original} canLeaveDoubts={canLeaveDoubts} onLook={setSpot} onApproved={onApproved} />}
      </div>
    </div>
  )
}
