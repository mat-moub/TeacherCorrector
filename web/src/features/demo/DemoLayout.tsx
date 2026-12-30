import { Trash } from '@phosphor-icons/react'
import { useMemo, useState } from 'react'
import { Link, Outlet } from 'react-router'
import { api } from '../../api'
import { ConfirmDialog } from '../../components/dialogs'
import { Button, ErrorNote, Extra, Loading } from '../../components/ui'
import { usePageWidth } from '../../components/usePageWidth'
import { formatTime } from '../../format'
import { useLoad } from '../../useLoad'
import { DemoContext } from './demoContext'

/** Around the screens of a trial: how long it lasts and how to erase it, instead of the navigation of the teachers. */
export function DemoLayout({ onEnded }: { onEnded: () => void }) {
  const { data, error, reload } = useLoad(api.demo)
  const width = usePageWidth()
  const [ending, setEnding] = useState(false)
  const demo = useMemo(() => data && { ...data, reload }, [data, reload])
  if (!demo) return <main className="p-8">{error ? <ErrorNote>{error}</ErrorNote> : <Loading />}</main>
  return (
    <DemoContext value={demo}>
      <div className="no-nav min-h-dvh">
        <a href="#contenu" className="sr-only focus:not-sr-only focus:fixed focus:top-2 focus:left-2 focus:z-20 focus:bg-paper focus:p-3">Aller au contenu</a>
        <header className="border-b-2 border-margin typing:hidden">
          <div className={`mx-auto flex items-center justify-between gap-3 px-4 py-2 sm:px-8 lg:px-12 ${width}`}>
            <p className="leading-tight"><Link to="/demo" className="inline-block py-1 font-school font-bold underline underline-offset-4">Essai sans compte</Link> <span className="inline-block text-sm text-pencil">effacé vers {formatTime(demo.endsAtUtc)}</span></p>
            <Button onClick={() => setEnding(true)}><Trash size={20} aria-hidden /><span>Terminer <Extra>et effacer</Extra></span></Button>
          </div>
        </header>
        <main id="contenu" className={`mx-auto w-full px-4 pt-4 pb-16 sm:px-8 sm:pt-8 lg:px-12 ${width}`}><Outlet /></main>
      </div>
      {ending && (
        <ConfirmDialog title="Terminer l’essai ?" confirm="Tout effacer" onClose={() => setEnding(false)} onConfirm={async () => { await api.endDemo(); onEnded() }}>
          Les photos, les textes et les notes de cet essai seront effacés tout de suite. Vous devrez attendre un peu avant d’en commencer un autre.
        </ConfirmDialog>
      )}
    </DemoContext>
  )
}
