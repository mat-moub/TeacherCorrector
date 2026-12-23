import { UserCheck } from '@phosphor-icons/react'
import { useState } from 'react'
import type { Copy, UnassignedCopy } from '../api'
import { Button, Extra, Working } from '../components/ui'
import { count } from '../format'
import { CancelReading } from './CancelReading'
import { ChooseStudent } from './ChooseStudent'
import { PageThumbs } from './PageThumbs'

/** The copies sent without a pupil: being read, or waiting for the teacher to say whose they are. */
export function UnassignedCopies({ unassigned, copies, paused, onView, onChanged }: {
  unassigned: UnassignedCopy[]; copies: Copy[]; paused: boolean; onView: (copy: UnassignedCopy, page: number) => void; onChanged: () => Promise<void>
}) {
  const [choosing, setChoosing] = useState<UnassignedCopy>()
  if (unassigned.length === 0) return null
  return (
    <section className="mb-8 rounded-lg bg-blotter p-5">
      <h2 className="text-xl">{count(unassigned.length, 'copie')} à attribuer</h2>
      <ul className="mt-2">
        {unassigned.map((copy, i) => (
          <li key={copy.copyId} className="flex min-h-16 flex-wrap items-center gap-x-4 gap-y-2 border-b border-rule py-2 last:border-b-0">
            <span className="min-w-44 flex-1"><Status copy={copy} paused={paused} /></span>
            <PageThumbs pageIds={copy.pageIds} owner={`de la copie à attribuer ${i + 1}`} onView={page => onView(copy, page)} />
            {copy.reading === 'Pending' && !paused && <CancelReading copyId={copy.copyId} owner={`de la copie à attribuer ${i + 1}`} onCancelled={onChanged} />}
            <Button aria-label={`Choisir l’élève de la copie à attribuer ${i + 1}`} onClick={() => setChoosing(copy)}><UserCheck size={20} aria-hidden /><span>Choisir <Extra>l’élève</Extra></span></Button>
          </li>
        ))}
      </ul>
      {choosing && (
        <ChooseStudent copyId={choosing.copyId} copies={copies} suggestedId={choosing.suggestedStudentId} onChosen={onChanged} onClose={() => setChoosing(undefined)}
          read={choosing.firstName ? { firstName: choosing.firstName, lastName: choosing.lastName ?? '' } : undefined} />
      )}
    </section>
  )
}

function Status({ copy, paused }: { copy: UnassignedCopy; paused: boolean }) {
  if (copy.firstName) return <>Nom lu : <b className="font-school text-lg">{copy.firstName} {copy.lastName}</b>{copy.suggestedStudentId === null && <span className="block text-sm text-pencil">Cet élève a peut-être déjà une copie pour ce devoir.</span>}</>
  if (copy.reading === 'Pending') return paused ? <span className="text-pencil">En attente de crédits</span> : <Working className="text-pencil">Recherche du nom…</Working>
  if (copy.reading === 'Failed') return <>Copie non lue<span className="block text-sm text-pencil">Choisissez l’élève : vous pourrez ensuite relancer la lecture.</span></>
  return <>Aucun nom reconnu</>
}
