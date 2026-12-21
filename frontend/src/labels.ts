import type { TicketPriority, TicketStatus, UserRole } from './api/types'

export const roleLabels: Record<UserRole, string> = {
  Resident: 'Mieszkaniec',
  Staff: 'Pracownik',
  Admin: 'Administrator',
}

export const statusLabels: Record<TicketStatus, string> = {
  New: 'Nowe',
  Assigned: 'Przypisane',
  InProgress: 'W realizacji',
  Resolved: 'Rozwiązane',
  Closed: 'Zamknięte',
  Rejected: 'Odrzucone',
}

export const priorityLabels: Record<TicketPriority, string> = {
  Low: 'Niski',
  Medium: 'Średni',
  Urgent: 'Pilny',
}

export const statusOptions = Object.keys(statusLabels) as TicketStatus[]
export const priorityOptions = Object.keys(priorityLabels) as TicketPriority[]

/** Translates a status/priority name coming from the API as a plain string. */
export function labelFor(labels: Record<string, string>, value: string): string {
  return labels[value] ?? value
}

export function formatDate(value: string | null): string {
  if (!value) {
    return '—'
  }
  // The API returns UTC timestamps without a time zone suffix.
  const hasZone = /(Z|[+-]\d{2}:?\d{2})$/.test(value)
  const date = new Date(hasZone ? value : `${value}Z`)
  if (Number.isNaN(date.getTime())) {
    return value
  }
  return date.toLocaleString('pl-PL', { dateStyle: 'short', timeStyle: 'short' })
}

export function formatHours(value: number | null): string {
  return value === null ? '—' : `${value.toLocaleString('pl-PL', { maximumFractionDigits: 1 })} h`
}
