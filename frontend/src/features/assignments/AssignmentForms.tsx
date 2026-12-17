import { type FormEvent } from 'react'
import type { AssignmentInput, BookingInput, Course, CourseInput } from './api'

type FormProps<T> = {
  initial?: T
  busy: boolean
  onCancel: () => void
  onSave: (input: T) => void
}

function ContractFields({ initial, label }: { initial?: CourseInput; label: string }) {
  return (
    <>
      <label>{label}
        <input name="name" required maxLength={150} defaultValue={initial?.name} />
      </label>
      <label>Sålda timmar
        <input name="soldHours" required type="number" inputMode="decimal" min="0.01" max="99999999.99" step="0.01"
          defaultValue={initial?.soldHours} />
      </label>
      <label>Avtalat belopp (kr exkl. moms)
        <input name="contractAmountSek" required type="number" inputMode="decimal" min="0" max="9999999999.99" step="0.01"
          defaultValue={initial?.contractAmountSek} />
      </label>
    </>
  )
}

function readContract(fields: FormData): CourseInput {
  return {
    name: String(fields.get('name')).trim(),
    soldHours: Number(fields.get('soldHours')),
    contractAmountSek: Number(fields.get('contractAmountSek')),
  }
}

function FormActions({ onCancel, label }: { onCancel: () => void; label: string }) {
  return (
    <div className="form-actions">
      <button type="submit" className="primary">{label}</button>
      <button type="button" onClick={onCancel}>Avbryt</button>
    </div>
  )
}

export function AssignmentForm({ initial, busy, onCancel, onSave }: FormProps<AssignmentInput>) {
  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const fields = new FormData(event.currentTarget)
    onSave({ ...readContract(fields), customer: String(fields.get('customer')).trim() })
  }

  return (
    <form onSubmit={submit}>
      <fieldset disabled={busy} className="form-grid">
        <ContractFields initial={initial} label="Uppdragsnamn" />
        <label>Kund
          <input name="customer" required maxLength={150} defaultValue={initial?.customer} />
        </label>
        <FormActions onCancel={onCancel} label={initial ? 'Spara ändringar' : 'Skapa uppdrag'} />
      </fieldset>
    </form>
  )
}

export function CourseForm({ initial, busy, onCancel, onSave }: FormProps<CourseInput>) {
  return (
    <form onSubmit={(event) => {
      event.preventDefault()
      onSave(readContract(new FormData(event.currentTarget)))
    }}>
      <fieldset disabled={busy} className="form-grid">
        <ContractFields initial={initial} label="Kursnamn" />
        <FormActions onCancel={onCancel} label={initial ? 'Spara ändringar' : 'Skapa kurs'} />
      </fieldset>
    </form>
  )
}

export function BookingForm({ initial, courses, busy, onCancel, onSave }: FormProps<BookingInput> & { courses: Course[] }) {
  const hasCourse = courses.some((course) => course.id === initial?.courseId)

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const fields = new FormData(event.currentTarget)
    onSave({
      consultantName: String(fields.get('consultantName')).trim(),
      orderedHours: Number(fields.get('orderedHours')),
      courseId: String(fields.get('courseId')),
      workDate: String(fields.get('workDate')) || null,
    })
  }

  return (
    <form onSubmit={submit}>
      <fieldset disabled={busy} className="form-grid">
        <label>Kurs
          <select name="courseId" required defaultValue={hasCourse ? initial?.courseId : ''}>
            <option value="" disabled>Välj kurs</option>
            {courses.map((course) => <option key={course.id} value={course.id}>{course.name}</option>)}
          </select>
        </label>
        <label>Konsult
          <input name="consultantName" required maxLength={150} defaultValue={initial?.consultantName} />
        </label>
        <label>{initial && !initial.workDate ? 'Arbetsdatum (om bekräftat)' : 'Arbetsdatum'}
          <input name="workDate" type="date" required={!initial || Boolean(initial.workDate)}
            max="9999-12-31" defaultValue={initial?.workDate ?? ''} />
        </label>
        <label>Timmar
          <input name="orderedHours" required type="number" inputMode="decimal" min="0.01" max="99999999.99" step="0.01"
            defaultValue={initial?.orderedHours} />
        </label>
        <FormActions onCancel={onCancel} label={initial ? 'Spara ändringar' : 'Spara tidrapport'} />
      </fieldset>
    </form>
  )
}
