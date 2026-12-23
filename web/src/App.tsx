import { useEffect, useState } from 'react'
import { Navigate, Route, Routes, useNavigate } from 'react-router'
import { api, signedOutEvent } from './api'
import type { Session } from './api'
import { Layout } from './components/Layout'
import { Button, ErrorNote, Loading } from './components/ui'
import { Account } from './features/accounts/Account'
import { ForgottenPassword } from './features/accounts/ForgottenPassword'
import { Login } from './features/accounts/Login'
import { MessageLink } from './features/accounts/MessageLink'
import { PersonalData } from './features/accounts/PersonalData'
import { SignUp } from './features/accounts/SignUp'
import { DemoLayout } from './features/demo/DemoLayout'
import { demoOverPath } from './features/demo/demoOver'
import { DemoPage } from './features/demo/DemoPage'
import { DemoStart } from './features/demo/DemoStart'
import { AssignmentPage } from './features/AssignmentPage'
import { Assignments } from './features/Assignments'
import { ClassroomPage } from './features/classroom/ClassroomPage'
import { CheckCopy } from './features/checking/CheckCopy'
import { GradeCopy } from './features/grading/GradeCopy'
import { ClassroomGuide } from './features/guides/ClassroomGuide'
import { DictationGuide } from './features/guides/DictationGuide'
import { followGuide } from './features/guides/activeGuide'
import { guides } from './features/guides/guides'
import { Classrooms } from './features/Classrooms'
import { Home } from './features/home/Home'
import { SendCopies } from './features/sending/SendCopies'
import { Teachers } from './features/teachers/Teachers'

export default function App() {
  const [session, setSession] = useState<Session | null>()
  const [error, setError] = useState('')
  const navigate = useNavigate()
  useEffect(() => {
    api.session().then(s => setSession(s ?? null)).catch((e: Error) => setError(e.message))
  }, [])

  const isDemo = session?.isDemo ?? false
  useEffect(() => {
    const signedOut = () => {
      followGuide(null)
      setSession(null)
      // The time of the trial is over: signing in would not bring it back.
      if (isDemo) void navigate(demoOverPath, { replace: true })
    }
    window.addEventListener(signedOutEvent, signedOut)
    return () => window.removeEventListener(signedOutEvent, signedOut)
  }, [isDemo, navigate])

  const refreshSession = async () => setSession(await api.session() ?? null)
  const leave = () => { followGuide(null); setSession(null) }
  const leaveDemo = () => { leave(); void navigate(demoOverPath, { replace: true }) }
  const signedInByLink = async () => { await refreshSession(); await navigate('/', { replace: true }) }

  if (error) return <main className="mx-auto grid max-w-md gap-4 p-8"><ErrorNote>{error}</ErrorNote><Button onClick={() => window.location.reload()}>Réessayer</Button></main>
  if (session === undefined) return <main className="p-8"><Loading /></main>
  // Reached from a message or before having an account: they open whether or not someone is signed in.
  const openPages = (
    <>
      <Route path="confirmer" element={<MessageLink purpose="confirm" onSignedIn={signedInByLink} />} />
      <Route path="nouveau-mot-de-passe" element={<MessageLink purpose="reset" onSignedIn={signedInByLink} />} />
      <Route path="donnees" element={<PersonalData />} />
    </>
  )
  if (session === null) {
    return (
      <Routes>
        {openPages}
        <Route path="inscription" element={<SignUp />} />
        <Route path="mot-de-passe-oublie" element={<ForgottenPassword />} />
        <Route path="demo" element={<DemoStart onStarted={refreshSession} />} />
        <Route path="*" element={<Login onLogin={setSession} />} />
      </Routes>
    )
  }
  // A trial works on them too, for its one dictation.
  const dictation = (
    <>
      <Route path="devoirs/:id" element={<AssignmentPage />} />
      <Route path="devoirs/:id/copies/:studentId" element={<CheckCopy />} />
      <Route path="devoirs/:id/copies/:studentId/correction" element={<GradeCopy />} />
    </>
  )
  if (isDemo) {
    return (
      <Routes>
        {openPages}
        <Route element={<DemoLayout onEnded={leaveDemo} />}>
          <Route path="demo" element={<DemoPage />} />
          {dictation}
          <Route path="*" element={<Navigate to="/demo" replace />} />
        </Route>
      </Routes>
    )
  }
  return (
    <Routes>
      {openPages}
      <Route element={<Layout session={session} />}>
        <Route index element={<Home session={session} />} />
        <Route path={guides.dictation.path} element={<DictationGuide />} />
        <Route path={guides.classroom.path} element={<ClassroomGuide />} />
        <Route path="devoirs" element={<Assignments />} />
        {dictation}
        <Route path="envoi" element={<SendCopies />} />
        <Route path="classes" element={<Classrooms session={session} />} />
        <Route path="classes/:id" element={<ClassroomPage />} />
        {(session.isAdministrator || session.isHead) && <Route path="enseignants" element={<Teachers session={session} onSchoolsChange={refreshSession} />} />}
        <Route path="compte" element={<Account session={session} onLogout={leave} />} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Route>
    </Routes>
  )
}
