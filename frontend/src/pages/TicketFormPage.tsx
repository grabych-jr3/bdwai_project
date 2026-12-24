import { useCallback, useMemo, useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { createTicket, errorMessage, getCategories, getTicket, getUsers, updateTicket } from '../api/client'
import type { TicketPriority, User } from '../api/types'
import { ErrorBanner, Loading } from '../components/Feedback'
import { useAuth } from '../context/auth'
import { useLoad } from '../hooks/useLoad'
import { priorityLabels, priorityOptions } from '../labels'

const loadCategories = () => getCategories()

interface FormErrors {
  title?: string
  description?: string
  category?: string
  reporter?: string
  room?: string
}

export function TicketFormPage() {
  const { id } = useParams()
  const ticketId = id ? Number(id) : null
  const isEdit = ticketId !== null
  const navigate = useNavigate()
  const { user } = useAuth()
  const isAdmin = user?.role === 'Admin'

  const [title, setTitle] = useState('')
  const [description, setDescription] = useState('')
  const [categoryId, setCategoryId] = useState<number | ''>('')
  const [priority, setPriority] = useState<TicketPriority>('Medium')
  const [reporterId, setReporterId] = useState<number | ''>('')
  const [errors, setErrors] = useState<FormErrors>({})
  const [serverError, setServerError] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)

  const categories = useLoad(loadCategories)
  // The user list is available to administrators only; a resident always reports as themselves.
  const loadResidents = useCallback(() => (isAdmin ? getUsers('Resident') : Promise.resolve([] as User[])), [isAdmin])
  const residents = useLoad(loadResidents)

  const loadTicket = useCallback(
    () => (ticketId === null ? Promise.resolve(null) : getTicket(ticketId)),
    [ticketId],
  )
  const ticket = useLoad(loadTicket)

  const [initializedId, setInitializedId] = useState<number | null>(null)
  if (ticket.data && initializedId !== ticket.data.id) {
    setInitializedId(ticket.data.id)
    setTitle(ticket.data.title)
    setDescription(ticket.data.description)
    setCategoryId(ticket.data.categoryId)
    setPriority(ticket.data.priority)
  }

  const reporter = useMemo(() => {
    if (!isAdmin) {
      return user
    }
    return residents.data?.find((r) => r.id === reporterId) ?? null
  }, [isAdmin, user, residents.data, reporterId])

  const roomLabel = isEdit
    ? ticket.data
      ? `${ticket.data.buildingName}, pokój ${ticket.data.roomNumber}`
      : ''
    : (reporter?.roomLabel ?? '')

  function validate(): FormErrors {
    const result: FormErrors = {}
    const t = title.trim()
    const d = description.trim()
    if (t.length < 5 || t.length > 150) {
      result.title = 'Tytuł musi mieć od 5 do 150 znaków.'
    }
    if (d.length < 10 || d.length > 2000) {
      result.description = 'Opis musi mieć od 10 do 2000 znaków.'
    }
    if (categoryId === '') {
      result.category = 'Wybierz kategorię.'
    }
    if (!isEdit) {
      if (isAdmin && reporterId === '') {
        result.reporter = 'Wybierz zgłaszającego.'
      } else if (!reporter?.roomId) {
        result.room = 'Wybrany mieszkaniec nie ma przypisanego pokoju.'
      }
    }
    return result
  }

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setServerError(null)
    const found = validate()
    setErrors(found)
    if (Object.keys(found).length > 0 || categoryId === '') {
      return
    }
    setSaving(true)
    try {
      if (ticketId !== null) {
        await updateTicket(ticketId, {
          title: title.trim(),
          description: description.trim(),
          categoryId,
          priority,
        })
        navigate(`/tickets/${ticketId}`)
      } else if (reporter?.roomId) {
        const created = await createTicket({
          title: title.trim(),
          description: description.trim(),
          categoryId,
          priority,
          reporterId: isAdmin ? reporter.id : undefined,
        })
        navigate(`/tickets/${created.id}`)
      }
    } catch (e) {
      setServerError(errorMessage(e))
      setSaving(false)
    }
  }

  const loadError = categories.error ?? residents.error ?? ticket.error
  if (isEdit && ticket.loading && !ticket.data) {
    return <Loading />
  }

  return (
    <div className="form-page">
      <h1>{isEdit ? `Edycja zgłoszenia #${ticketId}` : 'Nowe zgłoszenie'}</h1>
      {loadError && <ErrorBanner message={loadError} />}
      {serverError && <ErrorBanner message={serverError} />}
      <form className="card form" onSubmit={handleSubmit} noValidate>
        {isAdmin && !isEdit && (
          <label className="field">
            Zgłaszający (mieszkaniec)
            <select
              value={reporterId}
              onChange={(e) => setReporterId(e.target.value === '' ? '' : Number(e.target.value))}
            >
              <option value="">— wybierz —</option>
              {residents.data?.filter((r) => r.isApproved).map((r) => (
                <option key={r.id} value={r.id}>
                  {r.fullName}
                </option>
              ))}
            </select>
            {errors.reporter && <span className="field-error">{errors.reporter}</span>}
          </label>
        )}

        <div className="field">
          Pokój
          <div className="readonly">{roomLabel || '—'}</div>
          {errors.room && <span className="field-error">{errors.room}</span>}
        </div>

        <label className="field">
          Tytuł
          <input value={title} onChange={(e) => setTitle(e.target.value)} maxLength={150} />
          <span className="hint">5–150 znaków</span>
          {errors.title && <span className="field-error">{errors.title}</span>}
        </label>

        <label className="field">
          Opis
          <textarea value={description} onChange={(e) => setDescription(e.target.value)} maxLength={2000} />
          <span className="hint">10–2000 znaków ({description.trim().length})</span>
          {errors.description && <span className="field-error">{errors.description}</span>}
        </label>

        <label className="field">
          Kategoria
          <select
            value={categoryId}
            onChange={(e) => setCategoryId(e.target.value === '' ? '' : Number(e.target.value))}
          >
            <option value="">— wybierz —</option>
            {categories.data?.map((c) => (
              <option key={c.id} value={c.id}>
                {c.name}
              </option>
            ))}
          </select>
          {errors.category && <span className="field-error">{errors.category}</span>}
        </label>

        <label className="field">
          Priorytet
          <select value={priority} onChange={(e) => setPriority(e.target.value as TicketPriority)}>
            {priorityOptions.map((p) => (
              <option key={p} value={p}>
                {priorityLabels[p]}
              </option>
            ))}
          </select>
        </label>

        <div className="actions">
          <button className="btn" type="submit" disabled={saving}>
            {saving ? 'Zapisywanie…' : isEdit ? 'Zapisz zmiany' : 'Utwórz zgłoszenie'}
          </button>
          <Link className="btn btn-secondary" to={isEdit ? `/tickets/${ticketId}` : '/tickets'}>
            Anuluj
          </Link>
        </div>
      </form>
    </div>
  )
}
