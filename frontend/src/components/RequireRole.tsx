import type { ReactNode } from 'react'
import type { UserRole } from '../api/types'
import { useAuth } from '../context/auth'
import { ErrorBanner } from './Feedback'

export function RequireRole({ roles, children }: { roles: UserRole[]; children: ReactNode }) {
  const { user } = useAuth()

  if (!user || !roles.includes(user.role)) {
    return <ErrorBanner message="Brak uprawnień do tej strony." />
  }
  return <>{children}</>
}
