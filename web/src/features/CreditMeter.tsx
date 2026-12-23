import { api } from '../api'
import { ErrorNote } from '../components/ui'
import { count, formatDay } from '../format'
import { useLoad } from '../useLoad'

/** The AI credits left this week to the person signed in. */
export function CreditMeter() {
  const { data, error } = useLoad(api.credits)
  if (!data) return <ErrorNote>{error}</ErrorNote>
  const { remaining, total, renewsOn } = data
  return (
    <section aria-label="Crédits IA" className="mb-10 max-w-lg">
      <h2 className="text-xl">Crédits IA de la semaine</h2>
      <p className="mt-1 font-semibold">{count(remaining, 'crédit restant', 'crédits restants')} sur {total}</p>
      <div aria-hidden className="mt-1.5 h-2 rounded-full bg-rule">
        <div className="h-full rounded-full bg-done" style={{ width: `${total ? Math.min(100, remaining / total * 100) : 0}%` }} />
      </div>
      <p className="mt-1.5 text-sm text-pencil">Nouveaux crédits le {formatDay(renewsOn)}.</p>
      {remaining === 0 && (
        <p className="mt-2 rounded-md bg-margin-soft px-4 py-3 text-[#9c1638]">
          Plus de crédit cette semaine : les copies envoyées attendent et les aides automatiques sont arrêtées. L’administrateur peut en attribuer d’autres.
        </p>
      )}
    </section>
  )
}
