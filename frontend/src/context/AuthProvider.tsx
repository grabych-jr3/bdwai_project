import { useCallback, useEffect, useMemo, useState } from 'react'
import type { ReactNode } from 'react'
import { ApiError, SESSION_EXPIRED_MESSAGE, getMe, login as loginRequest, setAuthToken, setUnauthorizedHandler } from '../api/client'
import type { User } from '../api/types'
import { AuthContext } from './auth'

const STORAGE_KEY = 'dormtickets.session'

interface Session {
  token: string
  expiresAt: string
  user: User
}

function isExpired(expiresAt: string): boolean {
  // The API returns UTC timestamps, possibly without a zone suffix.
  const hasZone = /(Z|[+-]\d{2}:?\d{2})$/.test(expiresAt)
  const time = new Date(hasZone ? expiresAt : `${expiresAt}Z`).getTime()
  return Number.isNaN(time) || time <= Date.now()
}

function readSession(): Session | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY)
    if (raw === null) {
      return null
    }
    const parsed = JSON.parse(raw) as Partial<Session>
    if (typeof parsed.token !== 'string' || typeof parsed.expiresAt !== 'string' || !parsed.user) {
      return null
    }
    if (isExpired(parsed.expiresAt)) {
      localStorage.removeItem(STORAGE_KEY)
      return null
    }
    return { token: parsed.token, expiresAt: parsed.expiresAt, user: parsed.user }
  } catch {
    return null
  }
}

function writeSession(session: Session | null): void {
  try {
    if (session) {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(session))
    } else {
      localStorage.removeItem(STORAGE_KEY)
    }
  } catch {
    // localStorage may be unavailable; the session then lasts until the page is closed.
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [stored] = useState<Session | null>(readSession)
  const [session, setSession] = useState<Session | null>(null)
  const [validating, setValidating] = useState(stored !== null)
  const [notice, setNotice] = useState<string | null>(null)

  const clear = useCallback(() => {
    setAuthToken(null)
    writeSession(null)
    setSession(null)
  }, [])

  // Verify a stored session with /api/auth/me before the app uses it.
  useEffect(() => {
    if (!stored) {
      return
    }
    let cancelled = false
    setAuthToken(stored.token)
    getMe()
      .then((user) => {
        if (cancelled) {
          return
        }
        const next = { ...stored, user }
        writeSession(next)
        setSession(next)
        setValidating(false)
      })
      .catch((e: unknown) => {
        if (cancelled) {
          return
        }
        if (e instanceof ApiError && e.status === 0) {
          // Server unreachable: keep the stored session, requests will report the problem.
          setSession(stored)
        } else {
          setAuthToken(null)
          writeSession(null)
        }
        setValidating(false)
      })
    return () => {
      cancelled = true
    }
  }, [stored])

  // A 401 on any later request means the token expired or was rejected.
  useEffect(() => {
    setUnauthorizedHandler(() => {
      clear()
      setNotice(SESSION_EXPIRED_MESSAGE)
    })
    return () => setUnauthorizedHandler(null)
  }, [clear])

  const login = useCallback(async (email: string, password: string) => {
    const response = await loginRequest(email, password)
    const next = { token: response.token, expiresAt: response.expiresAt, user: response.user }
    setAuthToken(next.token)
    writeSession(next)
    setNotice(null)
    setSession(next)
  }, [])

  const logout = useCallback(() => {
    clear()
    setNotice(null)
  }, [clear])

  const value = useMemo(
    () => ({ user: session?.user ?? null, validating, notice, login, logout }),
    [session, validating, notice, login, logout],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
