import { Link } from 'react-router'
import type { DictationAverage, MistakeCount } from '../api'
import { formatDay, formatScore, formatShortDay } from '../format'
import { categories, shortLabel } from './categories'

const TOP = 20
const label = (a: DictationAverage) => `${a.title}, ${formatDay(a.givenOn)} : ${formatScore(a.average)} sur ${TOP}`

/** The class average of each dictation, the last one standing out. Each bar opens its dictation. */
export function Averages({ averages, height = 150 }: { averages: DictationAverage[]; height?: number }) {
  return (
    <div className="relative pt-6 pb-8">
      <div className="relative" style={{ height }}>
        {[0, 10, 20].map(tick => (
          <div key={tick} aria-hidden className="absolute inset-x-0 flex translate-y-1/2 items-center gap-2" style={{ bottom: `${tick / TOP * 100}%` }}>
            <span className="w-5 text-right text-xs text-pencil tabular-nums">{tick}</span><span className="h-px flex-1 bg-rule" />
          </div>
        ))}
        <ol className="absolute inset-y-0 right-0 left-7 flex justify-around">
          {averages.map((a, i) => (
            <li key={a.assignmentId} className="h-full flex-1">
              <Link to={`/devoirs/${a.assignmentId}`} aria-label={label(a)} title={label(a)} className="group relative flex h-full items-end justify-center">
                <Bar average={a.average} isLast={i === averages.length - 1} showsValue />
                <span aria-hidden className={`absolute top-full pt-2 text-xs whitespace-nowrap ${i === averages.length - 1 ? 'font-semibold' : 'text-pencil'}`}>{formatShortDay(a.givenOn)}</span>
              </Link>
            </li>
          ))}
        </ol>
      </div>
    </div>
  )
}

/** The same, small enough for a card: only the last average is written, the others are read aloud. */
export function AverageTrend({ averages, height = 92 }: { averages: DictationAverage[]; height?: number }) {
  return (
    <ol className="flex justify-around border-b border-rule pt-6" style={{ height }}>
      {averages.map((a, i) => (
        <li key={a.assignmentId} title={label(a)} className="flex h-full flex-1 items-end justify-center">
          <span className="sr-only">{label(a)}</span>
          <Bar average={a.average} isLast={i === averages.length - 1} showsValue={i === averages.length - 1} />
        </li>
      ))}
    </ol>
  )
}

function Bar({ average, isLast, showsValue }: { average: number; isLast: boolean; showsValue: boolean }) {
  return (
    <span aria-hidden style={{ height: `${average / TOP * 100}%` }}
      className={`relative w-[22px] rounded-t-[4px] group-hover:bg-ink group-focus-visible:bg-ink ${isLast ? 'bg-plot' : 'bg-plot-soft'}`}>
      {showsValue && <span className={`absolute bottom-full left-1/2 -translate-x-1/2 pb-1 text-sm tabular-nums ${isLast ? 'font-bold' : 'text-pencil'}`}>{formatScore(average)}</span>}
    </span>
  )
}

/** Mistakes by kind, the most frequent first. */
export function MistakeKinds({ mistakes }: { mistakes: MistakeCount[] }) {
  const most = Math.max(...mistakes.map(m => m.count))
  return (
    <ul className="grid gap-2.5">
      {mistakes.map(m => (
        <li key={m.category} className="grid grid-cols-[1.25rem_7rem_1fr] items-center gap-2">
          <b aria-hidden className="text-center text-sm text-[#9c1638]">{categories[m.category].letter}</b>
          <span title={categories[m.category].label}>{shortLabel(m.category)}</span>
          <span className="flex items-center gap-2">
            <span aria-hidden className="h-3.5 rounded-r-[4px] bg-plot" style={{ width: `${m.count / most * 82}%` }} />
            <span className="text-sm font-semibold tabular-nums">{m.count}</span>
          </span>
        </li>
      ))}
    </ul>
  )
}
