import type { MistakeCategory } from '../api'

/** The letters teachers write under a mistake. `short` replaces a label too long for a small button. */
export const categories: Record<MistakeCategory, { letter: string; label: string; short?: string }> = {
  Homophone: { letter: 'H', label: 'Homophone' },
  Spelling: { letter: 'O', label: 'Orthographe' },
  Agreement: { letter: 'A', label: 'Accord' },
  Conjugation: { letter: 'C', label: 'Conjugaison' },
  Capital: { letter: 'M', label: 'Majuscule' },
  Punctuation: { letter: 'P', label: 'Ponctuation' },
  Participle: { letter: 'I', label: 'Infinitif ou participe passé', short: 'Infinitif' },
  Missing: { letter: 'N', label: 'Néant (mot oublié)', short: 'Oubli' },
}

export const shortLabel = (category: MistakeCategory) => categories[category].short ?? categories[category].label
