import type { GuideName, Guides } from '../../api'

interface GuideCard { path: string; title: string; steps: number; promise: string }

export const guides: Record<GuideName, GuideCard> = {
  dictation: {
    path: '/parcours/dictee', title: 'Corriger une dictée', steps: 4,
    promise: 'Photographiez les copies. Les fautes sont repérées et la note est proposée ; c’est vous qui la validez.',
  },
  classroom: {
    path: '/parcours/classe', title: 'Suivre ma classe', steps: 3,
    promise: 'Ajoutez vos élèves, puis voyez la moyenne de chaque dictée, les erreurs fréquentes et les progrès de chacun.',
  },
}

/** Those the teacher did not hide. */
export const visibleGuides = (all: Guides) => (Object.keys(guides) as GuideName[]).filter(g => !all[g].isHidden)

export const progress = (guide: GuideName, stepsDone: number) =>
  stepsDone >= guides[guide].steps ? 'Parcours terminé' : `Étape ${stepsDone + 1} sur ${guides[guide].steps}`

/** What to do on the screen where the teacher is, as long as it belongs to the guide. `step` overrides the one they have reached: a screen can serve an earlier step. */
export function adviceFor(guide: GuideName, path: string, stepsDone: number): { step: number; text: string } | undefined {
  if (guide === 'classroom') {
    if (!/^\/classes\/\d+$/.test(path)) return undefined
    return stepsDone < 2
      ? { step: 2, text: 'Ajoutez les élèves en collant la liste de la classe.' }
      : { step: 3, text: 'Les moyennes et les erreurs fréquentes viennent des notes que vous validez.' }
  }
  if (path === '/envoi') return { step: 2, text: 'Une photo par page, la feuille bien à plat. Envoyez-les quand elles sont toutes prises.' }
  if (/^\/devoirs\/\d+\/copies\/\d+$/.test(path)) return { step: 3, text: 'Un mot est surligné : comparez-le à la photo, puis gardez-le ou corrigez-le.' }
  if (/^\/devoirs\/\d+\/copies\/\d+\/correction$/.test(path)) return { step: 4, text: 'Retirez les erreurs qui ne comptent pas, puis validez la note.' }
  if (!/^\/devoirs\/\d+$/.test(path)) return undefined
  if (stepsDone < 2) return { step: 2, text: 'Choisissez « Envoyer » pour photographier les copies.' }
  return stepsDone < 3 ? { step: 3, text: 'Choisissez une copie, puis « Vérifier ».' } : { step: 4, text: 'Choisissez une copie vérifiée, puis « Corriger ».' }
}
