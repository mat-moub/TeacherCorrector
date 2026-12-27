import { MagnifyingGlassMinus, MagnifyingGlassPlus } from '@phosphor-icons/react'
import { useCallback, useEffect, useRef, useState } from 'react'
import { pageUrl } from '../api'
import { PageTurner } from './PageTurner'
import type { Pages } from './PageTurner'
import type { Spot } from './spot'
import { IconButton } from './ui'

const zooms = [100, 150, 200, 300]
/** The closest one that shows the whole spot: three times for a word, with its neighbours in sight, less for a whole line. */
const zoomOn = ({ place }: Spot) => Math.max(0, zooms.findLastIndex(zoom => place.width * zoom <= 100))

const percent = (fraction: number) => `${fraction * 100}%`

/** The photo of the page, which stays in sight while the text scrolls. It comes closer to the given spot and highlights it. */
export function PagePhoto({ pageId, label, spot, pages }: { pageId: number; label: string; spot?: Spot; pages: Pages }) {
  // Once the teacher has chosen a zoom, moving to another word keeps it.
  const [chosenZoom, setChosenZoom] = useState<number>()
  const zoom = chosenZoom ?? (spot ? zoomOn(spot) : 0)
  const view = useRef<HTMLElement>(null)
  const mark = useRef<HTMLElement>(null)

  const centre = useCallback(() => {
    if (!view.current || !mark.current) return
    const { offsetLeft, offsetTop, offsetWidth, offsetHeight } = mark.current
    view.current.scrollTo({ left: offsetLeft + (offsetWidth - view.current.clientWidth) / 2, top: offsetTop + (offsetHeight - view.current.clientHeight) / 2 })
  }, [])
  useEffect(centre, [centre, spot, zoom])

  return (
    <div className="sticky top-0 z-[5] -mx-4 self-start bg-paper px-4 py-2 sm:mx-0 sm:px-0 lg:top-4">
      <div className="relative">
        <section ref={view} aria-label="Photo de la page" tabIndex={0} className="h-[36dvh] overflow-auto rounded-md border border-rule bg-blotter motion-safe:scroll-smooth lg:h-[80dvh]">
          <div className="relative" style={{ width: `${zooms[zoom]}%` }}>
            {/* Without its photo, the page has no height: the spot can only be found once it is loaded. */}
            <img key={pageId} src={pageUrl(pageId)} alt={label} className="w-full max-w-none" onLoad={centre} />
            {spot && (
              <mark ref={mark} aria-hidden className={`pointer-events-none absolute rounded-sm bg-marker/50 mix-blend-multiply outline-2 outline-offset-4 outline-ink ${spot.isExact ? '' : 'outline-dashed'}`}
                style={{ left: percent(spot.place.left), top: percent(spot.place.top), width: percent(spot.place.width), height: percent(spot.place.height) }} />
            )}
          </div>
        </section>
        {pages.count > 1 && <div className="absolute bottom-3 left-3 rounded-md border border-rule bg-paper typing:hidden"><PageTurner {...pages} /></div>}
        <div className="absolute right-3 bottom-3 flex rounded-md border border-rule bg-paper typing:hidden">
          <IconButton label="Réduire la photo" disabled={zoom === 0} onClick={() => setChosenZoom(zoom - 1)}><MagnifyingGlassMinus size={22} aria-hidden /></IconButton>
          <IconButton label="Agrandir la photo" disabled={zoom === zooms.length - 1} onClick={() => setChosenZoom(zoom + 1)}><MagnifyingGlassPlus size={22} aria-hidden /></IconButton>
        </div>
      </div>
    </div>
  )
}
