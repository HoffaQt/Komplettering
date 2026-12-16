import { useEffect, useState } from 'react'
import { AssignmentForm, BookingForm } from './AssignmentForms'
import { assignmentsApi, type Assignment, type Booking } from './api'

const hours = new Intl.NumberFormat('sv-SE', { maximumFractionDigits: 2 })
const sek = new Intl.NumberFormat('sv-SE', { style: 'currency', currency: 'SEK' })

type Editor =
  | { kind: 'new-assignment' }
  | { kind: 'edit-assignment' }
  | { kind: 'booking'; booking?: Booking }

export function AssignmentsPage() {
  const [assignments, setAssignments] = useState<Assignment[]>([])
  const [selectedId, setSelectedId] = useState<string>()
  const [editor, setEditor] = useState<Editor>()
  const [loading, setLoading] = useState(true)
  const [busy, setBusy] = useState(false)
  const [loadError, setLoadError] = useState(false)
  const [error, setError] = useState('')
  const [loadAttempt, setLoadAttempt] = useState(0)
  const selected = assignments.find((item) => item.id === selectedId)

  useEffect(() => {
    const controller = new AbortController()
    assignmentsApi.list(controller.signal).then((items) => {
      if (controller.signal.aborted) return
      setAssignments(items)
      setSelectedId((id) => items.find((item) => item.id === id)?.id ?? items[0]?.id)
      setLoading(false)
    }).catch(() => {
      if (controller.signal.aborted) return
      setLoadError(true)
      setLoading(false)
    })
    return () => controller.abort()
  }, [loadAttempt])

  function openEditor(next?: Editor) {
    setError('')
    setEditor(next)
  }

  async function save(change: () => Promise<Assignment>) {
    setBusy(true)
    setError('')
    try {
      const updated = await change()
      setAssignments((items) => [...items.filter((item) => item.id !== updated.id), updated]
        .sort((left, right) => left.name.localeCompare(right.name, 'sv')))
      setSelectedId(updated.id)
      setEditor(undefined)
    } catch (reason) {
      setError(reason instanceof Error && !(reason instanceof TypeError)
        ? reason.message
        : 'Det gick inte att nå servern. Försök igen.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <main>
      <header className="page-header">
        <h1>Uppdragsöversikt</h1>
        <button className="primary" disabled={busy || loading || loadError}
          onClick={() => openEditor({ kind: 'new-assignment' })}>Nytt uppdrag</button>
      </header>

      {loading && <p role="status">Laddar uppdrag …</p>}
      {loadError && (
        <div className="panel">
          <p role="alert">Det gick inte att hämta uppdragen.</p>
          <button onClick={() => {
            setLoading(true)
            setLoadError(false)
            setLoadAttempt((attempt) => attempt + 1)
          }}>Försök igen</button>
        </div>
      )}

      {!loading && !loadError && (
        <div className="workspace">
          <nav className="panel assignment-list" aria-label="Uppdrag">
            <h2>Uppdrag</h2>
            {assignments.length === 0 && <p className="muted">Inga uppdrag ännu.</p>}
            <ul>
              {assignments.map((item) => (
                <li key={item.id}>
                  <button disabled={busy} aria-current={item.id === selectedId && editor?.kind !== 'new-assignment'}
                    onClick={() => { setSelectedId(item.id); openEditor() }}>
                    <strong>{item.name}</strong>
                    <span>{item.customer}</span>
                    {item.isOverbooked && <span className="list-warning">Över avtalad timram</span>}
                  </button>
                </li>
              ))}
            </ul>
          </nav>

          <section className="panel details" aria-label="Uppdragsdetaljer">
            {error && <p className="error" role="alert">{error}</p>}
            {editor?.kind === 'new-assignment' ? (
              <>
                <h2>Nytt uppdrag</h2>
                <AssignmentForm busy={busy} onCancel={() => openEditor()}
                  onSave={(input) => void save(() => assignmentsApi.saveAssignment(input))} />
              </>
            ) : selected ? (
              <>
                <div className="section-header">
                  <div>
                    <p className="muted customer">{selected.customer}</p>
                    <h2>{selected.name}</h2>
                  </div>
                  <button disabled={busy} onClick={() => openEditor({ kind: 'edit-assignment' })}>Ändra uppdrag</button>
                </div>

                <dl className="metrics">
                  <div><dt>Sålda timmar</dt><dd>{hours.format(selected.soldHours)} tim</dd></div>
                  <div><dt>Beställda timmar</dt><dd>{hours.format(selected.orderedHours)} tim</dd></div>
                  <div><dt>Avtalat exkl. moms</dt><dd>{sek.format(selected.contractAmountSek)}</dd></div>
                </dl>

                <div role="status">
                  {selected.isOverbooked && (
                    <p className="warning">
                      <strong>Avtalsramen överskrids.</strong>{' '}
                      Beställda timmar överstiger sålda med {hours.format(selected.exceededHours)} tim.
                    </p>
                  )}
                </div>

                {editor?.kind === 'edit-assignment' && (
                  <div className="editor">
                    <h3>Ändra uppdrag</h3>
                    <AssignmentForm key={selected.id} initial={selected} busy={busy}
                      onCancel={() => openEditor()}
                      onSave={(input) => void save(() => assignmentsApi.saveAssignment(input, selected.id))} />
                  </div>
                )}

                <div className="section-header bookings-header">
                  <h3>Konsultbokningar</h3>
                  <button disabled={busy} onClick={() => openEditor({ kind: 'booking' })}>Lägg till bokning</button>
                </div>

                {editor?.kind === 'booking' && (
                  <div className="editor">
                    <h3>{editor.booking ? 'Ändra bokning' : 'Ny konsultbokning'}</h3>
                    <BookingForm key={editor.booking?.id ?? 'new-booking'} initial={editor.booking} busy={busy}
                      onCancel={() => openEditor()}
                      onSave={(input) => void save(() => assignmentsApi.saveBooking(selected.id, input, editor.booking?.id))} />
                  </div>
                )}

                {selected.bookings.length === 0 ? <p className="muted">Inga konsultbokningar ännu.</p> : (
                  <ul className="bookings">
                    {selected.bookings.map((booking) => (
                      <li key={booking.id}>
                        <div>
                          <strong>{booking.consultantName}</strong>
                          <span>{hours.format(booking.orderedHours)} tim</span>
                        </div>
                        <div className="row-actions">
                          <button disabled={busy} aria-label={'Ändra bokning för ' + booking.consultantName}
                            onClick={() => openEditor({ kind: 'booking', booking })}>Ändra</button>
                          <button disabled={busy} aria-label={'Ta bort bokning för ' + booking.consultantName}
                            onClick={() => {
                              if (window.confirm('Ta bort bokningen för ' + booking.consultantName + '?')) {
                                void save(() => assignmentsApi.deleteBooking(selected.id, booking.id))
                              }
                            }}>Ta bort</button>
                        </div>
                      </li>
                    ))}
                  </ul>
                )}
              </>
            ) : <p className="muted">Skapa ett uppdrag för att lägga in avtalsram och konsultbokningar.</p>}
          </section>
        </div>
      )}
    </main>
  )
}
