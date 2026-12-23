import { Link, useLocation } from 'react-router'
import { api } from '../../api'
import type { GuideName } from '../../api'
import { useLoad, useRefresh } from '../../useLoad'
import { followGuide, useActiveGuide } from './activeGuide'
import { adviceFor, guides } from './guides'

/** Goes with the teacher on the real screens while they follow a guide. */
export function GuideStrip() {
  const guide = useActiveGuide()
  const { pathname } = useLocation()
  return guide && adviceFor(guide, pathname, 0) ? <Strip guide={guide} path={pathname} /> : null
}

function Strip({ guide, path }: { guide: GuideName; path: string }) {
  const { data, reload } = useLoad(api.guides, path)
  // The steps are done on the screen below, which does not tell when.
  useRefresh(true, reload)
  if (!data) return null
  const { path: guidePath, steps } = guides[guide]
  const isDone = data[guide].stepsDone >= steps
  const { step, text } = adviceFor(guide, path, data[guide].stepsDone)!
  return (
    <aside aria-label="Parcours en cours" className="-mx-4 -mt-4 mb-3 flex items-center gap-3 bg-ink px-4 py-1 text-sm text-white typing:hidden sm:mx-0 sm:mt-0 sm:mb-5 sm:rounded-lg">
      <p className="flex-1 py-1">
        <Link to={guidePath} className="font-bold underline underline-offset-4 outline-white">{isDone ? 'Parcours terminé' : `Étape ${step} sur ${steps}`}</Link>{'. '}
        {isDone ? 'Vous pouvez continuer sans lui.' : text}
      </p>
      <button type="button" onClick={() => followGuide(null)} className="min-h-11 shrink-0 font-semibold underline underline-offset-4 outline-white">{isDone ? 'Fermer' : 'Quitter'}</button>
    </aside>
  )
}
