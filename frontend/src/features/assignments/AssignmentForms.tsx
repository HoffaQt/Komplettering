import { useState, type FormEvent } from 'react'
import type { AssignmentInput, BookingInput } from './api'

type FormProps<T> = {
  initial?: T
  busy: boolean
  onCancel: () => void
  onSave: (input: T) => void
}

export function AssignmentForm({ initial, busy, onCancel, onSave }: FormProps<AssignmentInput>) {
  const [name, setName] = useState(initial?.name ?? '')
  const [customer, setCustomer] = useState(initial?.customer ?? '')
  const [sold, setSold] = useState(initial?.soldHours.toString() ?? '')
  const [amount, setAmount] = useState(initial?.contractAmountSek.toString() ?? '')

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    onSave({ name: name.trim(), customer: customer.trim(), soldHours: Number(sold), contractAmountSek: Number(amount) })
  }

  return (
    <form onSubmit={submit}>
      <fieldset disabled={busy} className="form-grid">
        <label>Uppdragsnamn
          <input required maxLength={150} value={name} onChange={(event) => setName(event.target.value)} />
        </label>
        <label>Kund
          <input required maxLength={150} value={customer} onChange={(event) => setCustomer(event.target.value)} />
        </label>
        <label>Sålda timmar
          <input required type="number" inputMode="decimal" min="0.01" max="99999999.99" step="0.01"
            value={sold} onChange={(event) => setSold(event.target.value)} />
        </label>
        <label>Avtalat belopp (kr exkl. moms)
          <input required type="number" inputMode="decimal" min="0" max="9999999999.99" step="0.01"
            value={amount} onChange={(event) => setAmount(event.target.value)} />
        </label>
        <div className="form-actions">
          <button type="submit" className="primary">{initial ? 'Spara ändringar' : 'Skapa uppdrag'}</button>
          <button type="button" onClick={onCancel}>Avbryt</button>
        </div>
      </fieldset>
    </form>
  )
}

export function BookingForm({ initial, busy, onCancel, onSave }: FormProps<BookingInput>) {
  const [name, setName] = useState(initial?.consultantName ?? '')
  const [hours, setHours] = useState(initial?.orderedHours.toString() ?? '')

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    onSave({ consultantName: name.trim(), orderedHours: Number(hours) })
  }

  return (
    <form onSubmit={submit}>
      <fieldset disabled={busy} className="form-grid">
        <label>Konsult
          <input required maxLength={150} value={name} onChange={(event) => setName(event.target.value)} />
        </label>
        <label>Beställda timmar
          <input required type="number" inputMode="decimal" min="0.01" max="99999999.99" step="0.01"
            value={hours} onChange={(event) => setHours(event.target.value)} />
        </label>
        <div className="form-actions">
          <button type="submit" className="primary">{initial ? 'Spara ändringar' : 'Spara bokning'}</button>
          <button type="button" onClick={onCancel}>Avbryt</button>
        </div>
      </fieldset>
    </form>
  )
}
