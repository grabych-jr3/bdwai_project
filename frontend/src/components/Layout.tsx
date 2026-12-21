import { NavLink, Outlet } from 'react-router-dom'
import type { UserRole } from '../api/types'
import { useCurrentUser } from '../context/currentUser'
import { roleLabels } from '../labels'
import { ErrorBanner } from './Feedback'

interface NavItem {
  to: string
  label: string
  end?: boolean
}

function navFor(role: UserRole): NavItem[] {
  switch (role) {
    case 'Resident':
      return [
        { to: '/tickets', label: 'Moje zgłoszenia', end: true },
        { to: '/tickets/new', label: 'Nowe zgłoszenie' },
      ]
    case 'Staff':
      return [{ to: '/tickets', label: 'Moje zadania', end: true }]
    case 'Admin':
      return [
        { to: '/tickets', label: 'Wszystkie zgłoszenia', end: true },
        { to: '/tickets/new', label: 'Nowe zgłoszenie' },
        { to: '/report', label: 'Raport' },
        { to: '/dictionaries', label: 'Słowniki' },
      ]
  }
}

export function Layout() {
  const { users, user, loading, error, selectUser } = useCurrentUser()
  const nav = user ? navFor(user.role) : []

  return (
    <div className="app">
      <header className="topbar">
        <div className="topbar-inner">
          <span className="brand">Zgłoszenia akademika</span>
          <nav className="nav" aria-label="Menu główne">
            {nav.map((item) => (
              <NavLink key={item.to} to={item.to} end={item.end}>
                {item.label}
              </NavLink>
            ))}
          </nav>
          <label className="user-select">
            <span>Użytkownik:</span>
            <select
              value={user?.id ?? ''}
              onChange={(event) => selectUser(Number(event.target.value))}
              disabled={loading || users.length === 0}
            >
              {!user && <option value="">— wybierz —</option>}
              {users.map((u) => (
                <option key={u.id} value={u.id}>
                  {u.fullName} ({roleLabels[u.role]})
                </option>
              ))}
            </select>
          </label>
        </div>
      </header>
      <main className="content">
        {error && <ErrorBanner message={`Nie udało się pobrać użytkowników: ${error}`} />}
        {!error && !loading && !user && (
          <p className="empty">Wybierz użytkownika w nagłówku, aby rozpocząć.</p>
        )}
        {user && <Outlet />}
      </main>
    </div>
  )
}
