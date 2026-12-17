import type { ButtonHTMLAttributes, ReactNode } from 'react'
import { buttonClass } from './buttonClass'
import type { Tone } from './buttonClass'

export function Button({ tone = 'plain', className = '', ...props }: ButtonHTMLAttributes<HTMLButtonElement> & { tone?: Tone }) {
  return <button type="button" {...props} className={`${buttonClass(tone)} ${className}`} />
}

/** A square button holding only an icon; its label is read aloud and shown on hover. */
export function IconButton({ label, className = '', ...props }: ButtonHTMLAttributes<HTMLButtonElement> & { label: string }) {
  return <button type="button" aria-label={label} title={label} {...props}
    className={`grid size-11 shrink-0 place-items-center rounded-md text-pencil hover:bg-blotter hover:text-ink ${className}`} />
}

export const ErrorNote = ({ children }: { children?: ReactNode }) =>
  children ? <p role="alert" className="rounded-md bg-margin-soft px-4 py-3 text-[#9c1638]">{children}</p> : null

export const Loading = () => <output className="block py-10 text-pencil">Chargement…</output>

export function Empty({ title, children, action }: { title: string; children: ReactNode; action?: ReactNode }) {
  return (
    <div className="rounded-lg bg-blotter px-6 py-10">
      <h2 className="text-xl">{title}</h2>
      <p className="mt-2 mb-5 max-w-prose text-pencil">{children}</p>
      {action}
    </div>
  )
}

export function PageHead({ title, note, children }: { title: string; note?: ReactNode; children?: ReactNode }) {
  return (
    <header className="mb-8 flex flex-wrap items-end justify-between gap-x-8 gap-y-4">
      <div>
        <h1 className="text-3xl leading-tight sm:text-4xl">{title}</h1>
        {note && <p className="mt-1 text-pencil">{note}</p>}
      </div>
      {children && <div className="flex flex-wrap gap-2">{children}</div>}
    </header>
  )
}

/** How many copies have arrived, as a bar and in words. */
export function Received({ received, students }: { received: number; students: number }) {
  const complete = students > 0 && received === students
  return (
    <div className="w-full max-w-56">
      <p className={`text-sm font-semibold ${complete ? 'text-done' : ''}`}>
        {complete ? 'Toutes les copies sont reçues' : `${received} ${received < 2 ? 'copie reçue' : 'copies reçues'} sur ${students}`}
      </p>
      <div aria-hidden className="mt-1.5 h-2 rounded-full bg-rule">
        <div className="h-full rounded-full bg-done" style={{ width: `${students ? Math.min(100, received / students * 100) : 0}%` }} />
      </div>
    </div>
  )
}
