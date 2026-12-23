export type Tone = 'primary' | 'plain' | 'danger'
const tones: Record<Tone, string> = {
  primary: 'bg-ink text-white hover:bg-ink/85',
  plain: 'border border-rule bg-paper hover:border-ink',
  danger: 'text-margin hover:bg-margin-soft',
}
/** A square holding only an icon. */
export const iconButtonClass = 'grid size-11 shrink-0 place-items-center rounded-md text-pencil hover:bg-blotter hover:text-ink disabled:cursor-not-allowed disabled:opacity-40'
/** Also for links that look like buttons. */
export const buttonClass = (tone: Tone = 'plain') =>
  `inline-flex min-h-11 items-center justify-center gap-2 rounded-md px-4 py-2 font-semibold transition-colors disabled:cursor-not-allowed disabled:opacity-50 ${tones[tone]}`
