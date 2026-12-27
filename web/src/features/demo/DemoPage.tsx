import { Check, Eye, PencilSimple, Plus } from '@phosphor-icons/react'
import { useState } from 'react'
import { Link } from 'react-router'
import { api } from '../../api'
import type { AssignmentDetail } from '../../api'
import { Button, ErrorNote, Loading, PageHead } from '../../components/ui'
import { count } from '../../format'
import { useLoad, useRefresh } from '../../useLoad'
import { CopiesBeingRead, NextCopy } from '../guides/CopySteps'
import { Step } from '../guides/Step'
import { isToCheck, isToGrade } from '../nextCopy'
import { ReferenceTextField } from '../ReferenceTextField'
import { PhotoPile } from '../sending/PhotoPile'
import { useDemo } from './demoContext'

const STEPS = 3

/** The way through a trial: the dictated text, the photos, then the real screens of the application. */
export function DemoPage() {
  const demo = useDemo()!
  const { data, error, reload } = useLoad(() => api.assignment(demo.assignmentId))
  useRefresh(data ? isAwaitingReading(data) : false, reload)
  if (!data) return error ? <ErrorNote>{error}</ErrorNote> : <Loading />
  return <Steps detail={data} photosLeft={demo.photosLeft} onChanged={async () => { await Promise.all([reload(), demo.reload()]) }} />
}

const isAwaitingReading = ({ copies, isReadingPaused }: AssignmentDetail) => !isReadingPaused && copies.some(c => c.reading === 'Pending')

function Steps({ detail, photosLeft, onChanged }: { detail: AssignmentDetail; photosLeft: number; onChanged: () => Promise<void> }) {
  const [rewriting, setRewriting] = useState(false)
  const [adding, setAdding] = useState(false)
  // Photos not sent yet, or refused, keep the step open: they would be lost with it.
  const [pending, setPending] = useState(false)
  const { assignment: { id, received }, copies } = detail
  const isGraded = copies.some(c => c.score?.isApproved)
  const stepsDone = !detail.referenceText || rewriting ? 0 : received === 0 || adding || pending ? 1 : isGraded ? STEPS : 2
  const sent = async () => { await onChanged(); setAdding(false) }
  return (
    <>
      <PageHead title="Corriger une dictée" note={`Étape ${Math.min(stepsDone + 1, STEPS)} sur ${STEPS}`} />
      <ol className="border-t border-rule">
        <Step number={1} stepsDone={stepsDone} title="Donner le texte dicté" 
          summary={(
            <>
              <p className="line-clamp-2">{detail.referenceText}</p>
              {/* Going back would lose the photos not sent yet, and an approved score holds the text. */}
              {!pending && !isGraded && <Button className="mt-2" onClick={() => setRewriting(true)}><PencilSimple size={20} aria-hidden />Modifier le texte</Button>}
            </>
          )}
          about="Les copies seront comparées à ce texte. Vous pouvez l’écrire, le coller ou le photographier.">
          <DictatedText detail={detail} onSaved={async () => { await onChanged(); setRewriting(false) }} />
        </Step>
        <Step number={2} stepsDone={stepsDone} title="Photographier les copies"
          summary={(
            <div className="mt-1 flex flex-wrap items-center gap-x-4 gap-y-2">
              <p>{count(received, 'copie envoyée', 'copies envoyées')}</p>
              {photosLeft > 0 && <Button onClick={() => setAdding(true)}><Plus size={20} aria-hidden />Ajouter une copie</Button>}
            </div>
          )}
          about={`Une photo par copie, la feuille bien à plat. Il vous reste ${count(photosLeft, 'photo')}. Cachez le nom des élèves : ils sont numérotés ici.`}>
          <div className="mt-4"><PhotoPile detail={detail} onSent={sent} onPending={setPending} /></div>
        </Step>
        <Step number={3} stepsDone={stepsDone} title="Vérifier et corriger" summary={<p><Link to={`/devoirs/${id}`} className="font-semibold text-ink underline underline-offset-4">Revoir les copies</Link></p>}
          about="Les copies sont lues l’une après l’autre. Vous vérifiez les mots douteux, puis vous ajustez les erreurs et vous validez la note.">
          <CopyToDo detail={detail} />
        </Step>
      </ol>
      {stepsDone === STEPS && <AfterDemo />}
    </>
  )
}

/** The copy that waits for the teacher, one to check first. While they are all being read, the wait is shown as in the guide. */
function CopyToDo({ detail }: { detail: AssignmentDetail }) {
  const { assignment: { id, kind }, copies } = detail
  const toCheck = copies.find(isToCheck(kind))
  const next = toCheck ?? copies.find(isToGrade(kind))
  if (!next && isAwaitingReading(detail)) {
    // The only way to the copies in a trial: a reading too long is cancelled there.
    return (
      <>
        <CopiesBeingRead />
        <p className="mt-2"><Link to={`/devoirs/${id}`} className="inline-block py-2 font-semibold underline underline-offset-4">Voir les copies</Link></p>
      </>
    )
  }
  return toCheck || !next
    ? <NextCopy assignmentId={id} studentId={next?.studentId ?? null} icon={<Eye size={20} aria-hidden />} action="Vérifier une copie" />
    : <NextCopy assignmentId={id} studentId={next.studentId} suffix="/correction" icon={<PencilSimple size={20} aria-hidden />} action="Corriger une copie" />
}

function DictatedText({ detail: { assignment, referenceText, areStarsOptional }, onSaved }: { detail: AssignmentDetail; onSaved: () => Promise<void> }) {
  const [text, setText] = useState(referenceText)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const save = async () => {
    setBusy(true)
    setError('')
    try {
      const { title, kind, givenOn, maxScore, classroomId } = assignment
      await api.saveAssignment({ title, kind, givenOn, maxScore, classroomId, areStarsOptional, referenceText: text }, assignment.id)
      await onSaved()
    } catch (e) {
      setError((e as Error).message)
      setBusy(false)
    }
  }
  return (
    <div className="mt-4 grid gap-4">
      <ReferenceTextField value={text} onChange={setText} canDeduce={false} />
      <ErrorNote>{error}</ErrorNote>
      <p><Button tone="primary" busy={busy} disabled={!text.trim()} onClick={() => void save()}><Check size={20} aria-hidden />Utiliser ce texte</Button></p>
    </div>
  )
}

/** What someone convinced can do next. */
function AfterDemo() {
  const { data: options } = useLoad(api.accountOptions)
  return (
    <div className="mt-6 rounded-lg bg-blotter px-5 py-4">
      <p><b>Vous savez corriger une dictée.</b> <span className="text-pencil">Avec un compte, vous gardez vos classes, vos copies et les résultats de chaque élève.</span></p>
      <p className="mt-2">{options?.canSignUp
        ? 'Pour en ouvrir un, terminez l’essai, puis choisissez « Créer un compte » sur la page de connexion.'
        : options?.contact
          ? <>Pour en demander un, écrivez à <a href={`mailto:${options.contact}`} className="font-semibold break-words underline underline-offset-4">{options.contact}</a>.</>
          : 'Pour en demander un, adressez-vous à l’administrateur de TeacherCorrector.'}</p>
    </div>
  )
}
