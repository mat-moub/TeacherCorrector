import { ArrowRight, CheckCircle } from '@phosphor-icons/react'
import type { ReactNode } from 'react'
import { Link } from 'react-router'
import type { GuideName, Guides } from '../../api'
import { buttonClass } from '../../components/buttonClass'
import { AverageTrend } from '../../components/charts'
import { guides, progress, visibleGuides } from '../guides/guides'

/** The first days: each feature shows what it gives, and opens its guide. */
export function GuideCards({ all }: { all: Guides }) {
  return (
    <section className="mb-10">
      <h2 className="mb-4 text-2xl">Par quoi <span className="whitespace-nowrap">voulez-vous</span> commencer ?</h2>
      <ul className="grid gap-5 sm:grid-cols-2">
        {visibleGuides(all).map((name, i) => {
          const { stepsDone } = all[name]
          const { title, promise, path, steps } = guides[name]
          const isDone = stepsDone >= steps
          return (
            <li key={name} className="flex flex-col overflow-hidden rounded-lg border border-rule">
              <div aria-hidden className="relative grid min-h-32 bg-blotter">{previews[name]}<span className="absolute top-2 right-3 text-xs text-pencil">Exemple</span></div>
              <div className="flex flex-1 flex-col p-5 sm:p-6">
                <h3 className="text-xl">{title}</h3>
                <p className="mt-1.5 mb-5 flex-1 text-pencil">{promise}</p>
                <div className="flex flex-wrap items-center gap-x-4 gap-y-2">
                  <Link to={path} aria-label={`${action(stepsDone, isDone)} : ${title}`} className={buttonClass(i === 0 && !isDone ? 'primary' : 'plain')}>{action(stepsDone, isDone)}<ArrowRight size={20} aria-hidden /></Link>
                  <span className={`flex items-center gap-1.5 text-sm ${isDone ? 'font-semibold text-done' : 'text-pencil'}`}>
                    {isDone && <CheckCircle size={18} aria-hidden />}{stepsDone === 0 ? `${steps} étapes` : progress(name, stepsDone)}
                  </span>
                </div>
              </div>
            </li>
          )
        })}
      </ul>
    </section>
  )
}

const action = (stepsDone: number, isDone: boolean) => isDone ? 'Revoir' : stepsDone > 0 ? 'Continuer' : 'Commencer'

/** Once the work has started, a guide not finished takes a single line. */
export function UnfinishedGuides({ all }: { all: Guides }) {
  const unfinished = visibleGuides(all).filter(g => all[g].stepsDone < guides[g].steps)
  if (unfinished.length === 0) return null
  return (
    <ul className="mb-10 grid gap-2">
      {unfinished.map(g => (
        <li key={g} className="flex items-center gap-x-6 rounded-lg bg-blotter px-5 py-3">
          <p className="flex-1"><b>{guides[g].title}</b> <span className="text-pencil max-sm:block">{progress(g, all[g].stepsDone)}</span></p>
          <Link to={guides[g].path} aria-label={`Continuer : ${guides[g].title}`} className={buttonClass()}>Continuer</Link>
        </li>
      ))}
    </ul>
  )
}

const written: [string, string?][] = [['Le'], ['petit'], ['cha', 'O'], ['dort'], ['sur'], ['les'], ['coussin', 'A']]
const sample = [10.5, 11.6, 11.2, 12.8, 13.4, 14.6].map((average, i) => ({ assignmentId: i, title: 'Exemple', givenOn: '2026-09-01', average, copies: 1, received: 1 }))

const previews: Record<GuideName, ReactNode> = {
  dictation: (
    <div className="flex items-center justify-between gap-4 px-5 pt-7 pb-3 sm:px-6">
      <p className="flex flex-wrap items-start gap-x-1.5 gap-y-1 font-school text-lg">
        {written.map(([word, letter]) => letter
          ? <span key={word} className="grid justify-items-center rounded bg-margin-soft px-1"><span className="underline decoration-margin decoration-2 underline-offset-4">{word}</span><span className="font-sans text-sm font-bold text-alert">{letter}</span></span>
          : <span key={word}>{word}</span>)}
      </p>
      <p className="shrink-0 font-school text-2xl font-bold">15 / 20</p>
    </div>
  ),
  classroom: <div className="self-end px-10 pt-4"><AverageTrend averages={sample} height={112} /></div>,
}
