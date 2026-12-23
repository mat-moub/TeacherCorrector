import { ArrowRight } from '@phosphor-icons/react'
import { mistakeCategories } from '../../api'
import type { GradedWord, Mistake } from '../../api'
import { Dock, Extra } from '../../components/ui'
import { categories } from '../../components/categories'
import { CheckField } from './CheckField'

/** What the teacher decides about one mistake: its kind, and whether it counts. It stays in sight of a word chosen far above. */
export function MistakeEditor({ word, mistake, locked, onChange }: { word: GradedWord; mistake: Mistake; locked: boolean; onChange: (mistake: Mistake) => void }) {
  return (
    <Dock label="Erreur choisie">
      <div className="flex items-center justify-between gap-3">
        <p className="flex min-w-0 flex-wrap items-center gap-x-2 font-school text-lg"><WrittenAndExpected word={word} /></p>
        {word.isWithinLength && <CheckField label={<span>Compter <Extra>cette erreur</Extra></span>} disabled={locked} checked={mistake.isCounted} onChange={isCounted => onChange({ ...mistake, isCounted })} />}
      </div>
      {!word.isWithinLength && <p className="text-sm text-pencil">Après la longueur demandée : ne compte pas.</p>}
      <fieldset disabled={locked} className="grid grid-cols-4 gap-1">
        <legend className="sr-only">Type d’erreur</legend>
        {mistakeCategories.map(c => {
          const { letter, label, short } = categories[c]
          const chosen = c === mistake.category
          return (
            <button key={c} type="button" aria-label={label} title={label} aria-pressed={chosen} onClick={() => { if (!chosen) onChange({ ...mistake, category: c }) }}
              className={`grid min-h-12 content-center justify-items-center rounded-md border text-xs leading-tight disabled:cursor-not-allowed ${chosen ? 'border-ink bg-ink text-white' : 'border-rule bg-paper enabled:hover:border-ink disabled:opacity-50'}`}>
              <b className="text-base leading-tight">{letter}</b>{short ?? label}
            </button>
          )
        })}
      </fieldset>
    </Dock>
  )
}

function WrittenAndExpected({ word: { written, expected } }: { word: GradedWord }) {
  if (written === null) return <>Oublié : <b>{expected}</b></>
  if (expected === null) return <><b>{written}</b> en trop</>
  return (
    <>
      <span className="sr-only">Écrit :</span><span className="underline decoration-margin decoration-2 underline-offset-4">{written}</span>
      <ArrowRight size={18} aria-hidden className="shrink-0 text-pencil" />
      <span className="sr-only">attendu :</span><b>{expected}</b>
    </>
  )
}
