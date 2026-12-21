import type {
  Building,
  BuildingCategoryMatrix,
  BuildingCreate,
  Category,
  CategoryCreate,
  Comment,
  CommentCreate,
  LoginResponse,
  MonthlyReport,
  ReportFilter,
  RegisterRequest,
  RegisterResponse,
  ReportSummary,
  Room,
  RoomCreate,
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

export const SESSION_EXPIRED_MESSAGE = 'Sesja wygasła – zaloguj się ponownie'
export const FORBIDDEN_MESSAGE = 'Brak uprawnień do tej operacji'

let authToken: string | null = null
let unauthorizedHandler: (() => void) | null = null

/** Sets the JWT sent as the Bearer token with every request (null removes it). */
export function setAuthToken(token: string | null): void {
  authToken = token
}

/** Called when a request made with a token is answered with 401 (expired or invalid session). */
export function setUnauthorizedHandler(handler: (() => void) | null): void {
  unauthorizedHandler = handler
}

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
    case 401:
      return 'Nieprawidłowe dane logowania'
    case 403:
      return FORBIDDEN_MESSAGE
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

interface RequestOptions {
  /** When false, a 401 is reported to the caller only (used by the login call). */
  handleUnauthorized?: boolean
  /** When true, a 403 keeps the message sent by the API (e.g. "account awaiting approval"). */
  keepForbiddenDetail?: boolean
}

async function request<T>(
  method: string,
  path: string,
  body?: unknown,
  { handleUnauthorized = true, keepForbiddenDetail = false }: RequestOptions = {},
): Promise<T> {
  const headers: Record<string, string> = { Accept: 'application/json' }
  if (body !== undefined) {
    headers['Content-Type'] = 'application/json'
  }
  if (authToken) {
    headers.Authorization = `Bearer ${authToken}`
  }

  let response: Response
  try {
    response = await fetch(`${BASE_URL}${path}`, {
      method,
      headers,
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
    if (response.status === 401 && handleUnauthorized && authToken) {
      unauthorizedHandler?.()
      throw new ApiError(401, SESSION_EXPIRED_MESSAGE)
    }
    if (response.status === 403 && !keepForbiddenDetail) {
      throw new ApiError(403, FORBIDDEN_MESSAGE)
    }
    throw new ApiError(response.status, problemMessage(response.status, problem))
  }

  if (response.status === 204) {
    return undefined as T
  }
  return (await response.json()) as T
}

// Auth
export const login = (email: string, password: string) =>
  request<LoginResponse>('POST', '/auth/login', { email, password }, { handleUnauthorized: false, keepForbiddenDetail: true })
export const register = (dto: RegisterRequest) =>
  request<RegisterResponse>('POST', '/auth/register', dto, { handleUnauthorized: false })
export const getMe = () => request<User>('GET', '/auth/me', undefined, { handleUnauthorized: false })

// Users (administrator only)
export const getUsers = (role?: UserRole) =>
  request<User[]>('GET', `/users${buildQuery({ role })}`)

export const getPendingUsers = () => request<User[]>('GET', '/users/pending')
export const approveUser = (id: number) => request<void>('POST', `/users/${id}/approve`)
export const rejectUser = (id: number) => request<void>('DELETE', `/users/${id}/reject`)

// Buildings
export const getBuildings = () => request<Building[]>('GET', '/buildings')
export const createBuilding = (dto: BuildingCreate) => request<Building>('POST', '/buildings', dto)

export const deleteBuilding = (id: number) => request<void>('DELETE', `/buildings/${id}`)
export const createRoom = (buildingId: number, dto: RoomCreate) =>
  request<Room>('POST', `/buildings/${buildingId}/rooms`, dto)
export const deleteRoom = (id: number) => request<void>('DELETE', `/rooms/${id}`)

// Categories
export const getCategories = () => request<Category[]>('GET', '/categories')
export const createCategory = (dto: CategoryCreate) => request<Category>('POST', '/categories', dto)

// Tickets
export const getTickets = (filter: TicketFilter = {}) =>
  request<TicketListItem[]>(
    'GET',
    `/tickets${buildQuery({
      scope: filter.scope,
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
export const takeTicket = (id: number) => request<TicketDetails>('POST', `/tickets/${id}/take`)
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
export const getMonthlyReport = (year: number) =>
  request<MonthlyReport>('GET', `/reports/monthly${buildQuery({ year })}`)
export const getBuildingCategoryMatrix = () =>
  request<BuildingCategoryMatrix>('GET', '/reports/matrix')
