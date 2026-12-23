import type { GradedWord } from '../../api'
import { inSightClass, useInSight } from '../../components/useInSight'
import { categories } from '../../components/categories'

interface Props {
  words: GradedWord[]
  selected?: number
  onSelect: (position: number) => void
}

/** The copy as the pupil wrote it, with the letter of each mistake under it, as on paper. */
export function GradedText({ words, selected, onSelect }: Props) {
  // A word has no other identity than its place, which never changes in a grading.
  const placed = words.map((word, position) => ({ word, position }))
  return (
    <p className="flex flex-wrap items-start gap-x-1.5 gap-y-2 font-school text-lg">
      {placed.map(({ word, position }) => word.mistake
        ? <MistakeButton key={position} word={word} selected={position === selected} onSelect={() => onSelect(position)} />
        : <span key={position} className={`py-1 ${word.isWithinLength ? '' : 'text-pencil'}`}>{word.written}</span>)}
    </p>
  )
}

function MistakeButton({ word, selected, onSelect }: { word: GradedWord; selected: boolean; onSelect: () => void }) {
  const ref = useInSight(selected)
  const { written, expected, mistake } = word
  const category = mistake?.category ? categories[mistake.category] : undefined
  const counted = mistake?.isCounted && word.isWithinLength
  const label = [
    written ? `« ${written} »` : 'rien d’écrit', expected ? `au lieu de « ${expected} »` : 'en trop',
    category?.label ?? 'type à préciser', counted ? 'compte' : 'ne compte pas',
  ].join(', ')
  return (
    <button ref={ref} type="button" aria-label={label} aria-pressed={selected} onClick={onSelect}
      className={`grid min-h-11 min-w-8 justify-items-center rounded px-1 py-1 ${inSightClass} ${counted ? 'bg-margin-soft' : 'bg-blotter text-pencil'} ${selected ? 'ring-2 ring-ink' : ''}`}>
      <span className={written ? `underline underline-offset-4 ${counted ? 'decoration-margin decoration-2' : 'decoration-dotted'}` : ''}>{written ?? `[${expected}]`}</span>
      <span aria-hidden className={`font-sans text-sm font-bold ${counted ? 'text-[#9c1638]' : ''}`}>{category?.letter ?? '?'}</span>
    </button>
  )
}
