import { useCallback, useState } from 'react'
import {
  getBuildingCategoryMatrix,
  getBuildings,
  getCategories,
  getMonthlyReport,
  getReportRows,
  getReportSummary,
} from '../api/client'
import { PriorityBadge, StatusBadge } from '../components/Badges'
import { Empty, ErrorBanner, Loading } from '../components/Feedback'
import { useLoad } from '../hooks/useLoad'
import { formatDate, formatHours, labelFor, statusLabels } from '../labels'

const monthNames = [
  'styczeń',
  'luty',
  'marzec',
  'kwiecień',
  'maj',
  'czerwiec',
  'lipiec',
  'sierpień',
  'wrzesień',
  'październik',
  'listopad',
  'grudzień',
]

const currentYear = new Date().getFullYear()
const years = Array.from({ length: 6 }, (_, i) => currentYear - i)

const loadSummary = () => getReportSummary()
const loadMatrix = () => getBuildingCategoryMatrix()
const loadBuildings = () => getBuildings()
const loadCategories = () => getCategories()

function Bar({ value, max, variant }: { value: number; max: number; variant?: 'resolved' }) {
  const percent = max > 0 ? (value / max) * 100 : 0
  return (
    <div className="bar-cell">
      <span>{value}</span>
      <div className="bar-track">
        <div className={variant === 'resolved' ? 'bar bar-resolved' : 'bar'} style={{ width: `${percent}%` }} />
      </div>
    </div>
  )
}

function MonthlySection() {
  const [year, setYear] = useState(currentYear)
  const loader = useCallback(() => getMonthlyReport(year), [year])
  const monthly = useLoad(loader)

  const months = monthly.data?.months ?? []
  const max = Math.max(0, ...months.flatMap((m) => [m.ticketsCreated, m.ticketsResolved]))

  return (
    <div className="card">
      <div className="page-head">
        <h2>Raport miesięczny</h2>
        <label className="muted">
          Rok:{' '}
          <select value={year} onChange={(e) => setYear(Number(e.target.value))} aria-label="Rok">
            {years.map((y) => (
              <option key={y} value={y}>
                {y}
              </option>
            ))}
          </select>
        </label>
      </div>
      {monthly.error && <ErrorBanner message={monthly.error} />}
      {monthly.loading && !monthly.data && <Loading />}
      {monthly.data && (
        <>
          <div className="legend muted">
            <span className="legend-item">
              <span className="legend-dot" /> Zgłoszone
            </span>
            <span className="legend-item">
              <span className="legend-dot legend-dot-resolved" /> Rozwiązane
            </span>
          </div>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Miesiąc</th>
                  <th>Zgłoszone</th>
                  <th>Rozwiązane</th>
                  <th className="num">Śr. czas realizacji</th>
                  <th className="num">% pilnych</th>
                </tr>
              </thead>
              <tbody>
                {months.map((m) => (
                  <tr key={m.month}>
                    <td>{monthNames[m.month - 1] ?? m.month}</td>
                    <td>
                      <Bar value={m.ticketsCreated} max={max} />
                    </td>
                    <td>
                      <Bar value={m.ticketsResolved} max={max} variant="resolved" />
                    </td>
                    <td className="num">{formatHours(m.avgResolutionHours)}</td>
                    <td className="num">
                      {m.urgentPercent.toLocaleString('pl-PL', { maximumFractionDigits: 1 })}%
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}
    </div>
  )
}

function MatrixSection() {
  const matrix = useLoad(loadMatrix)
  const data = matrix.data

  const counts = new Map<string, number>()
  for (const cell of data?.cells ?? []) {
    counts.set(`${cell.buildingId}:${cell.categoryId}`, cell.count)
  }
  const countOf = (buildingId: number, categoryId: number) => counts.get(`${buildingId}:${categoryId}`) ?? 0
  const maxCount = Math.max(0, ...counts.values())
  // Heat tint: opacity proportional to the count.
  const tint = (count: number) =>
    count > 0 ? { backgroundColor: `rgba(var(--accent-rgb), ${(count / maxCount) * 0.55})` } : undefined

  return (
    <div className="card">
      <h2>Macierz budynek × kategoria</h2>
      {matrix.error && <ErrorBanner message={matrix.error} />}
      {matrix.loading && !data && <Loading />}
      {data && (data.buildings.length === 0 || data.categories.length === 0) && <Empty text="Brak danych" />}
      {data && data.buildings.length > 0 && data.categories.length > 0 && (
        <div className="table-wrap">
          <table className="matrix">
            <thead>
              <tr>
                <th>Budynek</th>
                {data.categories.map((c) => (
                  <th key={c.id} className="num">
                    {c.name}
                  </th>
                ))}
                <th className="num">Razem</th>
              </tr>
            </thead>
            <tbody>
              {data.buildings.map((b) => (
                <tr key={b.id}>
                  <td>{b.name}</td>
                  {data.categories.map((c) => {
                    const count = countOf(b.id, c.id)
                    return (
                      <td key={c.id} className={count === 0 ? 'num matrix-zero' : 'num'} style={tint(count)}>
                        {count}
                      </td>
                    )
                  })}
                  <td className="num">
                    <strong>{data.categories.reduce((sum, c) => sum + countOf(b.id, c.id), 0)}</strong>
                  </td>
                </tr>
              ))}
            </tbody>
            <tfoot>
              <tr>
                <th>Razem</th>
                {data.categories.map((c) => (
                  <th key={c.id} className="num">
                    {data.buildings.reduce((sum, b) => sum + countOf(b.id, c.id), 0)}
                  </th>
                ))}
                <th className="num">{data.cells.reduce((sum, cell) => sum + cell.count, 0)}</th>
              </tr>
            </tfoot>
          </table>
        </div>
      )}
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
              <div className="label">Wszystkie zgłoszenia</div>
              <div className="value">{s.totalTickets}</div>
            </div>
            {s.byStatus.map((item) => (
              <div className="tile" key={item.status}>
                <div className="label">{labelFor(statusLabels, item.status)}</div>
                <div className="value">{item.count}</div>
              </div>
            ))}
          </div>

          <div className="grid-2">
            <div className="card">
              <h2>Według budynku</h2>
              {s.byBuilding.length === 0 ? (
                <Empty text="Brak danych" />
              ) : (
                <div className="table-wrap">
                  <table>
                    <thead>
                      <tr>
                        <th>Budynek</th>
                        <th>Razem</th>
                        <th className="num">Otwarte</th>
                        <th className="num">Rozwiązane</th>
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
                          <td className="num">{b.resolved}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </div>

            <div className="card">
              <h2>Według kategorii</h2>
              {s.byCategory.length === 0 ? (
                <Empty text="Brak danych" />
              ) : (
                <div className="table-wrap">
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
                </div>
              )}
            </div>
          </div>

          <div className="card">
            <h2>Według pracownika</h2>
            {s.byStaff.length === 0 ? (
              <Empty text="Brak danych" />
            ) : (
              <div className="table-wrap">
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
              </div>
            )}
          </div>
        </>
      )}

      <MonthlySection />
      <MatrixSection />

      <div className="card">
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
      </div>
    </>
  )
}
