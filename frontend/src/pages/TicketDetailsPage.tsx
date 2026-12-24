import { useCallback, useState } from 'react'
import type { FormEvent, ReactNode } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import {
  addComment,
  assignTicket,
  changeTicketStatus,
  closeTicket,
  deleteTicket,
  errorMessage,
  getTicket,
  getUsers,
  takeTicket,
} from '../api/client'
import type { TicketDetails, TicketStatus, User } from '../api/types'
import { PriorityBadge, StatusBadge } from '../components/Badges'
import { Avatar } from '../components/Avatar'
import { ErrorBanner, Loading, SuccessBanner } from '../components/Feedback'
import { Icon } from '../components/Icon'
import { StatusSteps } from '../components/StatusSteps'
import { useAuth } from '../context/auth'
import { useLoad } from '../hooks/useLoad'
import { formatDate, labelFor, roleLabels, statusLabels } from '../labels'

interface ActionsProps {
  ticket: TicketDetails
  user: User
  staff: User[]
  busy: boolean
  run: (action: () => Promise<unknown>, success: string) => Promise<boolean>
  onDelete: () => void
}

function TicketActions({ ticket, user, staff, busy, run, onDelete }: ActionsProps) {
  const [staffId, setStaffId] = useState<number | ''>('')
  const { id, status } = ticket
  const isAdmin = user.role === 'Admin'
  const isAssignee = user.role === 'Staff' && ticket.assigneeId === user.id
  const canWork = isAssignee || isAdmin
  const isReporter = user.role === 'Resident' && ticket.reporterId === user.id

  const setStatus = (next: TicketStatus) => run(() => changeTicketStatus(id, next), `Status zmieniono na: ${statusLabels[next]}.`)
  const buttons: ReactNode[] = []

  if (isAdmin && status === 'New') {
    buttons.push(
      <button key="auto" className="btn" disabled={busy} onClick={() => run(() => assignTicket(id, null), 'Zgłoszenie przypisano automatycznie.')}>
        Przypisz automatycznie
      </button>,
    )
  }
  if (user.role === 'Staff' && status === 'New' && ticket.assigneeId === null) {
    buttons.push(
      <button key="take" className="btn" disabled={busy} onClick={() => run(() => takeTicket(id), 'Zgłoszenie zostało przypisane do Ciebie.')}>
        Biorę to zgłoszenie
      </button>,
    )
  }
  if (isAdmin && (status === 'New' || status === 'Assigned')) {
    buttons.push(
      <button key="reject" className="btn btn-danger" disabled={busy} onClick={() => setStatus('Rejected')}>
        Odrzuć
      </button>,
    )
  }
  if (isAdmin && status === 'Resolved') {
    buttons.push(
      <button key="close" className="btn" disabled={busy} onClick={() => run(() => closeTicket(id), 'Zgłoszenie zamknięto.')}>
        Zamknij
      </button>,
    )
  }
  if (canWork && status === 'Assigned') {
    buttons.push(
      <button key="start" className="btn" disabled={busy} onClick={() => setStatus('InProgress')}>
        Rozpocznij realizację
      </button>,
    )
  }
  if (canWork && status === 'InProgress') {
    buttons.push(
      <button key="resolve" className="btn" disabled={busy} onClick={() => setStatus('Resolved')}>
        Oznacz jako rozwiązane
      </button>,
    )
  }
  if (isReporter && status === 'Resolved') {
    buttons.push(
      <button key="confirm" className="btn" disabled={busy} onClick={() => run(() => closeTicket(id), 'Zgłoszenie zamknięto.')}>
        Potwierdź i zamknij
      </button>,
    )
  }
  const canEdit =
    (isAdmin && status !== 'Closed' && status !== 'Rejected') || (isReporter && status === 'New')
  if (canEdit) {
    buttons.push(
      <Link key="edit" className="btn btn-secondary" to={`/tickets/${id}/edit`}>
        Edytuj
      </Link>,
    )
  }
  if (isAdmin && (status === 'New' || status === 'Rejected')) {
    buttons.push(
      <button key="delete" className="btn btn-danger" disabled={busy} onClick={onDelete}>
        Usuń
      </button>,
    )
  }

  const showAssignTo = isAdmin && (status === 'New' || status === 'Assigned')
  const reassigning = status === 'Assigned'
  if (buttons.length === 0 && !showAssignTo) {
    return null
  }

  return (
    <div className="card">
      <h2>Akcje</h2>
      <div className="actions actions-stack">
        {buttons}
        {showAssignTo && (
          <>
            <select value={staffId} onChange={(e) => setStaffId(e.target.value === '' ? '' : Number(e.target.value))} aria-label="Pracownik">
              <option value="">{reassigning ? 'Wybierz nowego pracownika…' : 'Wybierz pracownika…'}</option>
              {staff.map((s) => (
                <option key={s.id} value={s.id}>
                  {s.fullName}
                </option>
              ))}
            </select>
            <button
              className="btn"
              disabled={busy || staffId === ''}
              onClick={() => {
                if (staffId !== '') {
                  void run(() => assignTicket(id, staffId), reassigning ? 'Zgłoszenie przypisano ponownie.' : 'Zgłoszenie przypisano.')
                }
              }}
            >
              {reassigning ? 'Przypisz ponownie' : 'Przypisz do…'}
            </button>
          </>
        )}
      </div>
    </div>
  )
}

