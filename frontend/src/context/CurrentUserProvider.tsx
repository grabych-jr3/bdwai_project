import { useCallback, useEffect, useMemo, useState } from 'react'
import type { ReactNode } from 'react'
import { errorMessage, getUsers } from '../api/client'
import type { User } from '../api/types'
import { CurrentUserContext } from './currentUser'

const STORAGE_KEY = 'dormtickets.currentUserId'

function readStoredId(): number | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY)
    if (raw === null) {
      return null
    }
    const id = Number(raw)
    return Number.isInteger(id) ? id : null
  } catch {
    return null
  }
}

function storeId(id: number): void {
  try {
    localStorage.setItem(STORAGE_KEY, String(id))
  } catch {
    // localStorage may be unavailable; the selection then lasts for this session only.
  }
}

export function CurrentUserProvider({ children }: { children: ReactNode }) {
  const [users, setUsers] = useState<User[]>([])
  const [selectedId, setSelectedId] = useState<number | null>(readStoredId)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    let cancelled = false
    getUsers()
      .then((list) => {
        if (!cancelled) {
          setUsers(list)
          setLoading(false)
        }
      })
      .catch((e: unknown) => {
        if (!cancelled) {
          setError(errorMessage(e))
          setLoading(false)
        }
      })
    return () => {
      cancelled = true
    }
  }, [])

  const selectUser = useCallback((id: number) => {
    setSelectedId(id)
    storeId(id)
  }, [])

  const value = useMemo(() => {
    const user = users.find((u) => u.id === selectedId) ?? null
    return { users, user, loading, error, selectUser }
  }, [users, selectedId, loading, error, selectUser])

  return <CurrentUserContext.Provider value={value}>{children}</CurrentUserContext.Provider>
}
