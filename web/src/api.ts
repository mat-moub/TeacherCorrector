export const levels = ['CP', 'CE1', 'CE2', 'CM1', 'CM2'] as const
export type Level = (typeof levels)[number]
export type AssignmentKind = 'Dictation' | 'Maths'
export const kindLabels: Record<AssignmentKind, string> = { Dictation: 'Dictée', Maths: 'Maths' }

/** `isHead`: they head a school, and see the classes of its teachers. `isDemo`: they try the application without an account. */
export interface Session { id: string; firstName: string; lastName: string; email: string; isAdministrator: boolean; isHead: boolean; isDemo: boolean }
/** A trial without an account, on a single dictation. Everything in it is erased at `endsAtUtc`. */
export interface Demo { assignmentId: number; photosLeft: number; endsAtUtc: string }
/** What the pages shown before signing in can offer. `contact` answers questions about personal data. */
export interface AccountOptions { canSignUp: boolean; canResetPassword: boolean; contact: string | null; canTryDemo: boolean }
export interface SignUpInput { firstName: string; lastName: string; email: string; password: string }
/** What the link of a message carries, with the password typed on the page it opens. */
export interface AccountLink { userId: string; token: string; password: string }
/** The AI credits of an account for the current week; `renewsOn` is the Monday when they come back. `inSchool`: what a school would give instead, null when they are in one. */
export interface Credits { remaining: number; total: number; renewsOn: string; inSchool: number | null }
/** An account, as the administrator sees it. `isHead`: they head the school `schoolId`. `isConfirmed`: false until someone who signed up opens the link sent to them. */
export interface Teacher {
  id: string; firstName: string; lastName: string; email: string; isActive: boolean; isAdministrator: boolean
  schoolId: number | null; isHead: boolean; isConfirmed: boolean; classrooms: number; credits: Credits
}
/** `schoolId` only counts for a new account: afterwards, the teacher alone joins a school. */
export interface TeacherInput { firstName: string; lastName: string; email: string; password?: string; isActive: boolean; schoolId?: number }
/** The school of the person signed in. `code` is null unless they head it. */
export interface MySchool { name: string; headName: string; isHead: boolean; code: string | null }
/** What a code opens. */
export interface SchoolPreview { name: string; headName: string }
/** A teacher, as the head of their school sees them. */
export interface SchoolTeacher { id: string; firstName: string; lastName: string; isActive: boolean; classrooms: number }
/** A school, as the administrator sees it. */
export interface School { id: number; name: string; headId: string }
export interface SchoolInput { name: string; headId: string }
/** `isExample`: the class of invented pupils given to practice. It cannot be changed, only deleted. */
export interface Classroom { id: number; name: string; level: Level; teacherId: string; teacherName: string; students: number; assignments: number; isExample: boolean }
export interface ClassroomInput { name: string; level: Level; teacherId?: string }
export interface Student { id: number; firstName: string; lastName: string; classroomId: number; classroomName: string }
export interface StudentInput { firstName: string; lastName: string }
export interface Assignment {
  id: number; title: string; kind: AssignmentKind; givenOn: string; maxScore: number
  classroomId: number; classroomName: string; students: number; received: number; isExample: boolean
}
export interface AssignmentInput { title: string; kind: AssignmentKind; givenOn: string; referenceText: string; maxScore: number; classroomId: number; areStarsOptional: boolean }
export type ReadingStatus = 'Pending' | 'Done' | 'Failed' | 'Checked'
/** Where something is on a photo, in fractions of its width and height. */
export interface Place { left: number; top: number; width: number; height: number }
/** A word read on a page. `alternative` is what the second reader saw instead. `isSetAside`: around the pupil's text (name, date, title, teacher's marks), not graded. `place` is missing when the reader that tells the places did not see the word, and on pages read before places existed. `wasDoubtful`: the teacher settled the doubt. `isExtra`: in maths, only the second reader saw it. `zone`: in maths, the number of the zone it was read in. */
export interface ReadWord { text: string; alternative: string | null; isDoubtful: boolean; isSetAside: boolean; place?: Place; wasDoubtful?: boolean; isExtra?: boolean; zone?: number }
export type ZoneKind = 'Answers' | 'FilledSheet' | 'BlankSheet' | 'OtherSheet' | 'Around'
/** A part of a page of maths. The pupil's answers are in the zones `Answers` and `FilledSheet`, each read alone; a `BlankSheet` is read without being graded; the others are not read. */
export interface PageZone { kind: ZoneKind; exercise: string | null; place: Place }
/** `original`: the lines as they were read, before the teacher's corrections; null on the pages read before they were kept. `zones`: how a page of maths is cut, null for a dictation. `foundZones`: the same before the teacher changed them. */
export interface PageReading { status: ReadingStatus; lines: ReadWord[][]; original: ReadWord[][] | null; zones: PageZone[] | null; foundZones: PageZone[] | null }
/** Only proposed until the teacher approves it. */
export interface CopyScore { value: number; isApproved: boolean }
/** `copyId` is null until a page arrives. `reading` is null without a page, or while the server is not set up to read. `score` is null until the copy is graded. */
export interface Copy { copyId: number | null; studentId: number; firstName: string; lastName: string; status: 'Received' | null; reading: ReadingStatus | null; score: CopyScore | null; pageIds: number[] }
/** A copy whose pupil is not known yet, with the name read on it when there is one. */
export interface UnassignedCopy { copyId: number; firstName: string | null; lastName: string | null; suggestedStudentId: number | null; reading: ReadingStatus | null; pageIds: number[] }
/** A question found in the expected answers of a maths assignment. `sheet`: the name of its worksheet, null when there is a single one. `isDoubtful`: the answer typed is not worth its own calculation. */
export interface Question { sheet: string | null; label: string; isStarred: boolean; isDoubtful: boolean }
/** `questions` is empty for a dictation. `areStarsOptional`: in maths, the questions marked with a star do not count. `results` is null until a first score is approved. `isReadingPaused`: pages wait to be read until the teacher of the class has credits again. */
export interface AssignmentDetail { assignment: Assignment; referenceText: string; copies: Copy[]; unassigned: UnassignedCopy[]; results: AssignmentResults | null; isReadingPaused: boolean; areStarsOptional: boolean; questions: Question[] }

