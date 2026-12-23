import { useEffect, useState } from 'react'
import { Navigate, Route, Routes } from 'react-router'
import { api, signedOutEvent } from './api'
import type { Session } from './api'
import { Layout } from './components/Layout'
import { Button, ErrorNote, Loading } from './components/ui'
import { Account } from './features/Account'
import { AssignmentPage } from './features/AssignmentPage'
import { Assignments } from './features/Assignments'
import { ClassroomPage } from './features/ClassroomPage'
import { CheckCopy } from './features/checking/CheckCopy'
import { GradeCopy } from './features/grading/GradeCopy'
import { Classrooms } from './features/Classrooms'
import { Dashboard } from './features/Dashboard'
import { Login } from './features/Login'
import { SendCopies } from './features/sending/SendCopies'
import { Teachers } from './features/teachers/Teachers'

export default function App() {
  const [session, setSession] = useState<Session | null>()
  const [error, setError] = useState('')
  useEffect(() => {
    api.session().then(s => setSession(s ?? null)).catch((e: Error) => setError(e.message))
    const signedOut = () => setSession(null)
    window.addEventListener(signedOutEvent, signedOut)
    return () => window.removeEventListener(signedOutEvent, signedOut)
  }, [])

  const refreshSession = async () => setSession(await api.session() ?? null)

  if (error) return <main className="mx-auto grid max-w-md gap-4 p-8"><ErrorNote>{error}</ErrorNote><Button onClick={() => window.location.reload()}>Réessayer</Button></main>
  if (session === undefined) return <main className="p-8"><Loading /></main>
  if (session === null) return <Login onLogin={setSession} />
  return (
    <Routes>
      <Route element={<Layout session={session} />}>
        <Route index element={<Dashboard session={session} />} />
        <Route path="devoirs" element={<Assignments />} />
        <Route path="devoirs/:id" element={<AssignmentPage />} />
        <Route path="devoirs/:id/copies/:studentId" element={<CheckCopy />} />
        <Route path="devoirs/:id/copies/:studentId/correction" element={<GradeCopy />} />
        <Route path="envoi" element={<SendCopies />} />
        <Route path="classes" element={<Classrooms session={session} />} />
        <Route path="classes/:id" element={<ClassroomPage />} />
        {(session.isAdministrator || session.isHead) && <Route path="enseignants" element={<Teachers session={session} onSchoolsChange={refreshSession} />} />}
        <Route path="compte" element={<Account session={session} onLogout={() => setSession(null)} />} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Route>
    </Routes>
  )
}