export function TicketDetailsPage() {
  const { id } = useParams()
  const ticketId = Number(id)
  const navigate = useNavigate()
  const { user } = useAuth()

  const loader = useCallback(() => getTicket(ticketId), [ticketId])
  const ticket = useLoad(loader)
  const isAdmin = user?.role === 'Admin'
  // The user list is available to administrators only.
  const loadStaff = useCallback(() => (isAdmin ? getUsers('Staff') : Promise.resolve([] as User[])), [isAdmin])
  const staff = useLoad(loadStaff)

  const [busy, setBusy] = useState(false)
  const [message, setMessage] = useState<{ type: 'ok' | 'error'; text: string } | null>(null)
  const [comment, setComment] = useState('')

  const { reload } = ticket

  const run = useCallback(
    async (action: () => Promise<unknown>, success: string) => {
      setBusy(true)
      setMessage(null)
      try {
        await action()
        setMessage({ type: 'ok', text: success })
        reload()
        return true
      } catch (e) {
        setMessage({ type: 'error', text: errorMessage(e) })
        return false
      } finally {
        setBusy(false)
      }
    },
    [reload],
  )

  async function handleDelete() {
    if (!window.confirm('Czy na pewno usunąć to zgłoszenie? Tej operacji nie można cofnąć.')) {
      return
    }
    setBusy(true)
    setMessage(null)
    try {
      await deleteTicket(ticketId)
      navigate('/tickets')
    } catch (e) {
      setMessage({ type: 'error', text: errorMessage(e) })
      setBusy(false)
    }
  }

  async function handleComment(event: FormEvent) {
    event.preventDefault()
    const text = comment.trim()
    if (!user || text.length === 0) {
      return
    }
    if (text.length > 1000) {
      setMessage({ type: 'error', text: 'Komentarz może mieć maksymalnie 1000 znaków.' })
      return
    }
    if (await run(() => addComment(ticketId, { content: text }), 'Dodano komentarz.')) {
      setComment('')
    }
  }

  if (!user) {
    return null
  }
  if (ticket.loading && !ticket.data) {
    return <Loading />
  }
  if (!ticket.data) {
    return (
      <>
        <ErrorBanner message={ticket.error ?? 'Nie znaleziono'} />
        <Link to="/tickets">← Wróć do listy</Link>
      </>
    )
  }

  const t = ticket.data
  // Staff may comment only on tickets assigned to them.
  const canComment = user.role !== 'Staff' || t.assigneeId === user.id
  return (
    <>
      <Link className="back-link" to="/tickets">
        <Icon name="arrowLeft" size={16} />
        Wróć do listy
      </Link>
      <div className="ticket-head">
        <h1>
          #{t.id} {t.title}
        </h1>
        <div className="actions">
          <StatusBadge status={t.status} />
          <PriorityBadge priority={t.priority} />
        </div>
      </div>

      {message?.type === 'ok' && <SuccessBanner message={message.text} />}
      {message?.type === 'error' && <ErrorBanner message={message.text} />}
      {ticket.error && <ErrorBanner message={ticket.error} />}

      <div className="card">
        <h2>Postęp zgłoszenia</h2>
        <StatusSteps history={t.statusHistory} status={t.status} createdAt={t.createdAt} />
      </div>

      <div className="ticket-layout">
        <div className="ticket-main">
          <div className="card">
            <h2>Opis</h2>
            <p className="description">{t.description}</p>
          </div>

          <div className="card">
            <h2>Komentarze ({t.comments.length})</h2>
            {t.comments.length === 0 && <p className="muted">Brak komentarzy.</p>}
            {t.comments.map((c) => (
              <div key={c.id} className="comment">
                <Avatar name={c.authorName} />
                <div className="comment-bubble">
                  <div className="comment-head">
                    <strong>{c.authorName}</strong>
                    <span className="badge">{labelFor(roleLabels, c.authorRole)}</span>
                    <span className="muted">{formatDate(c.createdAt)}</span>
                  </div>
                  <p>{c.content}</p>
                </div>
              </div>
            ))}
            {t.status !== 'Closed' && !canComment && (
              <p className="muted">Aby komentować to zgłoszenie, najpierw je weź.</p>
            )}
            {t.status !== 'Closed' && canComment && (
              <form className="form comment-form" onSubmit={handleComment}>
                <label className="field">
                  Nowy komentarz
                  <textarea
                    value={comment}
                    onChange={(e) => setComment(e.target.value)}
                    maxLength={1000}
                    style={{ minHeight: '4.5rem' }}
                  />
                </label>
                <div>
                  <button className="btn" type="submit" disabled={busy || comment.trim().length === 0}>
                    Dodaj komentarz
                  </button>
                </div>
              </form>
            )}
          </div>
        </div>

        <aside>
          <div className="card">
            <h2>Szczegóły</h2>
            <dl className="meta">
              <div>
                <dt>Kategoria</dt>
                <dd>{t.categoryName}</dd>
              </div>
              <div>
                <dt>Budynek / pokój</dt>
                <dd>
                  {t.buildingName}, {t.roomNumber}
                </dd>
              </div>
              <div>
                <dt>Zgłaszający</dt>
                <dd>{t.reporterName}</dd>
              </div>
              <div>
                <dt>Przypisany</dt>
                <dd>{t.assigneeName ?? '—'}</dd>
              </div>
              <div>
                <dt>Utworzono</dt>
                <dd>{formatDate(t.createdAt)}</dd>
              </div>
              <div>
                <dt>Przypisano</dt>
                <dd>{formatDate(t.assignedAt)}</dd>
              </div>
              <div>
                <dt>Rozwiązano</dt>
                <dd>{formatDate(t.resolvedAt)}</dd>
              </div>
              <div>
                <dt>Zamknięto</dt>
                <dd>{formatDate(t.closedAt)}</dd>
              </div>
            </dl>
          </div>

          <TicketActions
            ticket={t}
            user={user}
            staff={staff.data ?? []}
            busy={busy}
            run={run}
            onDelete={() => void handleDelete()}
          />
        </aside>
      </div>
    </>
  )
}
