import { CaretLeft, CaretRight } from '@phosphor-icons/react'
import { IconButton } from './ui'

/** `index` starts at 0. */
export interface Pages { index: number; count: number; onTurn: (index: number) => void }

/** Goes through the pages of a copy. */
export function PageTurner({ index, count, onTurn }: Pages) {
  return (
    <div className="flex items-center">
      <IconButton label="Page précédente" disabled={index === 0} onClick={() => onTurn(index - 1)}><CaretLeft size={22} aria-hidden /></IconButton>
      <span className="font-semibold tabular-nums"><span aria-hidden>{index + 1}/{count}</span><span className="sr-only">Page {index + 1} sur {count}</span></span>
      <IconButton label="Page suivante" disabled={index === count - 1} onClick={() => onTurn(index + 1)}><CaretRight size={22} aria-hidden /></IconButton>
    </div>
  )
}
