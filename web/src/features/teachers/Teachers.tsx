import { api } from '../../api'
import type { Session } from '../../api'
import { ErrorNote, Loading, PageHead } from '../../components/ui'
import { useLoad } from '../../useLoad'
import { Accounts } from './Accounts'
import { Schools } from './Schools'
import { SchoolTeachers } from './SchoolTeachers'

/** The teachers of their school for its head, every account and every school for the administrator. The same person may be both. */
export function Teachers({ session, onSchoolsChange }: { session: Session; onSchoolsChange: () => Promise<void> }) {
  const { data, error, reload } = useLoad(async () => {
    const [school, teachers, accounts, schools] = await Promise.all([
      session.isHead ? api.mySchool() : undefined, session.isHead ? api.schoolTeachers() : [],
      session.isAdministrator ? api.teachers() : [], session.isAdministrator ? api.schools() : [],
    ])
    return { school, teachers, accounts, schools }
  }, String(session.isHead))
  return (
    <>
      <PageHead title="Enseignants" note="Un enseignant ne voit que ses classes. Le chef d’établissement de son école les voit aussi." />
      <ErrorNote>{error}</ErrorNote>
      {!data && !error && <Loading />}
      {data?.school?.isHead && <SchoolTeachers session={session} school={data.school} teachers={data.teachers} onSaved={reload} />}
      {data && session.isAdministrator && (
        <>
          <Accounts session={session} accounts={data.accounts} schools={data.schools} onSaved={reload} />
          {/* The administrator may have named themselves, or someone else in their place. */}
          <Schools schools={data.schools} accounts={data.accounts} onSaved={async () => { await reload(); await onSchoolsChange() }} />
        </>
      )}
    </>
  )
}
