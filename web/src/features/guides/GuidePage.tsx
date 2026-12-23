import { useEffect, useState } from 'react'
import type { ReactNode } from 'react'
import { useNavigate } from 'react-router'
import { api } from '../../api'
import type { GuideName, Guides } from '../../api'
import { ErrorNote, Loading, PageHead } from '../../components/ui'
import { useLoad, useRefresh } from '../../useLoad'
import { followGuide } from './activeGuide'
import { guides, progress } from './guides'

export interface GuideSteps { guides: Guides; reload: () => Promise<void>; run: (action: () => Promise<void>) => Promise<void> }

/** The guide of a feature: one real step at a time, on the teacher's own work. */
export function GuidePage({ guide, title, children }: { guide: GuideName; title: string; children: (steps: GuideSteps) => ReactNode }) {
  const navigate = useNavigate()
  const { data, error, reload } = useLoad(api.guides)
  const [problem, setProblem] = useState('')
  useEffect(() => followGuide(guide), [guide])
  useRefresh(data?.dictation.followed?.isReading ?? false, reload)
  if (!data) return error ? <ErrorNote>{error}</ErrorNote> : <Loading />

  const run = async (action: () => Promise<void>) => {
    setProblem('')
    try { await action() } catch (e) { setProblem((e as Error).message) }
  }
  const hide = () => run(async () => {
    await api.hideGuide(guide)
    followGuide(null)
    await navigate('/')
  })
  return (
    <>
      <PageHead title={title} note={progress(guide, data[guide].stepsDone)} back={{ to: '/', label: 'Retour à l’accueil' }} />
      <ErrorNote>{problem || error}</ErrorNote>
      {children({ guides: data, reload, run })}
      {data[guide].stepsDone < guides[guide].steps && !data[guide].isHidden && (
        <p className="mt-5"><button type="button" onClick={hide} className="min-h-11 text-pencil underline underline-offset-4 hover:text-ink">Masquer ce parcours</button></p>
      )}
    </>
  )
}
