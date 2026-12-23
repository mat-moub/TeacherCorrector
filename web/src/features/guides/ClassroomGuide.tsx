import { ArrowRight, Plus, UserPlus } from '@phosphor-icons/react'
import { useState } from 'react'
import { Link } from 'react-router'
import { buttonClass } from '../../components/buttonClass'
import { Button } from '../../components/ui'
import { count } from '../../format'
import { ClassroomForm } from '../ClassroomForm'
import { AddStudents } from '../classroom/AddStudents'
import { GuidePage } from './GuidePage'
import type { GuideSteps } from './GuidePage'
import { guides as cards } from './guides'
import { Step } from './Step'

export const ClassroomGuide = () => (
  <GuidePage guide="classroom" title="Suivre ma classe">{steps => <Steps {...steps} />}</GuidePage>
)

function Steps({ guides: { classroom: { stepsDone, followed } }, reload }: GuideSteps) {
  const [open, setOpen] = useState<'class' | 'students'>()
  const close = () => setOpen(undefined)
  return (
    <>
      <ol className="border-t border-rule">
        <Step number={1} stepsDone={stepsDone} title="Créer la classe" summary={<p>{followed?.name}</p>} about="Son nom et son niveau suffisent.">
          <Button tone="primary" className="mt-4" onClick={() => setOpen('class')}><Plus size={20} aria-hidden />Créer ma classe</Button>
        </Step>
        <Step number={2} stepsDone={stepsDone} title="Ajouter les élèves" summary={followed && <p>{count(followed.students, 'élève')}</p>}
          about="Collez la liste de la classe : tous les élèves sont ajoutés en une fois. Vous pouvez aussi attendre : ils s’ajoutent d’eux-mêmes avec leur première copie.">
          <Button tone="primary" className="mt-4" onClick={() => setOpen('students')}><UserPlus size={20} aria-hidden />Ajouter les élèves</Button>
        </Step>
        <Step number={3} stepsDone={stepsDone} title="Lire le tableau de bord" summary={<p>Il se complète à chaque note validée.</p>}
          about="La moyenne de chaque dictée, les erreurs fréquentes et les notes de chaque élève. Il lui faut une première dictée corrigée.">
          <div className="mt-4 flex flex-wrap gap-3">
            <Link to={cards.dictation.path} className={buttonClass('primary')}>Corriger une dictée<ArrowRight size={20} aria-hidden /></Link>
            {followed && <Link to={`/classes/${followed.id}`} className={buttonClass()}>Voir la classe</Link>}
          </div>
        </Step>
      </ol>
      {stepsDone === 3 && followed && <p className="mt-6"><Link to={`/classes/${followed.id}`} className={buttonClass('primary')}>Ouvrir le tableau de bord<ArrowRight size={20} aria-hidden /></Link></p>}
      {open === 'class' && <ClassroomForm isHead={false} onSaved={reload} onClose={close} />}
      {open === 'students' && followed && <AddStudents classroomId={followed.id} onSaved={reload} onClose={close} />}
    </>
  )
}
