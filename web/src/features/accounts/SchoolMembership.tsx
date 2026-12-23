import { SignOut } from '@phosphor-icons/react'
import { useState } from 'react'
import { Link } from 'react-router'
import { api } from '../../api'
import type { MySchool, SchoolPreview } from '../../api'
import { FormDialog } from '../../components/dialogs'
import { Field } from '../../components/fields'
import { Button, ErrorNote } from '../../components/ui'
import { quote } from '../../format'
import { useLoad } from '../../useLoad'

/** The school of the person signed in. Its head sees their classes: the teacher alone joins it, and leaves it when they want. */
export function SchoolMembership() {
  const { data, error, reload } = useLoad(async () => ({ school: await api.mySchool() }))
  const [done, setDone] = useState('')
  const changed = async (message: string) => {
    await reload()
    setDone(message)
  }
  if (!data) return <ErrorNote>{error}</ErrorNote>
  const { school } = data
  return (
    <section aria-label="Mon école" className="mb-10 max-w-lg">
      <h2 className="mb-2 text-xl">Mon école</h2>
      {!school && <JoinSchool onJoined={name => changed(`Vous avez rejoint ${quote(name)}.`)} />}
      {school?.isHead && (
        <>
          <p>Vous dirigez <b>{school.name}</b> et voyez les classes de ses enseignants.</p>
          <p className="mt-2"><Link to="/enseignants" className="font-semibold underline underline-offset-4">Voir le code et les enseignants de l’école</Link></p>
        </>
      )}
      {school && !school.isHead && <LeaveSchool school={school} onLeft={() => changed(`Vous avez quitté ${quote(school.name)}.`)} />}
      {done && <output className="mt-3 block font-semibold text-done">{done}</output>}
      <ErrorNote>{error}</ErrorNote>
    </section>
  )
}

/** Shows who will see the classes before anything is shared. */
function JoinSchool({ onJoined }: { onJoined: (name: string) => Promise<void> }) {
  const [code, setCode] = useState('')
  const [found, setFound] = useState<SchoolPreview>()
  const [error, setError] = useState('')
  return (
    <>
      <p className="mb-4 text-pencil">Vous n’êtes dans aucune école : personne d’autre ne voit vos classes.</p>
      <form className="grid gap-4" onSubmit={async e => {
        e.preventDefault()
        setError('')
        try { setFound(await api.previewSchool(code)) } catch (problem) { setError((problem as Error).message) }
      }}>
        <Field label="Code de l’école" hint="Votre chef d’établissement vous le donne. Ce n’est pas obligatoire." autoComplete="off" autoCapitalize="characters" spellCheck={false}
          required maxLength={50} value={code} onChange={e => setCode(e.target.value)} />
        <ErrorNote>{error}</ErrorNote>
        <Button type="submit" className="justify-self-start">Rejoindre une école</Button>
      </form>
      {found && (
        <FormDialog title={`Rejoindre ${quote(found.name)} ?`} save="Rejoindre l’école" onClose={() => setFound(undefined)}
          onSave={async () => { await api.joinSchool(code); await onJoined(found.name) }}>
          <div>
            <p>Cette école est dirigée par <b>{found.headName}</b>. La direction pourra voir et modifier :</p>
            <ul className="mt-3 mb-4 grid list-disc gap-1 pl-5"><li>vos classes et vos élèves,</li><li>leurs copies et leurs notes.</li></ul>
            <p className="text-pencil">Vous pourrez quitter l’école quand vous voulez. Vos classes resteront à vous et la direction n’y aura plus accès.</p>
          </div>
        </FormDialog>
      )}
    </>
  )
}

function LeaveSchool({ school, onLeft }: { school: MySchool; onLeft: () => Promise<void> }) {
  const [leaving, setLeaving] = useState(false)
  return (
    <>
      <p><b>{school.name}</b>, dirigée par {school.headName}.</p>
      <p className="mt-1 mb-4 text-pencil">La direction peut voir et modifier vos classes, vos élèves, leurs copies et leurs notes.</p>
      <Button onClick={() => setLeaving(true)}><SignOut size={20} aria-hidden />Quitter l’école</Button>
      {leaving && (
        <FormDialog title={`Quitter ${quote(school.name)} ?`} save="Quitter l’école" saveIcon={SignOut} onClose={() => setLeaving(false)}
          onSave={async () => { await api.leaveSchool(); await onLeft() }}>
          <p className="text-pencil">Vos classes restent à vous et la direction n’y aura plus accès. Pour revenir, il vous faudra le code de l’école.</p>
        </FormDialog>
      )}
    </>
  )
}
