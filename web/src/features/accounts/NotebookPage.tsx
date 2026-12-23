import type { ReactNode } from 'react'

/** The page of a notebook, for the screens shown before signing in. */
export function NotebookPage({ title, intro, children }: { title: string; intro?: string; children: ReactNode }) {
  return (
    <main className="seyes relative grid min-h-dvh grid-cols-1 items-center px-5 py-10 sm:pl-[200px]">
      <div aria-hidden className="absolute inset-y-0 left-[159px] hidden w-0.5 bg-margin sm:block" />
      <div className="w-full max-w-md bg-paper p-6 sm:p-8">
        <h1 className="text-[min(1.875rem,8vw)] leading-tight sm:text-4xl">{title}</h1>
        {intro && <p className="mt-2 text-lg text-pencil">{intro}</p>}
        <div className="mt-7">{children}</div>
      </div>
    </main>
  )
}
