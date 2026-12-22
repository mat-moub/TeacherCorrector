import { pageUrl } from '../api'

/** The pages of a copy, small; each opens its photo. */
export function PageThumbs({ pageIds, owner, onView }: { pageIds: number[]; owner: string; onView: (page: number) => void }) {
  return (
    <span className="flex gap-2">
      {pageIds.map((page, i) => (
        <button key={page} type="button" aria-label={`Voir la page ${i + 1} ${owner}`} onClick={() => onView(i)}
          className="h-14 w-11 overflow-hidden rounded-sm border border-rule hover:border-ink">
          <img src={pageUrl(page)} alt="" loading="lazy" className="size-full object-cover" />
        </button>
      ))}
    </span>
  )
}
