import { Check } from '@phosphor-icons/react'
import type { ReactNode } from 'react'

/** A step of a guide, its number in the margin of the notebook. `summary` stands for what was done, `children` for what is to be done now. */
export function Step({ number, stepsDone, title, summary, about, children }:
  { number: number; stepsDone: number; title: string; summary?: ReactNode; about: string; children?: ReactNode }) {
  const isDone = number <= stepsDone
  const isCurrent = number === stepsDone + 1
  const muted = isDone || isCurrent ? '' : 'text-pencil'
  return (
    <li aria-current={isCurrent ? 'step' : undefined} className="grid grid-cols-[2.25rem_1fr] sm:grid-cols-[4rem_1fr]">
      <div className="border-r-2 border-margin pt-5 pr-2.5 text-right sm:pr-5">
        {isDone
          ? <Check size={26} weight="bold" className="ml-auto text-done" aria-label="Fait" />
          : <b className={`font-school text-2xl leading-7 ${muted}`}>{number}</b>}
      </div>
      <div className={`min-w-0 border-b border-rule py-5 pl-4 sm:pl-7 ${isCurrent ? 'bg-blotter pr-4 sm:pr-7' : ''}`}>
        <h2 className={`text-xl leading-7 ${muted}`}>{title}</h2>
        {isDone ? summary && <div className="text-pencil">{summary}</div> : <p className={`mt-1 max-w-prose ${muted}`}>{about}</p>}
        {isCurrent && children}
      </div>
    </li>
  )
}
