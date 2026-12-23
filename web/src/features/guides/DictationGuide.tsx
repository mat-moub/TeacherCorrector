import { ArrowRight, Camera, Eye, PencilSimple, Plus } from '@phosphor-icons/react'
import { useState } from 'react'
import type { ReactNode } from 'react'
import { Link } from 'react-router'
import { api } from '../../api'
import type { FollowedDictation } from '../../api'
import { buttonClass } from '../../components/buttonClass'
import { Button, ErrorNote, Loading, Working } from '../../components/ui'
import { count } from '../../format'
import { useLoad } from '../../useLoad'
import { AssignmentForm } from '../AssignmentForm'
import { ClassroomForm } from '../ClassroomForm'
import { GuidePage } from './GuidePage'
import type { GuideSteps } from './GuidePage'
import { Step } from './Step'

export const DictationGuide = () => (
  <GuidePage guide="dictation" title="Corriger une première dictée">{steps => <Steps {...steps} />}</GuidePage>
)

function Steps({ guides: { dictation: { stepsDone, followed } }, reload, run }: GuideSteps) {
  const tryExample = <TryExample onTry={() => run(async () => { await api.createExample(); await reload() })} />
  const dropExample = () => run(async () => { await api.deleteExample(); await reload() })
  return (
    <>
      <ol className="border-t border-rule">
        <Step number={1} stepsDone={stepsDone} title="Préparer la dictée"
          summary={followed && <p>{followed.title}, {followed.classroomName}{followed.textWords > 0 ? `, texte de ${count(followed.textWords, 'mot')}` : ', texte à ajouter'}</p>}
          about="Donnez-lui un titre et écrivez le texte dicté : les copies seront comparées à ce texte.">
          <PrepareDictation onSaved={reload} />
          {tryExample}
        </Step>
        <Step number={2} stepsDone={stepsDone} title="Photographier les copies"
          about="Une photo par page, la feuille bien à plat. L’élève est retrouvé grâce au nom écrit sur sa copie, et ajouté à la classe s’il n’y est pas encore.">
          {followed && <p className="mt-4"><Link to={`/envoi?devoir=${followed.assignmentId}`} className={buttonClass('primary')}><Camera size={20} aria-hidden />Photographier les copies</Link></p>}
          {tryExample}
        </Step>
        <Step number={3} stepsDone={stepsDone} title="Vérifier ce qui a été lu" about="Les mots douteux sont surlignés. Vous les comparez à la photo, l’un après l’autre.">
          {followed?.isReading
            ? <p role="status" className="mt-4 font-semibold"><Working>Les copies sont en cours de lecture…</Working></p>
            : followed && <NextCopy followed={followed} icon={<Eye size={20} aria-hidden />} action="Vérifier une copie" />}
        </Step>
        <Step number={4} stepsDone={stepsDone} title="Valider la note"
          about="Chaque erreur porte sa lettre : accord, orthographe, homophone… Vous retirez celles qui ne comptent pas, puis vous validez.">
          {followed && <NextCopy followed={followed} suffix="/correction" icon={<PencilSimple size={20} aria-hidden />} action="Corriger une copie" />}
        </Step>
      </ol>
      {followed?.isExample && (
        <div className="mt-6 flex flex-wrap items-center gap-x-6 gap-y-3 rounded-lg bg-blotter px-5 py-4">
          <p className="min-w-56 flex-1">{stepsDone === 4
            ? <><b>Vous savez corriger une dictée.</b> <span className="text-pencil">L’exemple ne sert plus : place à vos copies.</span></>
            : <><b>Vous travaillez sur l’exemple.</b> <span className="text-pencil">Il disparaît quand vous le voulez, avec ses trois élèves inventés.</span></>}</p>
          <Button tone={stepsDone === 4 ? 'primary' : 'plain'} onClick={dropExample}>{stepsDone === 4 ? <>Passer à mes copies<ArrowRight size={20} aria-hidden /></> : 'Supprimer l’exemple'}</Button>
        </div>
      )}
      {stepsDone === 4 && followed && !followed.isExample && <p className="mt-6 text-lg">Votre première dictée est corrigée. <Link to="/" className="font-semibold underline underline-offset-4">Retour à l’accueil</Link></p>}
    </>
  )
}

/** A dictation is given to a class: without one, it comes first. */
function PrepareDictation({ onSaved }: { onSaved: () => Promise<void> }) {
  const { data: classrooms, error, reload } = useLoad(async () => {
    const [all, session] = await Promise.all([api.classrooms(), api.session()])
    return all.filter(c => !c.isExample && c.teacherId === session?.id)
  })
  const [open, setOpen] = useState(false)
  if (!classrooms) return error ? <ErrorNote>{error}</ErrorNote> : <Loading />
  const needsClass = classrooms.length === 0
  return (
    <div className="mt-4">
      {needsClass && <p className="mb-3 max-w-prose">Il faut d’abord une classe. Son nom suffit : les élèves s’ajouteront avec leurs copies.</p>}
      <Button tone="primary" onClick={() => setOpen(true)}><Plus size={20} aria-hidden />{needsClass ? 'Créer ma classe' : 'Préparer la dictée'}</Button>
      {open && (needsClass
        ? <ClassroomForm isHead={false} onSaved={reload} onClose={() => setOpen(false)} />
        : <AssignmentForm classrooms={classrooms} onSaved={onSaved} onClose={() => setOpen(false)} />)}
    </div>
  )
}

function NextCopy({ followed: { assignmentId, studentId }, suffix = '', icon, action }: { followed: FollowedDictation; suffix?: string; icon: ReactNode; action: string }) {
  return (
    <p className="mt-4">
      {studentId === null
        ? <Link to={`/devoirs/${assignmentId}`} className={buttonClass('primary')}>Voir les copies<ArrowRight size={20} aria-hidden /></Link>
        : <Link to={`/devoirs/${assignmentId}/copies/${studentId}${suffix}`} className={buttonClass('primary')}>{icon}{action}</Link>}
    </p>
  )
}

function TryExample({ onTry }: { onTry: () => Promise<void> }) {
  const [busy, setBusy] = useState(false)
  return (
    <div className="mt-5 flex flex-wrap items-center gap-x-6 gap-y-3 border-t border-rule pt-4">
      <p className="min-w-56 flex-1"><b>Pas de copies sous la main ?</b> <span className="text-pencil">Essayez avec trois copies d’exemple. Les élèves sont inventés et aucun crédit n’est dépensé.</span></p>
      <Button busy={busy} onClick={async () => { setBusy(true); await onTry(); setBusy(false) }}>Utiliser l’exemple</Button>
    </div>
  )
}
