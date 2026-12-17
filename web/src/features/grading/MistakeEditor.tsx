import { mistakeCategories } from '../../api'
import type { GradedWord, Mistake, MistakeCategory } from '../../api'
import { Select } from '../../components/fields'
import { categories } from './categories'
import { CheckField } from './CheckField'

/** What the teacher decides about one mistake: its kind, and whether it counts. It stays in sight of a word chosen far above. */
export function MistakeEditor({ word, mistake, locked, onChange }: { word: GradedWord; mistake: Mistake; locked: boolean; onChange: (mistake: Mistake) => void }) {
  return (
    <section aria-label="Erreur choisie" className="sticky bottom-20 z-[5] mt-4 grid gap-2 rounded-lg border border-ink bg-blotter p-3 lg:bottom-4">
      <p className="font-school text-lg">
        {word.written ? <>Écrit : <b>{word.written}</b></> : 'Rien d’écrit'}
        {word.expected ? <>, attendu : <b>{word.expected}</b></> : ', mot en trop'}
      </p>
      <Select label="Type d’erreur" disabled={locked} value={mistake.category ?? ''} onChange={e => onChange({ ...mistake, category: e.target.value as MistakeCategory })}>
        {!mistake.category && <option value="" disabled>À préciser</option>}
        {mistakeCategories.map(c => <option key={c} value={c}>{categories[c].letter}, {categories[c].label}</option>)}
      </Select>
      {word.isWithinLength
        ? <CheckField label="Compter cette erreur" disabled={locked} checked={mistake.isCounted} onChange={isCounted => onChange({ ...mistake, isCounted })} />
        : <p className="text-pencil">Cette erreur est après la longueur demandée : elle ne compte pas.</p>}
    </section>
  )
}
