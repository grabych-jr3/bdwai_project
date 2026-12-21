import type { TicketPriority, TicketStatus } from '../api/types'
import { labelFor, priorityLabels, statusLabels } from '../labels'

export function StatusBadge({ status }: { status: TicketStatus | string }) {
  return <span className={`badge status-${status}`}>{labelFor(statusLabels, status)}</span>
}

export function PriorityBadge({ priority }: { priority: TicketPriority | string }) {
  return <span className={`badge priority-${priority}`}>{labelFor(priorityLabels, priority)}</span>
}
