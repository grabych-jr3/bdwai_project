import { useCallback, useState } from 'react'
import { getBuildings, getCategories, getReportRows, getReportSummary } from '../api/client'
import { PriorityBadge, StatusBadge } from '../components/Badges'
import { Empty, ErrorBanner, Loading } from '../components/Feedback'
import { useLoad } from '../hooks/useLoad'
import { formatDate, formatHours } from '../labels'

const loadSummary = () => getReportSummary()
const loadBuildings = () => getBuildings()
const loadCategories = () => getCategories()

function Bar({ value, max }: { value: number; max: number }) {
  const percent = max > 0 ? (value / max) * 100 : 0
  return (
    <div className="bar-cell">
      <span>{value}</span>
      <div className="bar-track">
        <div className="bar" style={{ width: `${percent}%` }} />
      </div>
    </div>
  )
}

export function ReportPage() {
  const summary = useLoad(loadSummary)
  const buildings = useLoad(loadBuildings)
  const categories = useLoad(loadCategories)

  const [buildingId, setBuildingId] = useState<number | ''>('')
  const [categoryId, setCategoryId] = useState<number | ''>('')
  const [from, setFrom] = useState('')
  const [to, setTo] = useState('')

  const rowsLoader = useCallback(
    () => getReportRows({ buildingId, categoryId, from, to }),
    [buildingId, categoryId, from, to],
  )
  const rows = useLoad(rowsLoader)

  const s = summary.data
  const maxBuilding = s ? Math.max(0, ...s.byBuilding.map((b) => b.total)) : 0
  const maxCategory = s ? Math.max(0, ...s.byCategory.map((c) => c.total)) : 0
  const maxStaff = s ? Math.max(0, ...s.byStaff.map((x) => x.activeCount + x.doneCount)) : 0

  return (
    <>
      <h1>Raport</h1>
      {summary.error && <ErrorBanner message={summary.error} />}
      {summary.loading && !s && <Loading />}
      {s && (
        <>
          <div className="tiles">
            <div className="tile">
              <div className="value">{s.totalTickets}</div>
              <div className="label">Wszystkie zgłoszenia</div>
            </div>
            {s.byStatus.map((item) => (
              <div className="tile" key={item.status}>
                <div className="value">{item.count}</div>
                <div className="label">
                  <StatusBadge status={item.status} />
                </div>
              </div>
            ))}
          </div>

          <div className="grid-2">
            <div className="card">
              <h2>Według budynku</h2>
              {s.byBuilding.length === 0 ? (
                <Empty text="Brak danych" />
              ) : (
                <table>
                  <thead>
                    <tr>
                      <th>Budynek</th>
                      <th>Razem</th>
                      <th className="num">Otwarte</th>
                      <th className="num">Zamknięte</th>
                    </tr>
                  </thead>
                  <tbody>
                    {s.byBuilding.map((b) => (
                      <tr key={b.buildingName}>
                        <td>{b.buildingName}</td>
                        <td>
                          <Bar value={b.total} max={maxBuilding} />
                        </td>
                        <td className="num">{b.open}</td>
                        <td className="num">{b.closed}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              )}
            </div>

            <div className="card">
              <h2>Według kategorii</h2>
              {s.byCategory.length === 0 ? (
                <Empty text="Brak danych" />
              ) : (
                <table>
                  <thead>
                    <tr>
                      <th>Kategoria</th>
                      <th>Razem</th>
                      <th className="num">Śr. czas realizacji</th>
                    </tr>
                  </thead>
                  <tbody>
                    {s.byCategory.map((c) => (
                      <tr key={c.categoryName}>
                        <td>{c.categoryName}</td>
                        <td>
                          <Bar value={c.total} max={maxCategory} />
                        </td>
                        <td className="num">{formatHours(c.avgResolutionHours)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              )}
            </div>
          </div>

          <div className="card">
            <h2>Według pracownika</h2>
            {s.byStaff.length === 0 ? (
              <Empty text="Brak danych" />
            ) : (
              <table>
                <thead>
                  <tr>
                    <th>Pracownik</th>
                    <th>Razem</th>
                    <th className="num">W toku</th>
                    <th className="num">Zakończone</th>
                  </tr>
                </thead>
                <tbody>
                  {s.byStaff.map((x) => (
                    <tr key={x.assigneeName}>
                      <td>{x.assigneeName}</td>
                      <td>
                        <Bar value={x.activeCount + x.doneCount} max={maxStaff} />
                      </td>
                      <td className="num">{x.activeCount}</td>
                      <td className="num">{x.doneCount}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
          </div>
        </>
      )}

      <h2>Zgłoszenia (widok raportowy)</h2>
      <div className="filters">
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
        <label className="muted">
          Od: <input type="date" value={from} onChange={(e) => setFrom(e.target.value)} />
        </label>
        <label className="muted">
          Do: <input type="date" value={to} onChange={(e) => setTo(e.target.value)} />
        </label>
      </div>

      {rows.error && <ErrorBanner message={rows.error} />}
      {rows.loading && !rows.data && <Loading />}
      {rows.data && rows.data.length === 0 && <Empty text="Brak zgłoszeń" />}
      {rows.data && rows.data.length > 0 && (
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>#</th>
                <th>Tytuł</th>
                <th>Status</th>
                <th>Priorytet</th>
                <th>Budynek / pokój</th>
                <th>Kategoria</th>
                <th>Zgłaszający</th>
                <th>Przypisany</th>
                <th>Utworzono</th>
                <th className="num">Czas realizacji</th>
              </tr>
            </thead>
            <tbody>
              {rows.data.map((r) => (
                <tr key={r.ticketId}>
                  <td>{r.ticketId}</td>
                  <td>{r.title}</td>
                  <td>
                    <StatusBadge status={r.status} />
                  </td>
                  <td>
                    <PriorityBadge priority={r.priority} />
                  </td>
                  <td>
                    {r.buildingName}, {r.roomNumber}
                  </td>
                  <td>{r.categoryName}</td>
                  <td>{r.reporterName}</td>
                  <td>{r.assigneeName ?? '—'}</td>
                  <td>{formatDate(r.createdAt)}</td>
                  <td className="num">{formatHours(r.resolutionHours)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </>
  )
}
