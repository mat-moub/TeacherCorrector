import { Camera, ChalkboardTeacher, House, NotePencil, Student, UserCircle } from '@phosphor-icons/react'
import { NavLink, Outlet } from 'react-router'
import type { Session } from '../api'
import { GuideStrip } from '../features/guides/GuideStrip'
import { usePageWidth } from './usePageWidth'

/** The navigation sits in the notebook's margin, left of the red line; on a phone it becomes a bottom bar. */
export function Layout({ session }: { session: Session }) {
  const width = usePageWidth()
  const links = [
    { to: '/', label: 'Accueil', icon: House },
    { to: '/devoirs', label: 'Devoirs', icon: NotePencil },
    { to: '/envoi', label: 'Envoyer', icon: Camera },
    { to: '/classes', label: 'Classes', icon: Student },
    ...(session.isAdministrator || session.isHead ? [{ to: '/enseignants', label: 'Enseignants', icon: ChalkboardTeacher }] : []),
    { to: '/compte', label: 'Compte', icon: UserCircle },
  ]
  return (
    <div className="min-h-dvh lg:grid lg:grid-cols-[14rem_1fr]">
      <a href="#contenu" className="sr-only focus:not-sr-only focus:fixed focus:top-2 focus:left-2 focus:z-20 focus:bg-paper focus:p-3">Aller au contenu</a>
      <aside className="z-10 typing:hidden max-lg:fixed max-lg:h-(--nav-height) max-lg:inset-x-0 max-lg:bottom-0 max-lg:border-t-2 max-lg:border-margin max-lg:bg-paper lg:border-r-2 lg:border-margin">
        <div className="lg:sticky lg:top-0 lg:py-8">
          <p className="mb-8 hidden px-6 font-school text-lg font-bold lg:block">TeacherCorrector</p>
          <nav aria-label="Navigation principale" className="flex lg:grid lg:gap-1 lg:pl-3">
            {links.map(({ to, label, icon: Icon }) => (
              <NavLink key={to} to={to} end={to === '/'} className={({ isActive }) =>
                `flex min-w-0 flex-1 items-center gap-3 max-lg:flex-col max-lg:gap-0.5 max-lg:py-2 max-lg:text-[0.6875rem] lg:rounded-l-md lg:px-3 lg:py-2.5 ${isActive ? 'bg-blotter font-bold' : 'text-pencil hover:text-ink'}`}>
                <Icon size={22} aria-hidden /><span className="max-w-full truncate">{label}</span>
              </NavLink>
            ))}
          </nav>
        </div>
      </aside>
      {/* A screen can draw across the whole width, behind its content. */}
      <div className="relative min-w-0"><main id="contenu" className={`mx-auto w-full px-4 pt-4 sm:pt-8 pb-28 sm:px-8 lg:px-12 lg:pt-12 ${width}`}><GuideStrip /><Outlet /></main></div>
    </div>
  )
}
