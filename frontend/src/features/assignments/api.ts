export type BookingInput = {
  consultantName: string
  orderedHours: number
  courseId: string
  workDate: string | null
}

export type Booking = BookingInput & { id: string }

export type CourseInput = {
  name: string
  soldHours: number
  contractAmountSek: number
}

export type AssignmentInput = CourseInput & { customer: string }

export type Course = CourseInput & {
  id: string
  isUnallocated: boolean
  orderedHours: number
  exceededHours: number
}

export type Assignment = AssignmentInput & {
  id: string
  bookings: Booking[]
  courses: Course[]
  orderedHours: number
  exceededHours: number
  isOverbooked: boolean
}

async function request<T>(path = '', options?: RequestInit): Promise<T> {
  const response = await fetch('/api/assignments' + path, options)
  if (!response.ok) {
    if (response.status === 400) {
      const problem = await response.json().catch(() => null) as
        { errors?: Record<string, string[]> } | null
      const errors = Object.values(problem?.errors ?? {}).flat()
      throw new Error(errors.join(' ') || 'Kontrollera uppgifterna och försök igen.')
    }

    if (response.status === 404) {
      throw new Error('Uppdraget, kursen eller tidraden kunde inte hittas. Uppdatera sidan och försök igen.')
    }

    throw new Error('Det gick inte att slutföra åtgärden. Försök igen.')
  }

  return response.json() as Promise<T>
}

function save(path: string, method: 'PUT' | 'POST', data: CourseInput | AssignmentInput | BookingInput) {
  return request<Assignment>(path, {
    method,
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(data),
  })
}

export const assignmentsApi = {
  list: (signal: AbortSignal) => request<Assignment[]>('', { signal }),
  saveAssignment: (input: AssignmentInput, id?: string) =>
    id ? save('/' + id, 'PUT', input) : save('', 'POST', input),
  saveCourse: (assignmentId: string, input: CourseInput, id?: string) => {
    const path = '/' + assignmentId + '/courses'
    return id ? save(path + '/' + id, 'PUT', input) : save(path, 'POST', input)
  },
  saveBooking: (assignmentId: string, input: BookingInput, id?: string) => {
    const path = '/' + assignmentId + '/bookings'
    return id ? save(path + '/' + id, 'PUT', input) : save(path, 'POST', input)
  },
  deleteBooking: (assignmentId: string, id: string) =>
    request<Assignment>('/' + assignmentId + '/bookings/' + id, { method: 'DELETE' }),
}
