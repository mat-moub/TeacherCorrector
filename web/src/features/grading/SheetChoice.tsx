import { ArrowsClockwise } from '@phosphor-icons/react'
import { useState } from 'react'
import { FormDialog } from '../../components/dialogs'

interface Props {
  sheets: string[]
  chosen: string | null
  /** Whether the copy tells its worksheet, or the teacher did. */
  isSure: boolean
  locked: boolean
  onChoose: (sheet: string) => void
}

/** The worksheet that a copy is graded with. Another one grades it anew. */
export function SheetChoice({ sheets, chosen, isSure, locked, onChoose }: Props) {
  /** The other worksheet asked for: the choices made with this one would be lost. */
  const [asked, setAsked] = useState<string>()
  return (
    <fieldset disabled={locked} className={`mb-4 ${isSure ? '' : '-mx-2 rounded bg-margin-soft p-2'}`}>
      <legend className="sr-only">Fiche de cette copie</legend>
      <div className="flex flex-wrap items-center gap-2">
        <span aria-hidden className="font-semibold">Fiche de cette copie</span>
        {sheets.map(sheet => {
          const isChosen = isSure && sheet === chosen
          return (
            <button key={sheet} type="button" aria-pressed={isChosen} onClick={() => { if (!isSure) onChoose(sheet); else if (!isChosen) setAsked(sheet) }}
              className={`min-h-11 min-w-11 rounded-md border px-3 font-semibold disabled:cursor-not-allowed ${isChosen ? 'border-ink bg-ink text-white' : 'border-rule bg-paper enabled:hover:border-ink disabled:opacity-50'}`}>
              {sheet}
            </button>
          )
        })}
      </div>
      {!isSure && <p className="mt-1 text-alert">Rien sur la copie ne dit quelle est sa fiche. Elle est corrigée ici avec la fiche {chosen} : confirmez-la, ou choisissez-en une autre.</p>}
      {asked && (
        <FormDialog title={`Corriger avec la fiche ${asked} ?`} save="Changer de fiche" saveIcon={ArrowsClockwise} onSave={async () => { onChoose(asked) }} onClose={() => setAsked(undefined)}>
          <p className="text-pencil">Les questions ne sont plus les mêmes : vos choix « juste » ou « faux » seront oubliés. Le point pour le soin est gardé.</p>
        </FormDialog>
      )}
    </fieldset>
  )
}
