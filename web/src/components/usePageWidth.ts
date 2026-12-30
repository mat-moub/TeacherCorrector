import { useMatch } from 'react-router'

/** How wide a screen may be: lists and forms stay easy to read, a copy next to its text takes the room of a large screen. */
export function usePageWidth() {
  const isCopy = useMatch('/devoirs/:id/copies/:studentId/*') !== null
  return isCopy ? 'max-w-[110rem]' : 'max-w-5xl'
}