export const mistakeCategories = ['Homophone', 'Spelling', 'Agreement', 'Conjugation', 'Capital', 'Punctuation', 'Participle', 'Missing'] as const
export type MistakeCategory = (typeof mistakeCategories)[number]
export interface Mistake { category: MistakeCategory | null; isCounted: boolean }
/** What was read for a graded word, with its punctuation. `numbers`: which words of the page. `alternative`: what else was read there. `isUncertain`: the readers disagreed, before the teacher settled it. */
export interface WordReading { numbers: number[]; text: string; alternative: string | null; isUncertain: boolean }
/** `written` is null for a forgotten word, `expected` for an added one. `spot` tells where the word is on the photos: its place is null when only the page is known. `reading` is null for a forgotten word, and in the gradings made before it was kept. */
export interface GradedWord { written: string | null; expected: string | null; mistake: Mistake | null; isWithinLength: boolean; spot: { pageId: number; place: Place | null } | null; reading: WordReading | null }
export interface Grading {
  words: GradedWord[]; outside: string[]; textWords: number; length: number; hasCareBonus: boolean
  countedMistakes: number; score: number; maxScore: number; percent: number; isApproved: boolean
}
export interface GradingInput { length: number; hasCareBonus: boolean; mistakes: (Mistake & { position: number })[] }

export type SourceFrameKind = 'Text' | 'Questions' | 'AnsweredQuestions' | 'Answers'
/** What to read on the photo of a dictated text or of an answer key, as found by the application. */
export interface SourceFrame { kind: SourceFrameKind; place: Place }
/** Where the answer of a question read on a photo comes from. `Replaced`: computed, because the one on the photo was wrong. `Unverified`: it cannot be computed. `Missing`: left to the teacher. `Ungradable`: not a calculation. */
export type AnswerSource = 'Photo' | 'Computed' | 'Replaced' | 'Unverified' | 'Missing' | 'Ungradable'
/** The exercises of a photo and their expected answers, one question per line. Not saved. */
export interface AnswerKeyDraft { text: string; questions: { label: string; source: AnswerSource }[] }

