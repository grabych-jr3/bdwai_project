import { useState } from 'react'
import type { FormEvent } from 'react'
import {
  createBuilding,
  createCategory,
  createRoom,
  deleteBuilding,
  deleteRoom,
  errorMessage,
  getBuildings,
  getCategories,
} from '../api/client'
import type { Building } from '../api/types'
import { ActionMenu } from '../components/ActionMenu'
import { Empty, ErrorBanner, Loading, SuccessBanner } from '../components/Feedback'
import { useLoad } from '../hooks/useLoad'

const loadBuildings = () => getBuildings()
const loadCategories = () => getCategories()

function RoomAdder({ building, busy, onAdd }: { building: Building; busy: boolean; onAdd: (number: string, floor: number) => Promise<boolean> }) {
  const [number, setNumber] = useState('')
  const [floor, setFloor] = useState('0')

  async function submit(event: FormEvent) {
    event.preventDefault()
    if (await onAdd(number, Number(floor))) {
      setNumber('')
    }
  }

  return (
    <form className="actions" onSubmit={submit}>
      <input
        aria-label={`Numer pokoju w budynku ${building.name}`}
        placeholder="Numer"
        value={number}
        onChange={(e) => setNumber(e.target.value)}
        maxLength={10}
        size={8}
      />
      <input
        aria-label={`Piętro pokoju w budynku ${building.name}`}
        type="number"
        min={0}
        max={30}
        value={floor}
        onChange={(e) => setFloor(e.target.value)}
        style={{ width: '5rem' }}
      />
      <button className="btn btn-secondary" type="submit" disabled={busy}>
        Dodaj pokój
      </button>
    </form>
  )
}

