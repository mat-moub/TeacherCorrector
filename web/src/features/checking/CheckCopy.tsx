import { useState } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router'
import { api } from '../../api'
import type { Copy } from '../../api'
import { buttonClass } from '../../components/buttonClass'
import { PagePhoto } from '../../components/PagePhoto'
import type { Spot } from '../../components/PagePhoto'
import { Button, Empty, ErrorNote, Loading, PageHead } from '../../components/ui'
import { fullName } from '../../format'
import { useLoad, useRefresh } from '../../useLoad'
import { ChooseStudent } from '../ChooseStudent'
import { isToCheck, nextCopy } from '../nextCopy'
import { PageText } from './PageText'

/** Where the teacher compares a copy with what was read on it, one page at a time. */
export function CheckCopy() {
  const params = useParams()
  const [search] = useSearchParams()
  const navigate = useNavigate()
  const id = Number(params.id)
  const studentId = Number(params.studentId)
  const { data, error, reload } = useLoad(() => api.assignment(id), String(id))
  const [choosing, setChoosing] = useState(false)
  if (!data) return error ? <ErrorNote>{error}</ErrorNote> : <Loading />

  const back = `/devoirs/${id}`
  const copy = data.copies.find(c => c.studentId === studentId)
  const page = Math.max(1, Number(search.get('page')) || 1)
  const pageId = copy?.pageIds[page - 1]
  const backLink = <Link to={back} className={buttonClass()}>Retour au devoir</Link>
  if (!copy || pageId === undefined) return <Empty title="Page introuvable" action={backLink}>Cette copie n'a pas cette page. Elle a peut-être été supprimée.</Empty>

  const goOn = async () => {
    if (page < copy.pageIds.length) return navigate(`?page=${page + 1}`)
    // Loaded again: other copies were read, or checked, in the meantime. The assignment page shows what is left.
    const copies = await api.assignment(id).then(d => d.copies, () => [])
    const next = nextCopy(copies, studentId, isToCheck)
    void reload()
    return navigate(next ? `${back}/copies/${next.studentId}` : back)
  }
  return (
    <>
      <PageHead title={fullName(copy)} note={`${data.assignment.title}${copy.pageIds.length > 1 ? `, page ${page} sur ${copy.pageIds.length}` : ''}`}>
        {page > 1 && <Link to={`?page=${page - 1}`} className={buttonClass()}>Page précédente</Link>}
        {page < copy.pageIds.length && <Link to={`?page=${page + 1}`} className={buttonClass()}>Page suivante</Link>}
        {!copy.score?.isApproved && <Button onClick={() => setChoosing(true)}>Changer d’élève</Button>}
        {backLink}
      </PageHead>
      {choosing && copy.copyId !== null && (
        <ChooseStudent copyId={copy.copyId} copies={data.copies} onClose={() => setChoosing(false)}
          onChosen={async chosen => { await reload(); await navigate(`${back}/copies/${chosen}?page=${page}`, { replace: true }) }} />
      )}
      {copy.score?.isApproved && <p className="mb-4 rounded-md bg-blotter px-4 py-3">La note de cette copie est validée. Pour changer le texte, <Link className="font-semibold underline" to={`${back}/copies/${studentId}/correction`}>rouvrez d’abord la note</Link>.</p>}
      <CheckPage key={pageId} pageId={pageId} copy={copy} onApproved={async () => { await goOn() }} />
    </>
  )
}

function CheckPage({ pageId, copy, onApproved }: { pageId: number; copy: Copy; onApproved: () => Promise<void> }) {
  const { data, error, reload } = useLoad(() => api.reading(pageId), String(pageId))
  const [spot, setSpot] = useState<Spot>()
  useRefresh(data?.status === 'Pending', reload)
  return (
    <div className="grid gap-6 lg:grid-cols-2 lg:gap-8">
      <PagePhoto pageId={pageId} label={`Copie de ${fullName(copy)}`} spot={spot} />
      <div className="min-w-0">
        <ErrorNote>{error}</ErrorNote>
        {!data && !error && <Loading />}
        {data?.status === 'Pending' && <p className="text-pencil">Cette page n'est pas encore lue. Le texte apparaîtra ici.</p>}
        {data?.status === 'Failed' && <p>Cette page n'a pas pu être lue. Relancez la lecture depuis la page du devoir.</p>}
        {(data?.status === 'Done' || data?.status === 'Checked') && <PageText pageId={pageId} read={data.lines} onLook={setSpot} onApproved={onApproved} />}
      </div>
    </div>
  )
}