/** `OtherForm`: worth the answer, but written otherwise. `WrongStep`: the answer, after or before a wrong calculation. `Unclear`: it cannot be computed. `Unnumbered`: another result, found by the order of the questions alone. `Misplaced`: the answer expected for another question. */
export type AnswerFinding = 'Expected' | 'OtherResult' | 'NoAnswer' | 'NotFound' | 'OtherForm' | 'WrongStep' | 'Unclear' | 'Unnumbered' | 'Misplaced'
/** `written` and `spot` are null when nothing on the copy answers. `isRight` is null while the teacher has to decide. `isOptional`: it does not count in the score. `writtenBeside`: the question whose place seems to hold this answer. `expectedBeside`: the one this answer is expected for. `otherReading`: what the pupil may have written instead, when it changes the verdict; empty when one reader did not see all of the answer. */
export interface GradedQuestion {
  label: string; isStarred: boolean; isOptional: boolean; expected: string; written: string | null
  finding: AnswerFinding; isRight: boolean | null; spot: { pageId: number; place: Place | null } | null
  writtenBeside: string | null; expectedBeside: string | null; otherReading: string | null
}
/** `outside`: the lines that answer no question. `right`: the right answers, out of the `counted` questions. `sheet`: the worksheet of this pupil among `sheets`, which is empty when there is a single one. `isSheetSure`: false until the teacher confirms a worksheet that the copy does not tell. */
export interface MathsGrading {
  questions: GradedQuestion[]; outside: string[]; right: number; counted: number; hasCareBonus: boolean; score: number; maxScore: number; isApproved: boolean
  sheet: string | null; isSheetSure: boolean; sheets: string[]
}
/** Only the questions that change. */
export interface MathsGradingInput { hasCareBonus: boolean; questions: { label: string; isRight: boolean }[] }

/** What copies can be waiting for, in the order of the work. */
export type HomeTaskKind = 'Assign' | 'Check' | 'Grade' | 'Retry' | 'Send'
/** The copies waiting for the same thing, and where to start. `studentId` is null when the work starts on the page of the assignment. */
export interface HomeTask { kind: HomeTaskKind; copies: number; assignmentId: number; assignmentTitle: string; classroomName: string; studentId: number | null; otherAssignments: number }
/** Out of 20, whatever the scale of the dictation. `copies`: the approved scores it rests on, out of the `received` ones. */
export interface DictationAverage { assignmentId: number; title: string; givenOn: string; average: number; copies: number; received: number }
/** `isMine` is false for a class of another teacher of the school one heads. `averages`: the last dictations, the oldest first. */
export interface ClassroomSummary { id: number; name: string; level: Level; teacherName: string; isMine: boolean; students: number; averages: DictationAverage[] }
export interface Home { tasks: HomeTask[]; copiesBeingRead: number; hasCopies: boolean; classrooms: ClassroomSummary[] }

/** The discovery of a feature. Its steps come from what the teacher has already done. */
export type GuideName = 'dictation' | 'classroom'
/** `textWords` is 0 while the dictated text is missing. `studentId`: whose copy waits for the next step, null when it is to be found on the page of the assignment. */
export interface FollowedDictation { assignmentId: number; title: string; classroomName: string; textWords: number; isExample: boolean; studentId: number | null; isReading: boolean }
/** `followed` is what the guide is about, null before the first dictation or class. */
export interface Guides {
  dictation: { stepsDone: number; isHidden: boolean; followed: FollowedDictation | null }
  classroom: { stepsDone: number; isHidden: boolean; followed: { id: number; name: string; students: number } | null }
}

export interface MistakeCount { category: MistakeCategory; count: number }
/** What the scores approved so far, `copies` of them, say about an assignment. `average` is on its own scale. `mistakes` is empty in maths. */
export interface AssignmentResults { average: number; copies: number; mistakes: MistakeCount[] }
/** A pupil in the last dictations graded. `latest` is null without an approved score in the last one. */
export interface StudentResult { id: number; firstName: string; lastName: string; latest: number | null; average: number | null; frequentMistake: MistakeCategory | null }
/** What the approved scores say about a class. The mistakes and the pupils' results come from `dictations`, the last ones graded. */
export interface ClassDashboard { classroom: Classroom; gradedDictations: number; dictations: DictationAverage[]; mistakes: MistakeCount[]; students: StudentResult[] }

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

