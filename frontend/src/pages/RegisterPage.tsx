import { useState } from 'react'
import type { FormEvent } from 'react'
import { Link, Navigate } from 'react-router-dom'
import { errorMessage, getBuildings, register } from '../api/client'
import { Brand } from '../components/Brand'
import { ErrorBanner, SuccessBanner } from '../components/Feedback'
import { useAuth } from '../context/auth'
import { useLoad } from '../hooks/useLoad'

const loadBuildings = () => getBuildings()
const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/

function validate(values: {
  firstName: string
  lastName: string
  email: string
  password: string
  roomId: string
}): string | null {
  const firstName = values.firstName.trim()
  const lastName = values.lastName.trim()
  if (firstName.length < 2 || firstName.length > 50) {
    return 'Imię musi mieć od 2 do 50 znaków.'
  }
  if (lastName.length < 2 || lastName.length > 50) {
    return 'Nazwisko musi mieć od 2 do 50 znaków.'
  }
  const email = values.email.trim()
  if (email.length > 100 || !EMAIL_PATTERN.test(email)) {
    return 'Niepoprawny format adresu e-mail.'
  }
  if (values.password.length < 8 || values.password.length > 100) {
    return 'Hasło musi mieć od 8 do 100 znaków.'
  }
  if (!/\p{L}/u.test(values.password) || !/\d/.test(values.password)) {
    return 'Hasło musi zawierać co najmniej jedną literę i jedną cyfrę.'
  }
  if (values.roomId === '') {
    return 'Wybierz pokój.'
  }
  return null
}

export function RegisterPage() {
  const { user } = useAuth()
  const buildings = useLoad(loadBuildings)
  const [firstName, setFirstName] = useState('')
  const [lastName, setLastName] = useState('')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [buildingId, setBuildingId] = useState('')
  const [roomId, setRoomId] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [done, setDone] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)

  if (user) {
    return <Navigate to="/tickets" replace />
  }

  const rooms = buildings.data?.find((b) => String(b.id) === buildingId)?.rooms ?? []

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setError(null)
    const problem = validate({ firstName, lastName, email, password, roomId })
    if (problem) {
      setError(problem)
      return
    }
    setSubmitting(true)
    try {
      const response = await register({
        firstName: firstName.trim(),
        lastName: lastName.trim(),
        email: email.trim(),
        password,
        roomId: Number(roomId),
      })
      setDone(response.message)
    } catch (e) {
      setError(errorMessage(e))
    } finally {
      setSubmitting(false)
    }
  }

  if (done) {
    return (
      <div className="auth-page">
        <Brand />
        <div className="card">
          <h1>Rejestracja</h1>
          <SuccessBanner message={done} />
          <Link to="/login">Wróć do logowania</Link>
        </div>
      </div>
    )
  }

  return (
    <div className="auth-page">
      <Brand />
      <form className="card form" onSubmit={handleSubmit} noValidate>
        <h1>Rejestracja mieszkańca</h1>
        {buildings.error && <ErrorBanner message={buildings.error} />}
        {error && <ErrorBanner message={error} />}
        <label className="field">
          Imię
          <input value={firstName} onChange={(e) => setFirstName(e.target.value)} maxLength={50} autoComplete="given-name" />
        </label>
        <label className="field">
          Nazwisko
          <input value={lastName} onChange={(e) => setLastName(e.target.value)} maxLength={50} autoComplete="family-name" />
        </label>
        <label className="field">
          E-mail
          <input type="email" value={email} onChange={(e) => setEmail(e.target.value)} maxLength={100} autoComplete="username" />
        </label>
        <label className="field">
          Hasło
          <input
            type="password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            maxLength={100}
            autoComplete="new-password"
          />
          <span className="hint">Co najmniej 8 znaków, w tym litera i cyfra.</span>
        </label>
        <label className="field">
          Budynek
          <select
            value={buildingId}
            onChange={(e) => {
              setBuildingId(e.target.value)
              setRoomId('')
            }}
          >
            <option value="">— wybierz budynek —</option>
            {buildings.data?.map((b) => (
              <option key={b.id} value={b.id}>
                {b.name}
              </option>
            ))}
          </select>
        </label>
        <label className="field">
          Pokój
          <select value={roomId} onChange={(e) => setRoomId(e.target.value)} disabled={buildingId === ''}>
            <option value="">— wybierz pokój —</option>
            {rooms.map((r) => (
              <option key={r.id} value={r.id}>
                {r.number} (piętro {r.floor})
              </option>
            ))}
          </select>
        </label>
        <button className="btn" type="submit" disabled={submitting}>
          {submitting ? 'Wysyłanie…' : 'Zarejestruj się'}
        </button>
        <p className="auth-switch muted">
          Masz już konto? <Link to="/login">Zaloguj się</Link>
        </p>
      </form>
    </div>
  )
}
