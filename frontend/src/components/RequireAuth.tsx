import type { ReactNode } from 'react'
import { Navigate, useLocation } from 'react-router-dom'
import { useAuth } from '../context/auth'
import { Loading } from './Feedback'

export function RequireAuth({ children }: { children: ReactNode }) {
  const { user, validating } = useAuth()
  const location = useLocation()

  if (validating) {
    return <Loading text="Sprawdzanie sesji…" />
  }
  if (!user) {
    return <Navigate to="/login" replace state={{ from: location.pathname }} />
  }
  return <>{children}</>
}
