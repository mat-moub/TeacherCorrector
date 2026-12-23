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
  const { data, error } = useLoad(async () => {
    const [assignments, school] = await Promise.all([api.assignments(), api.mySchool()])
    return { assignments: assignments.filter(a => !a.isExample), school }
  })
  const selected = Number(params.get('devoir')) || 0
  const detail = useLoad(() => selected ? api.assignment(selected) : Promise.resolve(undefined), String(selected))
  const [locked, setLocked] = useState(false)

  if (!data) return error ? <ErrorNote>{error}</ErrorNote> : <Loading />
  const { assignments, school } = data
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
      {/* Nobody but the teacher has decided to use the application yet. */}
      {!school && (
        <p className="mb-8 max-w-prose rounded-lg bg-blotter px-5 py-4">
          <b>Avant d’envoyer de vraies copies,</b> informez votre chef d’établissement. Dans une école publique, c’est la direction académique qui autorise l’application. <Link to="/donnees" className="underline underline-offset-4">Ce que deviennent les données</Link>
        </p>
      )}
      <ErrorNote>{detail.error}</ErrorNote>
      {selected > 0 && !detail.data && !detail.error && <Loading />}
      {detail.data && <PhotoPile key={selected} detail={detail.data} onSent={detail.reload} onPending={setLocked} />}
    </>
  )
}
