import { ArrowClockwise, Camera, Eye, PencilSimple, UserCheck } from '@phosphor-icons/react'
import type { Icon } from '@phosphor-icons/react'
import { Link } from 'react-router'
import type { HomeTask, HomeTaskKind } from '../../api'
import { buttonClass } from '../../components/buttonClass'
import { count } from '../../format'

const kinds: Record<HomeTaskKind, { one: string; many: string; action: string; icon: Icon }> = {
  Assign: { one: 'copie à attribuer', many: 'copies à attribuer', action: 'Attribuer', icon: UserCheck },
  Check: { one: 'copie à vérifier', many: 'copies à vérifier', action: 'Vérifier', icon: Eye },
  Grade: { one: 'copie à corriger', many: 'copies à corriger', action: 'Corriger', icon: PencilSimple },
  Retry: { one: 'copie n’a pas pu être lue', many: 'copies n’ont pas pu être lues', action: 'Réessayer', icon: ArrowClockwise },
  Send: { one: 'copie attendue', many: 'copies attendues', action: 'Envoyer', icon: Camera },
}

function address({ kind, assignmentId, studentId }: HomeTask) {
  if (kind === 'Send') return `/envoi?devoir=${assignmentId}`
  if (studentId === null) return `/devoirs/${assignmentId}`
  return `/devoirs/${assignmentId}/copies/${studentId}${kind === 'Grade' ? '/correction' : ''}`
}

/** What the copies are waiting for, and the button that starts with the first one. */
export function Tasks({ tasks }: { tasks: HomeTask[] }) {
  return (
    <ul className="border-t border-violet">
      {tasks.map((task, i) => {
        const { one, many, action, icon: Icon } = kinds[task.kind]
        const where = `${task.assignmentTitle}, ${task.classroomName}`
        return (
          <li key={task.kind} className="flex items-center gap-x-4 border-b border-rule py-3 sm:gap-x-6">
            <p className="flex min-w-0 flex-1 items-center gap-x-4 sm:gap-x-6">
              <b className="w-10 shrink-0 text-right font-school text-3xl leading-none">{task.copies}</b>{' '}
              <span className="min-w-0">
                <span className="block text-lg leading-snug font-semibold">{task.copies < 2 ? one : many}</span>{' '}
                <span className="block text-pencil max-sm:text-sm">{where}{task.otherAssignments > 0 && ` et ${count(task.otherAssignments, 'autre devoir', 'autres devoirs')}`}</span>
              </span>
            </p>
            <Link to={address(task)} aria-label={`${action}, ${where}`} title={action} className={`${buttonClass(i === 0 ? 'primary' : 'plain')} shrink-0 sm:min-w-34`}>
              <Icon size={20} aria-hidden /><span className="max-sm:sr-only">{action}</span>
            </Link>
          </li>
        )
      })}
    </ul>
  )
}
