import type { ReactNode } from 'react'
import { Link } from 'react-router'
import { Button } from '../../components/ui'
import { linkClass } from './linkClass'
import { NotebookPage } from './NotebookPage'

/** Sends the person to their mailbox. */
export const MessageSent = ({ title, onBack, children }: { title: string; onBack: () => void; children: ReactNode }) => (
  <NotebookPage title={title}>
    <div role="status" className="grid gap-3">
      <p className="text-lg break-words">{children}</p>
      <p className="text-pencil">Rien reçu au bout de quelques minutes ? Regardez dans les indésirables, ou vérifiez l’adresse.</p>
    </div>
    <div className="mt-6 flex flex-wrap items-center gap-x-6 gap-y-2">
      <Button onClick={onBack}>Corriger l’adresse</Button>
      <Link to="/" className={linkClass}>Se connecter</Link>
    </div>
  </NotebookPage>
)
