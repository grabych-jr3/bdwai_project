import { createContext, useContext } from 'react'
import type { User } from '../api/types'

export interface CurrentUserState {
  users: User[]
  user: User | null
  loading: boolean
  error: string | null
  selectUser: (id: number) => void
}

export const CurrentUserContext = createContext<CurrentUserState | null>(null)

export function useCurrentUser(): CurrentUserState {
  const value = useContext(CurrentUserContext)
  if (!value) {
    throw new Error('useCurrentUser must be used inside CurrentUserProvider')
  }
  return value
}
