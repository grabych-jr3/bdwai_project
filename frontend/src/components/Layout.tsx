import { NavLink, Outlet } from 'react-router-dom'
import type { UserRole } from '../api/types'
import { useAuth } from '../context/auth'
import { roleLabels } from '../labels'
import { Avatar } from './Avatar'
import { Brand } from './Brand'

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
          <Brand />
          <nav className="nav" aria-label="Menu główne">
            {nav.map((item) => (
              <NavLink key={item.to} to={item.to} end={item.end}>
                {item.label}
              </NavLink>
            ))}
          </nav>
          {user && (
            <div className="user-info">
              <Avatar name={user.fullName} />
              <span className="user-name">
                <strong>{user.fullName}</strong>
                <span>{roleLabels[user.role]}</span>
              </span>
              <button className="btn btn-ghost" onClick={logout}>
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
