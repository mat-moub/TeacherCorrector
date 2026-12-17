import { MagnifyingGlassMinus, MagnifyingGlassPlus } from '@phosphor-icons/react'
import { useState } from 'react'
import { pageUrl } from '../api'
import { IconButton } from './ui'

const zooms = [100, 150, 200, 300]

/** The photo of the page, which stays in sight while the text scrolls. */
export function PagePhoto({ pageId, label }: { pageId: number; label: string }) {
  const [zoom, setZoom] = useState(0)
  return (
    <div className="sticky top-0 z-[5] -mx-4 self-start bg-paper px-4 py-2 sm:mx-0 sm:px-0 lg:top-4">
      <div className="relative">
        <section aria-label="Photo de la page" tabIndex={0} className="h-[36dvh] overflow-auto rounded-md border border-rule bg-blotter lg:h-[80dvh]">
          <img src={pageUrl(pageId)} alt={label} className="max-w-none" style={{ width: `${zooms[zoom]}%` }} />
        </section>
        <div className="absolute right-3 bottom-3 flex rounded-md border border-rule bg-paper">
          <IconButton label="Réduire la photo" disabled={zoom === 0} onClick={() => setZoom(z => z - 1)}><MagnifyingGlassMinus size={22} aria-hidden /></IconButton>
          <IconButton label="Agrandir la photo" disabled={zoom === zooms.length - 1} onClick={() => setZoom(z => z + 1)}><MagnifyingGlassPlus size={22} aria-hidden /></IconButton>
        </div>
      </div>
    </div>
  )
}
