import { useId } from 'react'
import type { ComponentProps, ReactNode } from 'react'

const control = 'w-full min-h-11 rounded-md border border-pencil/60 bg-paper px-3 py-2 text-ink placeholder:text-pencil focus:border-ink disabled:bg-blotter disabled:text-pencil'

function Labelled({ label, hint, children }: { label: string; hint?: string; children: (ids: { id: string; hintId?: string }) => ReactNode }) {
  const id = useId()
  return (
    <div className="grid gap-1.5">
      <label htmlFor={id} className="font-semibold">{label}</label>
      {children({ id, hintId: hint ? `${id}-hint` : undefined })}
      {hint && <p id={`${id}-hint`} className="text-sm text-pencil">{hint}</p>}
    </div>
  )
}
type FieldProps = { label: string; hint?: string }
export const Field = ({ label, hint, ...props }: FieldProps & ComponentProps<'input'>) =>
  <Labelled label={label} hint={hint}>{({ id, hintId }) => <input id={id} aria-describedby={hintId} className={control} {...props} />}</Labelled>
export const TextArea = ({ label, hint, ...props }: FieldProps & ComponentProps<'textarea'>) =>
  <Labelled label={label} hint={hint}>{({ id, hintId }) => <textarea id={id} aria-describedby={hintId} rows={6} className={control} {...props} />}</Labelled>
export const Select = ({ label, hint, ...props }: FieldProps & ComponentProps<'select'>) =>
  <Labelled label={label} hint={hint}>{({ id, hintId }) => <select id={id} aria-describedby={hintId} className={control} {...props} />}</Labelled>
