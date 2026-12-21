import { useCallback, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { getBuildings, getCategories, getTickets } from '../api/client'
import type { TicketFilter, TicketPriority, TicketStatus } from '../api/types'
import { PriorityBadge, StatusBadge } from '../components/Badges'
import { Empty, ErrorBanner, Loading } from '../components/Feedback'
import { useAuth } from '../context/auth'
import { useDebounced } from '../hooks/useDebounced'
import { useLoad } from '../hooks/useLoad'
import { formatDate, priorityLabels, priorityOptions, statusLabels, statusOptions } from '../labels'

const loadBuildings = () => getBuildings()
const loadCategories = () => getCategories()

export function TicketListPage({ scope }: { scope?: 'available' }) {
  const { user } = useAuth()
  const navigate = useNavigate()
  const [status, setStatus] = useState<TicketStatus | ''>('')
  const [priority, setPriority] = useState<TicketPriority | ''>('')
  const [buildingId, setBuildingId] = useState<number | ''>('')
  const [categoryId, setCategoryId] = useState<number | ''>('')
  const [search, setSearch] = useState('')
  const debouncedSearch = useDebounced(search, 350)

  const buildings = useLoad(loadBuildings)
  const categories = useLoad(loadCategories)

  const role = user?.role
  const loader = useCallback(() => {
    // The API itself limits the list to the user's own tickets (resident) or assigned tickets (staff).
    const filter: TicketFilter = { scope, status, priority, buildingId, categoryId, search: debouncedSearch }
    return getTickets(filter)
  }, [scope, status, priority, buildingId, categoryId, debouncedSearch])
  const tickets = useLoad(loader)

  const title =
    role === 'Resident'
      ? 'Moje zgłoszenia'
      : role === 'Staff'
        ? scope === 'available'
          ? 'Zgłoszenia do wzięcia'
          : 'Moje zadania'
        : 'Wszystkie zgłoszenia'

  return (
    <>
      <div className="page-head">
        <h1>{title}</h1>
        {(role === 'Resident' || role === 'Admin') && (
          <button className="btn" onClick={() => navigate('/tickets/new')}>
            Nowe zgłoszenie
          </button>
        )}
      </div>

      <div className="filters">
        <input
          type="search"
          placeholder="Szukaj w tytule i opisie…"
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          aria-label="Szukaj"
        />
        <select value={status} onChange={(e) => setStatus(e.target.value as TicketStatus | '')} aria-label="Status">
          <option value="">Wszystkie statusy</option>
          {statusOptions.map((s) => (
            <option key={s} value={s}>
              {statusLabels[s]}
            </option>
          ))}
        </select>
        <select
          value={priority}
          onChange={(e) => setPriority(e.target.value as TicketPriority | '')}
          aria-label="Priorytet"
        >
          <option value="">Wszystkie priorytety</option>
          {priorityOptions.map((p) => (
            <option key={p} value={p}>
              {priorityLabels[p]}
            </option>
          ))}
        </select>
        <select
          value={buildingId}
          onChange={(e) => setBuildingId(e.target.value === '' ? '' : Number(e.target.value))}
          aria-label="Budynek"
        >
          <option value="">Wszystkie budynki</option>
          {buildings.data?.map((b) => (
            <option key={b.id} value={b.id}>
              {b.name}
            </option>
          ))}
        </select>
        <select
          value={categoryId}
          onChange={(e) => setCategoryId(e.target.value === '' ? '' : Number(e.target.value))}
          aria-label="Kategoria"
        >
          <option value="">Wszystkie kategorie</option>
          {categories.data?.map((c) => (
            <option key={c.id} value={c.id}>
              {c.name}
            </option>
          ))}
        </select>
      </div>

      {tickets.error && <ErrorBanner message={tickets.error} />}
      {tickets.loading && !tickets.data && <Loading />}
      {tickets.data && tickets.data.length === 0 && <Empty text={scope === 'available' ? 'Brak zgłoszeń do wzięcia' : 'Brak zgłoszeń'} />}
      {tickets.data && tickets.data.length > 0 && (
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Tytuł</th>
                <th>Status</th>
                <th>Priorytet</th>
                <th>Kategoria</th>
                <th>Budynek / pokój</th>
                <th>Zgłaszający</th>
                <th>Przypisany</th>
                <th>Utworzono</th>
              </tr>
            </thead>
            <tbody>
              {tickets.data.map((t) => (
                <tr
                  key={t.id}
                  className="clickable"
                  tabIndex={0}
                  onClick={() => navigate(`/tickets/${t.id}`)}
                  onKeyDown={(e) => {
                    if (e.key === 'Enter') {
                      navigate(`/tickets/${t.id}`)
                    }
                  }}
                >
                  <td>
                    <strong>{t.title}</strong>
                  </td>
                  <td>
                    <StatusBadge status={t.status} />
                  </td>
                  <td>
                    <PriorityBadge priority={t.priority} />
                  </td>
                  <td>{t.categoryName}</td>
                  <td>
                    {t.buildingName}, {t.roomNumber}
                  </td>
                  <td>{t.reporterName}</td>
                  <td>{t.assigneeName ?? '—'}</td>
                  <td>{formatDate(t.createdAt)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </>
  )
}
