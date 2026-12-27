import { act, fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import App from '../App'
import type { ReadingStatus } from '../api'

const json = (body: unknown) => new Response(JSON.stringify(body))
const assignment = { id: 7, title: 'Dictée 1', kind: 'Dictation', givenOn: '2026-12-01', maxScore: 20, classroomId: 1, classroomName: 'CE2 A', students: 1, received: 1 }

beforeEach(() => { vi.useFakeTimers() })
afterEach(() => { vi.useRealTimers() })

it('follows the reading of a copy, cancels it and asks for it again', async () => {
  let reading: ReadingStatus = 'Pending'
  const asked: string[] = []
  vi.stubGlobal('fetch', vi.fn(async (url: string, init: RequestInit) => {
    if (url === '/api/session') return json({ id: 'u', firstName: 'Anne', lastName: 'Martin', email: 'anne@ecole.test', isAdministrator: false })
    if (init.method === 'DELETE') {
      asked.push(url)
      reading = 'Failed'
      return new Response(null, { status: 204 })
    }
    if (init.method === 'POST') {
      asked.push(url)
      reading = 'Done'
      return new Response(null, { status: 202 })
    }
    return json({ assignment, referenceText: '', copies: [{ copyId: 5, studentId: 1, firstName: 'Zoé', lastName: 'Bernard', status: 'Received', reading, score: null, pageIds: [3] }], unassigned: [], areStarsOptional: false, questions: [] })
  }))
  render(<MemoryRouter initialEntries={['/devoirs/7']}><App /></MemoryRouter>)
  await act(() => vi.advanceTimersByTimeAsync(100))
  expect(screen.getByText('Lecture en cours…')).toBeInTheDocument()

  fireEvent.click(screen.getByRole('button', { name: 'Annuler la lecture de la copie de Zoé Bernard' }))
  await act(() => vi.advanceTimersByTimeAsync(100))
  expect(screen.getByText('Copie non lue')).toBeInTheDocument()

  fireEvent.click(screen.getByRole('button', { name: 'Relancer la lecture de la copie de Zoé Bernard' }))
  await act(() => vi.advanceTimersByTimeAsync(100))
  expect(asked).toEqual(['/api/copies/5/reading', '/api/assignments/7/students/1/reading'])
  expect(screen.getByRole('link', { name: 'Vérifier la lecture de la copie de Zoé Bernard' })).toBeInTheDocument()
})