export function DictionariesPage() {
  const buildings = useLoad(loadBuildings)
  const categories = useLoad(loadCategories)

  const [buildingName, setBuildingName] = useState('')
  const [buildingAddress, setBuildingAddress] = useState('')
  const [categoryName, setCategoryName] = useState('')
  const [message, setMessage] = useState<{ type: 'ok' | 'error'; text: string } | null>(null)
  const [busy, setBusy] = useState(false)

  async function handleBuilding(event: FormEvent) {
    event.preventDefault()
    const name = buildingName.trim()
    const address = buildingAddress.trim()
    if (name.length < 2 || name.length > 100) {
      setMessage({ type: 'error', text: 'Nazwa budynku musi mieć od 2 do 100 znaków.' })
      return
    }
    if (address.length < 5 || address.length > 200) {
      setMessage({ type: 'error', text: 'Adres musi mieć od 5 do 200 znaków.' })
      return
    }
    setBusy(true)
    try {
      await createBuilding({ name, address })
      setBuildingName('')
      setBuildingAddress('')
      setMessage({ type: 'ok', text: 'Dodano budynek.' })
      buildings.reload()
    } catch (e) {
      setMessage({ type: 'error', text: errorMessage(e) })
    } finally {
      setBusy(false)
    }
  }

  async function run(action: () => Promise<void>, success: string, after: () => void): Promise<boolean> {
    setBusy(true)
    try {
      await action()
      setMessage({ type: 'ok', text: success })
      after()
      return true
    } catch (e) {
      setMessage({ type: 'error', text: errorMessage(e) })
      return false
    } finally {
      setBusy(false)
    }
  }

  function handleDeleteBuilding(building: Building) {
    if (!window.confirm(`Czy na pewno usunąć budynek „${building.name}” wraz z jego pokojami?`)) {
      return
    }
    void run(() => deleteBuilding(building.id), 'Usunięto budynek.', buildings.reload)
  }

  function handleDeleteRoom(id: number, number: string) {
    if (!window.confirm(`Czy na pewno usunąć pokój ${number}?`)) {
      return
    }
    void run(() => deleteRoom(id), 'Usunięto pokój.', buildings.reload)
  }

  function handleAddRoom(building: Building, number: string, floor: number): Promise<boolean> {
    const trimmed = number.trim()
    if (trimmed.length < 1 || trimmed.length > 10) {
      setMessage({ type: 'error', text: 'Numer pokoju musi mieć od 1 do 10 znaków.' })
      return Promise.resolve(false)
    }
    if (!Number.isInteger(floor) || floor < 0 || floor > 30) {
      setMessage({ type: 'error', text: 'Piętro musi mieścić się w przedziale 0–30.' })
      return Promise.resolve(false)
    }
    return run(() => createRoom(building.id, { number: trimmed, floor }).then(() => undefined), 'Dodano pokój.', buildings.reload)
  }

  async function handleCategory(event: FormEvent) {
    event.preventDefault()
    const name = categoryName.trim()
    if (name.length < 2 || name.length > 50) {
      setMessage({ type: 'error', text: 'Nazwa kategorii musi mieć od 2 do 50 znaków.' })
      return
    }
    setBusy(true)
    try {
      await createCategory({ name })
      setCategoryName('')
      setMessage({ type: 'ok', text: 'Dodano kategorię.' })
      categories.reload()
    } catch (e) {
      setMessage({ type: 'error', text: errorMessage(e) })
    } finally {
      setBusy(false)
    }
  }

  return (
    <>
      <h1>Słowniki</h1>
      {message?.type === 'ok' && <SuccessBanner message={message.text} />}
      {message?.type === 'error' && <ErrorBanner message={message.text} />}

      <div className="grid-2">
        <div>
          <div className="card">
            <h2>Budynki</h2>
            {buildings.error && <ErrorBanner message={buildings.error} />}
            {buildings.loading && !buildings.data && <Loading />}
            {buildings.data && buildings.data.length === 0 && <Empty text="Brak budynków" />}
            {buildings.data?.map((b) => (
              <div key={b.id} className="comment">
                <div className="building-head">
                  <div>
                    <strong>{b.name}</strong> <span className="muted">— {b.address}</span>
                  </div>
                  <ActionMenu
                    disabled={busy}
                    items={[{ label: 'Usuń budynek', danger: true, onClick: () => handleDeleteBuilding(b) }]}
                  />
                </div>
                <div className="muted">Pokoje ({b.rooms.length}):</div>
                {b.rooms.length === 0 && <div className="muted">—</div>}
                <ul className="room-list">
                  {b.rooms.map((r) => (
                    <li key={r.id} className="room-row">
                      <span>
                        {r.number} <span className="muted">(piętro {r.floor})</span>
                      </span>
                      <button
                        className="icon-btn icon-btn-danger"
                        type="button"
                        disabled={busy}
                        aria-label={`Usuń pokój ${r.number}`}
                        title="Usuń pokój"
                        onClick={() => handleDeleteRoom(r.id, r.number)}
                      >
                        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
                          <path d="M3 6h18" />
                          <path d="M8 6V4h8v2" />
                          <path d="M19 6l-1 14H6L5 6" />
                          <path d="M10 11v6M14 11v6" />
                        </svg>
                      </button>
                    </li>
                  ))}
                </ul>
                <RoomAdder building={b} busy={busy} onAdd={(number, floor) => handleAddRoom(b, number, floor)} />
              </div>
            ))}
          </div>
          <form className="card form" onSubmit={handleBuilding}>
            <h2>Dodaj budynek</h2>
            <label className="field">
              Nazwa
              <input value={buildingName} onChange={(e) => setBuildingName(e.target.value)} maxLength={100} />
            </label>
            <label className="field">
              Adres
              <input value={buildingAddress} onChange={(e) => setBuildingAddress(e.target.value)} maxLength={200} />
            </label>
            <div>
              <button className="btn" type="submit" disabled={busy}>
                Dodaj budynek
              </button>
            </div>
          </form>
        </div>

        <div>
          <div className="card">
            <h2>Kategorie</h2>
            {categories.error && <ErrorBanner message={categories.error} />}
            {categories.loading && !categories.data && <Loading />}
            {categories.data && categories.data.length === 0 && <Empty text="Brak kategorii" />}
            <ul className="list">
              {categories.data?.map((c) => <li key={c.id}>{c.name}</li>)}
            </ul>
          </div>
          <form className="card form" onSubmit={handleCategory}>
            <h2>Dodaj kategorię</h2>
            <label className="field">
              Nazwa
              <input value={categoryName} onChange={(e) => setCategoryName(e.target.value)} maxLength={50} />
            </label>
            <div>
              <button className="btn" type="submit" disabled={busy}>
                Dodaj kategorię
              </button>
            </div>
          </form>
        </div>
      </div>
    </>
  )
}
