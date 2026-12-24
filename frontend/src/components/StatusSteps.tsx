import type { StatusHistoryEntry, TicketStatus } from '../api/types'
import { formatShortDate, labelFor, statusLabels } from '../labels'
import { Icon } from './Icon'

const STANDARD_ORDER: TicketStatus[] = ['New', 'Assigned', 'InProgress', 'Resolved', 'Closed']

type StepState = 'done' | 'current' | 'rejected' | 'upcoming'

interface Step {
  status: string
  date: string | null
  state: StepState
}

function buildSteps(history: StatusHistoryEntry[], status: TicketStatus, createdAt: string): Step[] {
  // The sort is stable, so entries with equal timestamps keep the order returned by the API.
  const chronological = [...history].sort((a, b) => new Date(a.changedAt).getTime() - new Date(b.changedAt).getTime())

  // Each status appears once, with the date of its latest occurrence (e.g. after reassignment).
  const reached = new Map<string, string>()
  for (const entry of chronological) {
    reached.delete(entry.newStatus)
    reached.set(entry.newStatus, entry.changedAt)
  }
  if (reached.size === 0) {
    reached.set(status, createdAt)
  }

  const path = [...reached]
  const steps: Step[] = path.map(([name, date], index) => {
    const isLast = index === path.length - 1
    return { status: name, date, state: name === 'Rejected' ? 'rejected' : isLast ? 'current' : 'done' }
  })

  const last = path[path.length - 1][0]
  if (last !== 'Rejected') {
    const position = STANDARD_ORDER.indexOf(last as TicketStatus)
    for (const next of STANDARD_ORDER.slice(position + 1)) {
      if (!reached.has(next)) {
        steps.push({ status: next, date: null, state: 'upcoming' })
      }
    }
  }
  return steps
}

interface StatusStepsProps {
  history: StatusHistoryEntry[]
  status: TicketStatus
  createdAt: string
}

export function StatusSteps({ history, status, createdAt }: StatusStepsProps) {
  const steps = buildSteps(history, status, createdAt)

  return (
    <ol className="status-steps">
      {steps.map((step, index) => (
        <li key={step.status} aria-current={step.state === 'current' || step.state === 'rejected' ? 'step' : undefined}>
          {index > 0 && <Icon name="chevron" size={16} />}
          <span className={`step step-${step.state}`}>
            {step.state === 'done' && <Icon name="check" size={16} />}
            <span className="step-text">
              <span>{labelFor(statusLabels, step.status)}</span>
              {step.date && <span className="step-date">{formatShortDate(step.date)}</span>}
            </span>
          </span>
        </li>
      ))}
    </ol>
  )
}
