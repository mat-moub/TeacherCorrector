import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { api, kindLabels } from '../../api'
import { buttonClass } from '../../components/buttonClass'
import { Select } from '../../components/fields'
import { Empty, ErrorNote, Loading, PageHead } from '../../components/ui'
import { useLoad } from '../../useLoad'
import { PhotoPile } from './PhotoPile'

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
        : <PhotoPile key={selected} detail={detail.data} onSent={detail.reload} onPending={setLocked} />)}
    </>
  )
}
