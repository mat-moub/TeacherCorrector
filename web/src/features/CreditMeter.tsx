import { api } from '../api'
import type { Credits } from '../api'
import { ErrorNote } from '../components/ui'
import { count, formatDay, formatWeekday } from '../format'
import { useLoad } from '../useLoad'

/** The AI credits left this week to the person signed in. */
export function CreditMeter() {
  const { data, error } = useLoad(api.credits)
  if (!data) return <ErrorNote>{error}</ErrorNote>
  const { remaining, total, renewsOn, inSchool } = data
  return (
    <section aria-label="Crédits IA" className="mb-10 max-w-lg">
      <h2 className="text-xl">Crédits IA de la semaine</h2>
      <p className="mt-1 font-semibold">{count(remaining, 'crédit restant', 'crédits restants')} sur {total}</p>
      <Bar credits={data} className="mt-1.5" />
      <p className="mt-1.5 text-sm text-pencil">Nouveaux crédits le {formatDay(renewsOn)}.{inSchool !== null && ` Rattaché à une école, vous en auriez ${inSchool} par semaine.`}</p>
      {remaining === 0 && <NoCredit />}
    </section>
  )
}

/** The same in one line, below the work of the day. */
export function CreditLine() {
  const { data, error } = useLoad(api.credits)
  if (!data) return <ErrorNote>{error}</ErrorNote>
  const { remaining, total, renewsOn } = data
  return (
    <section aria-label="Crédits IA" className="border-t border-rule pt-5 text-sm">
      <div className="flex flex-wrap items-center gap-x-5 gap-y-2">
        <p><b>{count(remaining, 'crédit IA', 'crédits IA')}</b> <span className="text-pencil">sur {total} cette semaine</span></p>
        <Bar credits={data} className="w-40" />
        <p className="text-pencil">Nouveaux crédits {formatWeekday(renewsOn).toLowerCase()}</p>
      </div>
      {remaining === 0 && <NoCredit />}
    </section>
  )
}

const Bar = ({ credits: { remaining, total }, className }: { credits: Credits; className: string }) => (
  <div aria-hidden className={`h-2 rounded-full bg-rule ${className}`}>
    <div className="h-full rounded-full bg-done" style={{ width: `${total ? Math.min(100, remaining / total * 100) : 0}%` }} />
  </div>
)

const NoCredit = () => (
  <p className="mt-2 rounded-md bg-margin-soft px-4 py-3 text-[#9c1638]">
    Plus de crédit cette semaine : les copies envoyées attendent et les aides automatiques sont arrêtées. L’administrateur peut en attribuer d’autres.
  </p>
)
