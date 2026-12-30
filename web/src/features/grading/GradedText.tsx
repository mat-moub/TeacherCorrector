import { Eye } from '@phosphor-icons/react'
import type { GradedWord } from '../../api'
import { uncertainClass } from '../../components/uncertainClass'
import { inSightClass, useInSight } from '../../components/useInSight'
import { categories } from '../../components/categories'

interface Props {
  words: GradedWord[]
  selected?: number
  /** The words read with a doubt can be corrected: they are offered even without a mistake. */
  canReread: boolean
  onSelect: (position: number) => void
}

/** The copy as the pupil wrote it, with the letter of each mistake under it, as on paper. */
export function GradedText({ words, selected, canReread, onSelect }: Props) {
  // A word has no other identity than its place, which only changes when the reading is corrected.
  const placed = words.map((word, position) => ({ word, position }))
  return (
    <p className="flex flex-wrap items-start gap-x-1.5 gap-y-2 font-school text-lg 2xl:text-xl">
      {placed.map(({ word, position }) => word.mistake || (canReread && word.reading?.isUncertain)
        ? <WordButton key={position} word={word} selected={position === selected} onSelect={() => onSelect(position)} />
        : <span key={position} className={`py-1 ${word.isWithinLength ? '' : 'text-pencil'}`}>{word.written}</span>)}
    </p>
  )
}

/** A mistake with its letter, or a right word that was read with a doubt. */
function WordButton({ word, selected, onSelect }: { word: GradedWord; selected: boolean; onSelect: () => void }) {
  const ref = useInSight(selected)
  const { written, expected, mistake, reading } = word
  const category = mistake?.category ? categories[mistake.category] : undefined
  const counted = mistake?.isCounted && word.isWithinLength
  const label = [
    written ? `« ${written} »` : 'rien d’écrit',
    ...(mistake ? [expected ? `au lieu de « ${expected} »` : 'en trop', category?.label ?? 'type à préciser', counted ? 'compte' : 'ne compte pas'] : []),
    ...(reading?.isUncertain ? ['lecture incertaine'] : []),
  ].join(', ')
  const { background, underline } = !mistake
    ? { background: 'hover:bg-blotter', underline: uncertainClass }
    : counted
      ? { background: 'bg-margin-soft', underline: 'underline underline-offset-4 decoration-margin decoration-2' }
      : { background: 'bg-blotter text-pencil', underline: 'underline underline-offset-4 decoration-dotted' }
  return (
    <button ref={ref} type="button" aria-label={label} aria-pressed={selected} onClick={onSelect}
      className={`grid min-h-11 min-w-8 justify-items-center rounded px-1 py-1 ${inSightClass} ${background} ${selected ? 'ring-2 ring-ink' : ''}`}>
      <span className={written ? underline : ''}>{written ?? `[${expected}]`}</span>
      <span aria-hidden className={`flex min-h-5 items-center gap-1 font-sans text-sm font-bold ${counted ? 'text-alert' : ''}`}>
        {mistake && (category?.letter ?? '?')}{reading?.isUncertain && <Eye size={16} className="text-pencil" />}
      </span>
    </button>
  )
}
