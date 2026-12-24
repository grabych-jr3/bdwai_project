import { useState } from 'react'
import { approveUser, errorMessage, getPendingUsers, getUsers, rejectUser } from '../api/client'
import { Empty, ErrorBanner, Loading, SuccessBanner } from '../components/Feedback'
import { useLoad } from '../hooks/useLoad'
import { roleLabels } from '../labels'

const loadPending = () => getPendingUsers()
const loadUsers = () => getUsers()

export function UsersPage() {
  const pending = useLoad(loadPending)
  const users = useLoad(loadUsers)
  const [message, setMessage] = useState<{ type: 'ok' | 'error'; text: string } | null>(null)
  const [busy, setBusy] = useState(false)

  async function run(action: () => Promise<void>, success: string) {
    setBusy(true)
    try {
      await action()
      setMessage({ type: 'ok', text: success })
      pending.reload()
      users.reload()
    } catch (e) {
      setMessage({ type: 'error', text: errorMessage(e) })
    } finally {
      setBusy(false)
    }
  }

  function handleApprove(id: number) {
    void run(() => approveUser(id), 'Konto zostało zatwierdzone.')
  }

  function handleReject(id: number, name: string) {
    if (!window.confirm(`Czy na pewno odrzucić rejestrację użytkownika ${name}? Konto zostanie usunięte.`)) {
      return
    }
    void run(() => rejectUser(id), 'Rejestracja została odrzucona.')
  }

  return (
    <>
      <h1>Użytkownicy</h1>
      {message?.type === 'ok' && <SuccessBanner message={message.text} />}
      {message?.type === 'error' && <ErrorBanner message={message.text} />}

      <div className="card">
        <h2>Oczekujące rejestracje</h2>
        {pending.error && <ErrorBanner message={pending.error} />}
        {pending.loading && !pending.data && <Loading />}
        {pending.data && pending.data.length === 0 && <Empty text="Brak oczekujących rejestracji" />}
        {pending.data && pending.data.length > 0 && (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Imię i nazwisko</th>
                  <th>E-mail</th>
                  <th>Pokój</th>
                  <th>Akcje</th>
                </tr>
              </thead>
              <tbody>
                {pending.data.map((u) => (
                  <tr key={u.id}>
                    <td>{u.fullName}</td>
                    <td>{u.email}</td>
                    <td>{u.roomLabel ?? '—'}</td>
                    <td>
                      <div className="actions">
                        <button className="btn" type="button" disabled={busy} onClick={() => handleApprove(u.id)}>
                          Zatwierdź
                        </button>
                        <button
                          className="btn btn-danger"
                          type="button"
                          disabled={busy}
                          onClick={() => handleReject(u.id, u.fullName)}
                        >
                          Odrzuć
                        </button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      <div className="card">
        <h2>Wszyscy użytkownicy</h2>
        {users.error && <ErrorBanner message={users.error} />}
        {users.loading && !users.data && <Loading />}
        {users.data && users.data.length === 0 && <Empty text="Brak użytkowników" />}
        {users.data && users.data.length > 0 && (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Imię i nazwisko</th>
                  <th>E-mail</th>
                  <th>Rola</th>
                  <th>Pokój</th>
                  <th>Status</th>
                </tr>
              </thead>
              <tbody>
                {users.data.map((u) => (
                  <tr key={u.id}>
                    <td>{u.fullName}</td>
                    <td>{u.email}</td>
                    <td>{roleLabels[u.role]}</td>
                    <td>{u.roomLabel ?? '—'}</td>
                    <td>
                      <span className={u.isApproved ? 'badge status-Resolved' : 'badge status-InProgress'}>
                        {u.isApproved ? 'Zatwierdzone' : 'Oczekuje na zatwierdzenie'}
                      </span>
                    </td>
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
