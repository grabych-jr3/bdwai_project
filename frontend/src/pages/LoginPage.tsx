import { useState } from 'react'
import type { FormEvent } from 'react'
import { Link, Navigate, useLocation } from 'react-router-dom'
import { errorMessage } from '../api/client'
import type { UserRole } from '../api/types'
import { ErrorBanner } from '../components/Feedback'
import { useAuth } from '../context/auth'
import { roleLabels } from '../labels'

const DEMO_PASSWORD = 'Haslo123!'

const demoAccounts: { email: string; name: string; role: UserRole }[] = [
  { email: 'anna.kowalska@uken-akademik.pl', name: 'Anna Kowalska', role: 'Admin' },
  { email: 'piotr.nowak@uken-akademik.pl', name: 'Piotr Nowak', role: 'Staff' },
  { email: 'marek.wisniewski@uken-akademik.pl', name: 'Marek Wiśniewski', role: 'Staff' },
  { email: 'ewa.zielinska@uken-akademik.pl', name: 'Ewa Zielińska', role: 'Staff' },
  { email: 'jakub.lewandowski@uken-akademik.pl', name: 'Jakub Lewandowski', role: 'Resident' },
  { email: 'katarzyna.wojcik@uken-akademik.pl', name: 'Katarzyna Wójcik', role: 'Resident' },
  { email: 'michal.kaminski@uken-akademik.pl', name: 'Michał Kamiński', role: 'Resident' },
  { email: 'natalia.dabrowska@uken-akademik.pl', name: 'Natalia Dąbrowska', role: 'Resident' },
  { email: 'tomasz.szymanski@uken-akademik.pl', name: 'Tomasz Szymański', role: 'Resident' },
]

export function LoginPage() {
  const { user, notice, login } = useAuth()
  const location = useLocation()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)

  if (user) {
    const from = (location.state as { from?: string } | null)?.from
    return <Navigate to={from && from !== '/login' ? from : '/tickets'} replace />
  }

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setError(null)
    if (email.trim() === '' || password === '') {
      setError('Podaj e-mail i hasło.')
      return
    }
    setSubmitting(true)
    try {
      await login(email.trim(), password)
    } catch (e) {
      setError(errorMessage(e))
      setSubmitting(false)
    }
  }

  return (
    <div className="login-page">
      <h1>Logowanie</h1>
      {notice && !error && <ErrorBanner message={notice} />}
      {error && <ErrorBanner message={error} />}
      <form className="card form" onSubmit={handleSubmit} noValidate>
        <label className="field">
          E-mail
          <input
            type="email"
            autoComplete="username"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
          />
        </label>
        <label className="field">
          Hasło
          <input
            type="password"
            autoComplete="current-password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
          />
        </label>
        <div>
          <button className="btn" type="submit" disabled={submitting}>
            {submitting ? 'Logowanie…' : 'Zaloguj się'}
          </button>
        </div>
      </form>

      <p>
        Nie masz konta? <Link to="/register">Zarejestruj się</Link>
      </p>

      <div className="card demo-box">
        <h2>Konta demonstracyjne</h2>
        <p className="muted">
          Wspólne hasło wszystkich kont: <code>{DEMO_PASSWORD}</code>. Kliknij e-mail, aby wypełnić formularz.
        </p>
        <table>
          <thead>
            <tr>
              <th>Użytkownik</th>
              <th>Rola</th>
              <th>E-mail</th>
            </tr>
          </thead>
          <tbody>
            {demoAccounts.map((a) => (
              <tr key={a.email}>
                <td>{a.name}</td>
                <td>{roleLabels[a.role]}</td>
                <td>
                  <button
                    type="button"
                    className="link-button"
                    onClick={() => {
                      setEmail(a.email)
                      setPassword(DEMO_PASSWORD)
                    }}
                  >
                    {a.email}
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  )
}
