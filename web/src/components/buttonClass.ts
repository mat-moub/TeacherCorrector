export type Tone = 'primary' | 'plain' | 'danger'
const tones: Record<Tone, string> = {
  primary: 'bg-ink text-white hover:bg-ink/85',
  plain: 'border border-rule bg-paper hover:border-ink',
  danger: 'text-margin hover:bg-margin-soft',
}
/** A square holding only an icon. */
export const iconButtonClass = 'grid size-11 shrink-0 place-items-center rounded-md text-pencil hover:bg-blotter hover:text-ink disabled:cursor-not-allowed disabled:opacity-40'
/** An icon over its words, in a bar of actions that share one line; also for links. */
export const barItemClass = (tone: Exclude<Tone, 'primary'> = 'plain') =>
  `flex min-h-12 min-w-0 flex-1 flex-col items-center justify-center gap-0.5 px-1 py-1 text-center text-xs font-semibold transition-colors first:rounded-l-md last:rounded-r-md sm:flex-row sm:gap-2 sm:text-base ${tone === 'danger' ? 'text-margin hover:bg-margin-soft' : 'hover:bg-blotter'}`
/** Also for links that look like buttons. */
export const buttonClass = (tone: Tone = 'plain') =>
  `inline-flex min-h-11 items-center justify-center gap-2 rounded-md px-4 py-2 font-semibold transition-colors disabled:cursor-not-allowed disabled:opacity-50 ${tones[tone]}`