function photoForm(photo: File) {
  const form = new FormData()
  form.append('file', photo)
  return form
}

export const api = {
  session: () => request<Session | undefined>('GET', 'session'),
  login: (email: string, password: string, remember: boolean) => request<Session>('POST', 'session', { email, password, remember }),
  logout: () => request<void>('DELETE', 'session'),
  changePassword: (currentPassword: string, newPassword: string) => request<void>('PUT', 'session/password', { currentPassword, newPassword }),

  accountOptions: () => request<AccountOptions>('GET', 'account/options'),
  signUp: (input: SignUpInput) => request<void>('POST', 'account', input),
  confirmAccount: (link: AccountLink) => request<void>('POST', 'account/confirmation', link),
  askPasswordReset: (email: string) => request<void>('POST', 'account/password-reset', { email }),
  resetPassword: (link: AccountLink) => request<void>('PUT', 'account/password', link),
  deleteAccount: (password: string) => request<void>('DELETE', 'account', { password }),

  startDemo: () => request<void>('POST', 'demo'),
  demo: () => request<Demo>('GET', 'demo'),
  endDemo: () => request<void>('DELETE', 'demo'),

  credits: () => request<Credits>('GET', 'credits'),
  grantCredits: (teacherId: string, credits: number) => request<void>('POST', `teachers/${teacherId}/credits`, { credits }),

  teachers: () => request<Teacher[]>('GET', 'teachers'),
  saveTeacher: (input: TeacherInput, id?: string) => request<void>(id ? 'PUT' : 'POST', id ? `teachers/${id}` : 'teachers', input),
  deleteTeacher: (id: string) => request<void>('DELETE', `teachers/${id}`),

  mySchool: () => request<MySchool | undefined>('GET', 'school'),
  /** Tells which school a code opens, without joining it. */
  previewSchool: (code: string) => request<SchoolPreview>('POST', 'school/preview', { code }),
  joinSchool: (code: string) => request<void>('PUT', 'school', { code }),
  leaveSchool: () => request<void>('DELETE', 'school'),
  renewSchoolCode: () => request<void>('POST', 'school/code'),
  schoolTeachers: () => request<SchoolTeacher[]>('GET', 'school/teachers'),
  removeSchoolTeacher: (id: string) => request<void>('DELETE', `school/teachers/${id}`),

  schools: () => request<School[]>('GET', 'schools'),
  saveSchool: (input: SchoolInput, id?: number) => request<void>(id ? 'PUT' : 'POST', id ? `schools/${id}` : 'schools', input),
  deleteSchool: (id: number) => request<void>('DELETE', `schools/${id}`),

  home: () => request<Home>('GET', 'home'),
  guides: () => request<Guides>('GET', 'guides'),
  hideGuide: (guide: GuideName) => request<void>('DELETE', `guides/${guide}`),
  createExample: () => request<void>('POST', 'guides/example'),
  deleteExample: () => request<void>('DELETE', 'guides/example'),
  classDashboard: (classroomId: number) => request<ClassDashboard>('GET', `classrooms/${classroomId}/dashboard`),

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

  findText: (photo: File) => request<SourceFrame[]>('POST', 'reference-text/frames', photoForm(photo)),
  readText: (photo: File) => request<{ text: string }>('POST', 'reference-text/photo', photoForm(photo)),
  findExercises: (photo: File) => request<SourceFrame[]>('POST', 'answer-key/frames', photoForm(photo)),
  readAnswerKey: (photo: File) => request<AnswerKeyDraft>('POST', 'answer-key/photo', photoForm(photo)),
  /** One draft for each worksheet found on the copies. */
  findAnswerKeys: (assignmentId: number) => request<AnswerKeyDraft[]>('POST', `assignments/${assignmentId}/answer-key`),
  deduceText: (assignmentId: number) => request<{ text: string }>('POST', `assignments/${assignmentId}/reference-text`),

  sendPage: (assignmentId: number, studentId: number, file: File) =>
    request<{ id: number }>('POST', `assignments/${assignmentId}/students/${studentId}/pages`, photoForm(file)),
  /** Without its pupil, who is found by the name on it. `copyId` adds the page to a copy already started. */
  sendUnassignedPage: (assignmentId: number, file: File, copyId?: number) =>
    request<{ id: number; copyId: number }>('POST', `assignments/${assignmentId}/pages${copyId === undefined ? '' : `?copyId=${copyId}`}`, photoForm(file)),
  assignCopy: (copyId: number, student: { studentId: number } | StudentInput) => request<{ studentId: number }>('PUT', `copies/${copyId}/student`, student),
  /** Another photo in the place of a page, which gets a new number and is read from the start. */
  replacePage: (id: number, photo: File) => request<{ id: number }>('PUT', `pages/${id}/image`, photoForm(photo)),
  /** Removes the copy too with its last page. */
  deletePage: (id: number) => request<void>('DELETE', `pages/${id}`),
  deleteCopy: (id: number) => request<void>('DELETE', `copies/${id}`),
  reading: (pageId: number) => request<PageReading>('GET', `pages/${pageId}/reading`),
  saveReading: (pageId: number, lines: ReadWord[][], isChecked: boolean) => request<void>('PUT', `pages/${pageId}/reading`, { lines, isChecked }),
  /** Cuts a page of maths otherwise. The zones that change are read before the answer comes. */
  changeZones: (pageId: number, zones: PageZone[]) => request<void>('PUT', `pages/${pageId}/zones`, { zones }),
  grading: (assignmentId: number, studentId: number) => request<Grading>('POST', `assignments/${assignmentId}/students/${studentId}/grading`),
  classifyMistakes: (assignmentId: number, studentId: number) => request<Grading>('POST', `assignments/${assignmentId}/students/${studentId}/grading/categories`),
  saveGrading: (assignmentId: number, studentId: number, input: GradingInput) =>
    request<Grading>('PUT', `assignments/${assignmentId}/students/${studentId}/grading`, input),
  /** Corrects what was read for a word. The words after it can move. `formerText`: what the teacher had in front of them. */
  rewriteWord: (assignmentId: number, studentId: number, position: number, formerText: string, text: string) =>
    request<Grading>('PUT', `assignments/${assignmentId}/students/${studentId}/grading/words/${position}`, { text, formerText }),
  /** Forgets what the teacher changed: the next `grading` prepares it anew. */
  restartGrading: (assignmentId: number, studentId: number) => request<void>('DELETE', `assignments/${assignmentId}/students/${studentId}/grading`),
  approveGrading: (assignmentId: number, studentId: number) => request<Grading>('PUT', `assignments/${assignmentId}/students/${studentId}/grading/approval`),
  reopenGrading: (assignmentId: number, studentId: number) => request<Grading>('DELETE', `assignments/${assignmentId}/students/${studentId}/grading/approval`),
  mathsGrading: (assignmentId: number, studentId: number) => request<MathsGrading>('POST', `assignments/${assignmentId}/students/${studentId}/maths-grading`),
  saveMathsGrading: (assignmentId: number, studentId: number, input: MathsGradingInput) =>
    request<MathsGrading>('PUT', `assignments/${assignmentId}/students/${studentId}/maths-grading`, input),
  /** Grades the copy anew with another worksheet. */
  chooseSheet: (assignmentId: number, studentId: number, sheet: string) => request<MathsGrading>('PUT', `assignments/${assignmentId}/students/${studentId}/maths-grading/sheet`, { sheet }),
  restartMathsGrading: (assignmentId: number, studentId: number) => request<void>('DELETE', `assignments/${assignmentId}/students/${studentId}/maths-grading`),
  approveMathsGrading: (assignmentId: number, studentId: number) => request<MathsGrading>('PUT', `assignments/${assignmentId}/students/${studentId}/maths-grading/approval`),
  reopenMathsGrading: (assignmentId: number, studentId: number) => request<MathsGrading>('DELETE', `assignments/${assignmentId}/students/${studentId}/maths-grading/approval`),
  /** Stops waiting for the pages not read yet: the copy then shows as failed, and can be read again. */
  cancelReading: (copyId: number) => request<void>('DELETE', `copies/${copyId}/reading`),
  retryReading: (assignmentId: number, studentId: number) => request<void>('POST', `assignments/${assignmentId}/students/${studentId}/reading`),
}

export const pageUrl = (id: number) => `/api/pages/${id}/image`
