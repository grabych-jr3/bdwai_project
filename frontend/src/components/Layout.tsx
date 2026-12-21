import { NavLink, Outlet } from 'react-router-dom'
import type { UserRole } from '../api/types'
import { useAuth } from '../context/auth'
import { roleLabels } from '../labels'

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
      return [
        { to: '/tickets', label: 'Moje zadania', end: true },
        { to: '/tickets/available', label: 'Do wzięcia' },
      ]
    case 'Admin':
      return [
        { to: '/tickets', label: 'Wszystkie zgłoszenia', end: true },
        { to: '/tickets/new', label: 'Nowe zgłoszenie' },
        { to: '/report', label: 'Raport' },
        { to: '/users', label: 'Użytkownicy' },
        { to: '/dictionaries', label: 'Słowniki' },
      ]
  }
}

export function Layout() {
  const { user, logout } = useAuth()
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
          {user && (
            <div className="user-info">
              <span>
                <strong>{user.fullName}</strong> ({roleLabels[user.role]})
              </span>
              <button className="btn btn-secondary" onClick={logout}>
                Wyloguj
              </button>
            </div>
          )}
        </div>
      </header>
      <main className="content">
        <Outlet />
      </main>
    </div>
  )
}
