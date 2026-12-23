import { Link, useSearchParams } from 'react-router'
import { api } from '../../api'
import { ErrorNote, Loading } from '../../components/ui'
import { useLoad } from '../../useLoad'
import { linkClass } from '../accounts/linkClass'
import { NotebookPage } from '../accounts/NotebookPage'
import { PageForm } from '../accounts/PageForm'
import { overParam } from './demoOver'

/** Opens a trial, for someone without an account. Also where they arrive once it is over. */
export function DemoStart({ onStarted }: { onStarted: () => Promise<void> }) {
  const { data: options, error } = useLoad(api.accountOptions)
  const [params] = useSearchParams()
  return (
    <NotebookPage title="Essayer sans compte" intro="Corrigez une dictée avec vos copies, tout de suite.">
      {params.has(overParam) && <output className="mb-5 block rounded-md bg-done-soft px-4 py-3 text-done"><b>Votre essai est terminé.</b> Ses photos et ses notes ne sont pas gardées.</output>}
      {!options && (error ? <ErrorNote>{error}</ErrorNote> : <Loading />)}
      {options && !options.canTryDemo && <p>L’essai sans compte n’est pas ouvert pour l’instant.</p>}
      {options?.canTryDemo && (
        <>
          <ul className="mb-6 grid list-disc gap-1 pl-5">
            <li>Vous donnez le texte dicté et vous photographiez trois copies au plus.</li>
            <li>Vous vérifiez ce qui a été lu, puis vous validez la note.</li>
            <li>Tout est effacé au bout de deux heures environ, ou dès que vous le demandez.</li>
          </ul>
          <p className="mb-6 rounded-md bg-blotter px-4 py-3"><b>Cachez le nom des élèves</b> avant de photographier : l’essai n’en a pas besoin. Les photos sont lues par des services de Microsoft Azure.</p>
          <PageForm action="Commencer l’essai" onSubmit={async () => { await api.startDemo(); await onStarted() }}>{null}</PageForm>
          <p className="mt-3"><Link to="/donnees" className={linkClass}>Ce que deviennent les données</Link></p>
        </>
      )}
      <p className="mt-4 border-t border-rule pt-3">Vous avez un compte ? <Link to="/" className={linkClass}>Se connecter</Link></p>
    </NotebookPage>
  )
}
