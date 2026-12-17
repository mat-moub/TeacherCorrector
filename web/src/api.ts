export const levels = ['CP', 'CE1', 'CE2', 'CM1', 'CM2'] as const
export type Level = (typeof levels)[number]
export type AssignmentKind = 'Dictation' | 'Maths'
export const kindLabels: Record<AssignmentKind, string> = { Dictation: 'Dictée', Maths: 'Maths' }

export interface Session { id: string; firstName: string; lastName: string; email: string; isAdministrator: boolean }
export interface Teacher { id: string; firstName: string; lastName: string; email: string; isActive: boolean; isAdministrator: boolean; classrooms: number }
export interface TeacherInput { firstName: string; lastName: string; email: string; password?: string; isActive: boolean }
export interface Classroom { id: number; name: string; level: Level; teacherId: string; teacherName: string; students: number; assignments: number }
export interface ClassroomInput { name: string; level: Level; teacherId?: string }
export interface Student { id: number; firstName: string; lastName: string; classroomId: number; classroomName: string }
export interface StudentInput { firstName: string; lastName: string }
export interface Assignment {
  id: number; title: string; kind: AssignmentKind; givenOn: string; maxScore: number
  classroomId: number; classroomName: string; students: number; received: number
}
export interface AssignmentInput { title: string; kind: AssignmentKind; givenOn: string; referenceText: string; maxScore: number; classroomId: number }
export interface Copy { studentId: number; firstName: string; lastName: string; status: 'Received' | null; pageIds: number[] }
export interface AssignmentDetail { assignment: Assignment; referenceText: string; copies: Copy[] }

export const signedOutEvent = 'teachercorrector:signed-out'

async function request<T>(method: string, path: string, body?: unknown): Promise<T> {
  const form = body instanceof FormData
  let response: Response
  try {
    response = await fetch(`/api/${path}`, {
      method,
      headers: { 'X-TeacherCorrector': '1', ...(body === undefined || form ? {} : { 'Content-Type': 'application/json' }) },
      body: form ? body : body === undefined ? undefined : JSON.stringify(body),
    })
  } catch {
    throw new Error('Le serveur ne répond pas. Vérifiez votre connexion, puis réessayez.')
  }
  if (!response.ok) {
    if (response.status === 401 && path !== 'session') window.dispatchEvent(new Event(signedOutEvent))
    const problem = await response.json().catch(() => null) as { detail?: string } | null
    throw new Error(problem?.detail ?? `L'opération n'a pas abouti (erreur ${response.status}). Réessayez.`)
  }
  const text = await response.text()
  return (text ? JSON.parse(text) : undefined) as T
}

export const api = {
  session: () => request<Session | undefined>('GET', 'session'),
  login: (email: string, password: string, remember: boolean) => request<Session>('POST', 'session', { email, password, remember }),
  logout: () => request<void>('DELETE', 'session'),
  changePassword: (currentPassword: string, newPassword: string) => request<void>('PUT', 'session/password', { currentPassword, newPassword }),

  teachers: () => request<Teacher[]>('GET', 'teachers'),
  saveTeacher: (input: TeacherInput, id?: string) => request<void>(id ? 'PUT' : 'POST', id ? `teachers/${id}` : 'teachers', input),
  deleteTeacher: (id: string) => request<void>('DELETE', `teachers/${id}`),

  classrooms: () => request<Classroom[]>('GET', 'classrooms'),
  saveClassroom: (input: ClassroomInput, id?: number) => request<void>(id ? 'PUT' : 'POST', id ? `classrooms/${id}` : 'classrooms', input),
  deleteClassroom: (id: number) => request<void>('DELETE', `classrooms/${id}`),

  students: (classroomId: number) => request<Student[]>('GET', `students?classroomId=${classroomId}`),
  addStudents: (classroomId: number, students: StudentInput[]) => request<void>('POST', `classrooms/${classroomId}/students`, students),
  updateStudent: (id: number, input: StudentInput) => request<void>('PUT', `students/${id}`, input),
  deleteStudent: (id: number) => request<void>('DELETE', `students/${id}`),

  assignments: () => request<Assignment[]>('GET', 'assignments'),
  assignment: (id: number) => request<AssignmentDetail>('GET', `assignments/${id}`),
  saveAssignment: (input: AssignmentInput, id?: number) =>
    request<{ id: number } | undefined>(id ? 'PUT' : 'POST', id ? `assignments/${id}` : 'assignments', input),
  deleteAssignment: (id: number) => request<void>('DELETE', `assignments/${id}`),

  sendPage: (assignmentId: number, studentId: number, file: File) => {
    const form = new FormData()
    form.append('file', file)
    return request<{ id: number }>('POST', `assignments/${assignmentId}/students/${studentId}/pages`, form)
  },
  deletePage: (id: number) => request<void>('DELETE', `pages/${id}`),
}

export const pageUrl = (id: number) => `/api/pages/${id}/image`
