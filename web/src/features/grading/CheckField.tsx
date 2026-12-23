import type { ReactNode } from 'react'

export function CheckField({ label, checked, disabled, onChange }: { label: ReactNode; checked: boolean; disabled?: boolean; onChange: (checked: boolean) => void }) {
  return (
    <label className="flex min-h-11 items-center gap-3 font-semibold">
      <input type="checkbox" className="size-5 accent-ink" checked={checked} disabled={disabled} onChange={e => onChange(e.target.checked)} />{label}
    </label>
  )
}
