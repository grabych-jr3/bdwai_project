import type {
  Building,
  BuildingCreate,
  Category,
  CategoryCreate,
  Comment,
  CommentCreate,
  ReportFilter,
  ReportSummary,
  TicketCreate,
  TicketDetails,
  TicketFilter,
  TicketListItem,
  TicketReportRow,
  TicketStatus,
  TicketUpdate,
  User,
  UserRole,
} from './types'

const BASE_URL = '/api'

export class ApiError extends Error {
  readonly status: number

  constructor(status: number, message: string) {
    super(message)
    this.name = 'ApiError'
    this.status = status
  }
}

interface ProblemDetails {
  title?: string
  detail?: string
  status?: number
  errors?: Record<string, string[]>
}

function fallbackMessage(status: number): string {
  switch (status) {
    case 400:
      return 'Niepoprawne dane'
    case 404:
      return 'Nie znaleziono'
    case 409:
      return 'Operacja niedozwolona w obecnym stanie'
    case 500:
      return 'Błąd serwera'
    default:
      return `Błąd żądania (${status})`
  }
}

function problemMessage(status: number, problem: ProblemDetails | null): string {
  if (problem?.errors) {
    const messages = Object.values(problem.errors).flat()
    if (messages.length > 0) {
      return messages.join(' ')
    }
  }
  if (problem?.detail) {
    return problem.detail
  }
  if (problem?.title) {
    return problem.title
  }
  return fallbackMessage(status)
}

export function errorMessage(error: unknown): string {
  if (error instanceof Error) {
    return error.message
  }
  return 'Wystąpił nieoczekiwany błąd'
}

function buildQuery(params: Record<string, string | number | undefined>): string {
  const search = new URLSearchParams()
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== '') {
      search.set(key, String(value))
    }
  }
  const text = search.toString()
  return text ? `?${text}` : ''
}

async function request<T>(method: string, path: string, body?: unknown): Promise<T> {
  let response: Response
  try {
    response = await fetch(`${BASE_URL}${path}`, {
      method,
      headers: body === undefined ? { Accept: 'application/json' } : { Accept: 'application/json', 'Content-Type': 'application/json' },
      body: body === undefined ? undefined : JSON.stringify(body),
    })
  } catch {
    throw new ApiError(0, 'Brak połączenia z serwerem')
  }

  if (!response.ok) {
    let problem: ProblemDetails | null = null
    try {
      problem = (await response.json()) as ProblemDetails
    } catch {
      problem = null
    }
    throw new ApiError(response.status, problemMessage(response.status, problem))
  }

  if (response.status === 204) {
    return undefined as T
  }
  return (await response.json()) as T
}

// Users
export const getUsers = (role?: UserRole) =>
  request<User[]>('GET', `/users${buildQuery({ role })}`)

// Buildings
export const getBuildings = () => request<Building[]>('GET', '/buildings')
export const createBuilding = (dto: BuildingCreate) => request<Building>('POST', '/buildings', dto)

// Categories
export const getCategories = () => request<Category[]>('GET', '/categories')
export const createCategory = (dto: CategoryCreate) => request<Category>('POST', '/categories', dto)

// Tickets
export const getTickets = (filter: TicketFilter = {}) =>
  request<TicketListItem[]>(
    'GET',
    `/tickets${buildQuery({
      status: filter.status,
      priority: filter.priority,
      buildingId: filter.buildingId,
      categoryId: filter.categoryId,
      assigneeId: filter.assigneeId,
      reporterId: filter.reporterId,
      search: filter.search?.trim(),
    })}`,
  )
export const getTicket = (id: number) => request<TicketDetails>('GET', `/tickets/${id}`)
export const createTicket = (dto: TicketCreate) => request<TicketDetails>('POST', '/tickets', dto)
export const updateTicket = (id: number, dto: TicketUpdate) =>
  request<TicketDetails>('PUT', `/tickets/${id}`, dto)
export const deleteTicket = (id: number) => request<void>('DELETE', `/tickets/${id}`)
export const changeTicketStatus = (id: number, status: TicketStatus) =>
  request<TicketDetails>('PATCH', `/tickets/${id}/status`, { status })
export const assignTicket = (id: number, staffId: number | null) =>
  request<TicketDetails>('POST', `/tickets/${id}/assign`, { staffId })
export const closeTicket = (id: number) => request<TicketDetails>('POST', `/tickets/${id}/close`)
export const getComments = (id: number) => request<Comment[]>('GET', `/tickets/${id}/comments`)
export const addComment = (id: number, dto: CommentCreate) =>
  request<Comment>('POST', `/tickets/${id}/comments`, dto)

// Reports
export const getReportSummary = () => request<ReportSummary>('GET', '/reports/summary')
export const getReportRows = (filter: ReportFilter = {}) =>
  request<TicketReportRow[]>(
    'GET',
    `/reports/tickets${buildQuery({
      buildingId: filter.buildingId,
      categoryId: filter.categoryId,
      from: filter.from,
      to: filter.to ? `${filter.to}T23:59:59` : undefined,
    })}`,
  )
