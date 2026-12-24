import { ArrowLeft, CircleNotch } from '@phosphor-icons/react'
import type { ComponentProps, MouseEvent, ReactNode } from 'react'
import { Link } from 'react-router'
import { buttonClass, iconButtonClass } from './buttonClass'
import type { Tone } from './buttonClass'

/** `busy`: its action is running. A spinner takes the place of the icon, and it cannot be pressed again. */
export function Button({ tone = 'plain', busy = false, className = '', disabled, children, ...props }: ComponentProps<'button'> & { tone?: Tone; busy?: boolean }) {
  return (
    <button type="button" {...props} disabled={disabled || busy} aria-busy={busy || undefined}
      className={`${buttonClass(tone)} ${busy ? '[&>svg:not([data-spinner])]:hidden' : ''} ${className}`}>
      {busy && <Spinner />}{children}
    </button>
  )
}

/** A square button holding only an icon; its label is read aloud and shown on hover. */
export function IconButton({ label, className = '', ...props }: ComponentProps<'button'> & { label: string }) {
  return <button type="button" aria-label={label} title={label} {...props}
    className={`${iconButtonClass} ${className}`} />
}

/** An icon over one short word, for the tools at the bottom of the screen; the label says the whole action. */
export function ToolButton({ label, icon, children, className = '', ...props }: ComponentProps<'button'> & { label: string; icon: ReactNode }) {
  return (
    <button type="button" aria-label={label} title={label} {...props}
      className={`grid min-h-12 min-w-11 shrink-0 content-center justify-items-center gap-0.5 rounded-md px-0.5 text-[0.6875rem] font-semibold sm:min-w-13 sm:text-xs text-pencil hover:bg-paper hover:text-ink disabled:cursor-not-allowed disabled:opacity-40 ${className}`}>
      {icon}{children}
    </button>
  )
}

/** Words that a phone has no room for: they are read aloud there, and shown on wider screens. */
export const Extra = ({ children }: { children: ReactNode }) => <span className="max-sm:sr-only">{children}</span>

/** A tap on a tool leaves the focus in the field: otherwise the keyboard goes away first, the tool moves, and the tap is lost. */
const keepFocus = (e: MouseEvent) => { if ((e.target as Element).closest('button')) e.preventDefault() }

/** The tools for what is selected, always at the same place: under the thumb on a phone, below the text on a computer. */
export function Dock({ label, children }: { label: string; children: ReactNode }) {
  return (
    // oxlint-disable-next-line jsx-a11y/no-noninteractive-element-interactions -- nothing to do here from the keyboard
    <section aria-label={label} onMouseDown={keepFocus} className="sticky bottom-(--nav-height) typing:bottom-0 z-[5] -mx-4 mt-4 grid gap-2 border-t border-ink bg-blotter px-4 py-2.5 sm:bottom-[calc(var(--nav-height)+1rem)] sm:mx-0 sm:rounded-lg sm:border sm:px-3">
      {children}
    </section>
  )
}

export const ErrorNote = ({ children }: { children?: ReactNode }) =>
  children ? <p role="alert" className="rounded-md bg-margin-soft px-4 py-3 text-alert">{children}</p> : null

/** Turns while something is running. Says nothing: the words beside it do. */
export const Spinner = ({ size = 20 }: { size?: number }) => <CircleNotch data-spinner size={size} weight="bold" aria-hidden className="shrink-0 animate-spin" />

/** Says what is running, with a spinner. */
export const Working = ({ children, className = '' }: { children: ReactNode; className?: string }) => (
  <span className={`flex items-center gap-2 ${className}`}><Spinner />{children}</span>
)

/** How far a task of several steps is; the step under way pulses. Says nothing: the words beside it do. */
export function ProgressBar({ done, total, className = 'bg-rule', fill = 'bg-ink' }: { done: number; total: number; className?: string; fill?: string }) {
  const share = (steps: number) => `${total ? Math.min(100, steps / total * 100) : 0}%`
  return (
    <div aria-hidden className={`relative h-2 overflow-hidden rounded-full ${className}`}>
      {done < total && <div className={`absolute inset-y-0 left-0 animate-pulse rounded-full opacity-40 ${fill}`} style={{ width: share(done + 1) }} />}
      <div className={`relative h-full rounded-full transition-[width] duration-500 ${fill}`} style={{ width: share(done) }} />
    </div>
  )
}

export const Loading = () => <output className="block py-10 text-pencil"><Working>Chargement…</Working></output>

export function Empty({ title, children, action }: { title: string; children: ReactNode; action?: ReactNode }) {
  return (
    <div className="rounded-lg bg-blotter px-6 py-10">
      <h2 className="text-xl">{title}</h2>
      <p className="mt-2 mb-5 max-w-prose text-pencil">{children}</p>
      {action}
    </div>
  )
}

/** The title of a screen and its actions. With `back`, a work screen: everything stays on one line to leave room for the copy. */
export function PageHead({ title, note, back, children }: { title: string; note?: ReactNode; back?: { to: string; label: string }; children?: ReactNode }) {
  return (
    <header className={`flex justify-between gap-x-4 gap-y-3 sm:mb-8 sm:gap-x-8 ${back ? 'mb-2 items-center' : 'mb-6 flex-wrap items-end'}`}>
      <div className="flex min-w-0 items-center gap-1">
        {back && <Link to={back.to} aria-label={back.label} title={back.label} className={`${iconButtonClass} -ml-3`}><ArrowLeft size={24} aria-hidden /></Link>}
        <div className="min-w-0">
          <h1 className={`leading-tight break-words sm:text-4xl ${back ? 'text-xl' : 'text-3xl'}`}>{title}</h1>
          {note && <p className="text-pencil max-sm:text-sm sm:mt-1">{note}</p>}
        </div>
      </div>
      {children && <div className={`flex gap-2 ${back ? 'shrink-0' : 'flex-wrap'}`}>{children}</div>}
    </header>
  )
}

/** What is done out of a whole, when nothing is running. Says nothing: the words above it do. */
export const ShareBar = ({ done, total }: { done: number; total: number }) => (
  <div aria-hidden className="mt-1.5 h-2 rounded-full bg-rule">
    <div className="h-full rounded-full bg-done" style={{ width: `${total ? Math.min(100, done / total * 100) : 0}%` }} />
  </div>
)

/** How many copies have arrived, as a bar and in words. */
export function Received({ received, students }: { received: number; students: number }) {
  const complete = students > 0 && received === students
  return (
    <div className="w-full max-w-56">
      <p className={`text-sm font-semibold ${complete ? 'text-done' : ''}`}>
        {complete ? 'Toutes les copies sont reçues' : `${received} ${received < 2 ? 'copie reçue' : 'copies reçues'} sur ${students}`}
      </p>
      <ShareBar done={received} total={students} />
    </div>
  )
}
