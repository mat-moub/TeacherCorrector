import { ArrowCounterClockwise, FrameCorners, Plus, Trash } from '@phosphor-icons/react'
import { useState } from 'react'
import { api, pageUrl } from '../api'
import type { PageZone } from '../api'
import { barItemClass } from '../components/buttonClass'
import { Dialog, FormDialog } from '../components/dialogs'
import { Field, Select } from '../components/fields'
import { placeStyle } from '../components/spot'
import { Button, ErrorNote, Loading } from '../components/ui'
import { count } from '../format'
import { useLoad } from '../useLoad'
import { MovableFrame } from './MovableFrame'
import { areSame, countToRead, draftsOf, frameRoles, freshDraft, roleOf, zonesOf } from './zones'
import type { Draft, FrameRole } from './zones'

const looks: Record<FrameRole, { frame: string; label: string }> = {
  Answers: { frame: 'outline-ink', label: 'bg-ink text-white' },
  BlankSheet: { frame: 'outline-plot outline-dashed', label: 'bg-plot text-white' },
  Around: { frame: 'outline-pencil outline-dashed bg-paper/60', label: 'bg-pencil text-white' },
}
const titleOf = (zone: PageZone) => roleOf(zone) === 'Answers' && zone.exercise ? `Exercice ${zone.exercise}` : frameRoles[roleOf(zone)]

/** The action, in the bar of a page of maths, that shows how the page was cut and lets the teacher change it. */
export function PageFrames({ pageId, onChanged }: { pageId: number; onChanged: () => Promise<void> | void }) {
  const [open, setOpen] = useState(false)
  return (
    <>
      <button type="button" className={barItemClass()} onClick={() => setOpen(true)}><FrameCorners size={20} aria-hidden />Cadres</button>
      {open && <Frames pageId={pageId} onChanged={onChanged} onClose={() => setOpen(false)} />}
    </>
  )
}

const title = 'Cadres de la page'

function Frames({ pageId, onChanged, onClose }: { pageId: number; onChanged: () => Promise<void> | void; onClose: () => void }) {
  const { data, error } = useLoad(() => api.reading(pageId), String(pageId))
  if (data?.zones) return <FramesForm pageId={pageId} zones={data.zones} found={data.foundZones} onChanged={onChanged} onClose={onClose} />
  return (
    <Dialog title={title} onClose={onClose}>
      {error ? <ErrorNote>{error}</ErrorNote> : data ? <p>Cette page n’est pas encore lue : ses cadres apparaîtront ici.</p> : <Loading />}
    </Dialog>
  )
}

interface FormProps {
  pageId: number
  zones: PageZone[]
  /** Those found by the application, when they were kept. */
  found: PageZone[] | null
  onChanged: () => Promise<void> | void
  onClose: () => void
}

function FramesForm({ pageId, zones: saved, found, onChanged, onClose }: FormProps) {
  const [zones, setZones] = useState(() => draftsOf(saved))
  const [selected, setSelected] = useState<number>()
  const zone = zones.find(z => z.id === selected)
  const change = (edit: Partial<PageZone>) => setZones(all => all.map(z => z.id === selected ? { ...z, ...edit } : z))
  const replaceAll = (next: Draft[]) => { setZones(next); setSelected(undefined) }
  const add = () => {
    const fresh = freshDraft(zones)
    setZones([...zones, fresh])
    setSelected(fresh.id)
  }
  const toRead = countToRead(saved, zones)
  return (
    <FormDialog wide title={title} save={toRead > 0 ? 'Relire' : 'Enregistrer'} ready={!areSame(saved, zones)} onClose={onClose}
      onSave={async () => { await api.changeZones(pageId, zonesOf(zones)); await onChanged() }}>
      <div className="grid gap-4 lg:grid-cols-2 lg:gap-6">
        <div className="relative mx-auto w-fit self-start overflow-hidden rounded-sm border border-rule">
          <img src={pageUrl(pageId)} alt="Page et ses cadres" draggable={false} className="block max-h-[42dvh] max-w-full select-none lg:max-h-[65dvh]" />
          <MovableFrame area={zone?.place} onChange={place => change({ place })} className={`outline-3 ${zone ? looks[roleOf(zone)].frame : ''}`}>
            {zones.map((z, i) => z.id !== selected && (
              <button key={z.id} type="button" aria-label={`Choisir le cadre ${i + 1} : ${titleOf(z)}`} onClick={() => setSelected(z.id)}
                className={`absolute outline-2 hover:bg-marker/30 ${looks[roleOf(z)].frame}`} style={placeStyle(z.place)}>
                <span className={`absolute top-0 left-0 max-w-full truncate px-1 text-xs font-semibold ${looks[roleOf(z)].label}`}>{titleOf(z)}</span>
              </button>
            ))}
          </MovableFrame>
        </div>
        <div className="grid content-start gap-4">
          {zone
            ? (
              <div className="grid gap-3 rounded-md bg-blotter p-4">
                <Select label="Ce cadre contient" value={roleOf(zone)} onChange={e => change({ kind: e.target.value as FrameRole })}>
                  {Object.entries(frameRoles).map(([role, label]) => <option key={role} value={role}>{label}</option>)}
                </Select>
                {roleOf(zone) === 'Answers' && (
                  <Field label="Numéro de l’exercice" hint="S’il y en a un seul dans le cadre : l’élève peut l’avoir oublié." inputMode="numeric" pattern="[0-9]{1,2}" maxLength={2} value={zone.exercise ?? ''}
                    onChange={e => change({ exercise: e.target.value || null })} />
                )}
                <Button tone="danger" className="justify-self-start" onClick={() => replaceAll(zones.filter(z => z.id !== selected))}><Trash size={20} aria-hidden />Supprimer ce cadre</Button>
              </div>
            )
            : <p className="text-pencil">Seul ce qui est dans un cadre « Réponses » est corrigé. Touchez un cadre pour le déplacer, l’agrandir ou changer ce qu’il contient.</p>}
          <div className="flex flex-wrap gap-2">
            <Button onClick={add}><Plus size={20} aria-hidden />Ajouter un cadre</Button>
            {found && !areSame(found, zones) && <Button onClick={() => replaceAll(draftsOf(found))}><ArrowCounterClockwise size={20} aria-hidden />Revenir aux cadres trouvés</Button>}
          </div>
          <p aria-live="polite" className="text-sm text-pencil">
            {toRead > 0 && `${count(toRead, 'cadre')} à relire, avec vos crédits IA : le texte lu y remplacera vos corrections. `}
            {!areSame(saved, zones) && 'La correction de cette copie sera proposée à nouveau.'}
          </p>
        </div>
      </div>
    </FormDialog>
  )
}
