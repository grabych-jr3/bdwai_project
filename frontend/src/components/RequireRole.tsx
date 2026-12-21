import type { ReactNode } from 'react'
import type { UserRole } from '../api/types'
import { useCurrentUser } from '../context/currentUser'
import { ErrorBanner, Loading } from './Feedback'

export function RequireRole({ roles, children }: { roles: UserRole[]; children: ReactNode }) {
  const { user, loading } = useCurrentUser()

  if (loading) {
    return <Loading />
  }
  if (!user) {
    return <p className="empty">Wybierz użytkownika w nagłówku, aby kontynuować.</p>
  }
  if (!roles.includes(user.role)) {
    return <ErrorBanner message="Brak dostępu do tej strony dla wybranej roli." />
  }
  return <>{children}</>
}
