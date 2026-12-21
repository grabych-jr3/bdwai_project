export type UserRole = 'Resident' | 'Staff' | 'Admin'
export type TicketStatus = 'New' | 'Assigned' | 'InProgress' | 'Resolved' | 'Closed' | 'Rejected'
export type TicketPriority = 'Low' | 'Medium' | 'Urgent'

export interface User {
  id: number
  fullName: string
  email: string
  role: UserRole
  roomId: number | null
  roomLabel: string | null
  isApproved: boolean
}

export interface RegisterRequest {
  firstName: string
  lastName: string
  email: string
  password: string
  roomId: number
}

export interface RegisterResponse {
  message: string
}

export interface Room {
  id: number
  buildingId: number
  number: string
  floor: number
}

export interface Building {
  id: number
  name: string
  address: string
  rooms: Room[]
}

export interface BuildingCreate {
  name: string
  address: string
}

export interface RoomCreate {
  number: string
  floor: number
}

export interface Category {
  id: number
  name: string
}

export interface CategoryCreate {
  name: string
}

export interface Comment {
  id: number
  authorId: number
  authorName: string
  authorRole: UserRole
  content: string
  createdAt: string
}

export interface CommentCreate {
  content: string
}

export interface LoginRequest {
  email: string
  password: string
}

export interface LoginResponse {
  token: string
  expiresAt: string
  user: User
}

export interface StatusHistoryEntry {
  oldStatus: string | null
  newStatus: string
  changedAt: string
}

export interface TicketListItem {
  id: number
  title: string
  status: TicketStatus
  priority: TicketPriority
  categoryName: string
  buildingName: string
  roomNumber: string
  reporterName: string
  assigneeName: string | null
  createdAt: string
}

export interface TicketDetails {
  id: number
  title: string
  description: string
  status: TicketStatus
  priority: TicketPriority
  categoryId: number
  categoryName: string
  buildingId: number
  buildingName: string
  roomId: number
  roomNumber: string
  reporterId: number
  reporterName: string
  assigneeId: number | null
  assigneeName: string | null
  createdAt: string
  assignedAt: string | null
  resolvedAt: string | null
  closedAt: string | null
  comments: Comment[]
  statusHistory: StatusHistoryEntry[]
}

export type TicketScope = 'mine' | 'available'

export interface TicketFilter {
  /** Staff only: own tasks (default) or tickets free to take. */
  scope?: TicketScope
  status?: TicketStatus | ''
  priority?: TicketPriority | ''
  buildingId?: number | ''
  categoryId?: number | ''
  assigneeId?: number | ''
  reporterId?: number | ''
  search?: string
}

export interface TicketCreate {
  title: string
  description: string
  categoryId: number
  priority: TicketPriority
  /** Required for an administrator (a resident); ignored for residents. */
  reporterId?: number
}

export interface TicketUpdate {
  title: string
  description: string
  categoryId: number
  priority: TicketPriority
}

export interface StatusCount {
  status: string
  count: number
}

export interface BuildingReport {
  buildingName: string
  total: number
  open: number
  closed: number
}

export interface CategoryReport {
  categoryName: string
  total: number
  avgResolutionHours: number | null
}

export interface StaffReport {
  assigneeName: string
  activeCount: number
  doneCount: number
}

export interface ReportSummary {
  totalTickets: number
  byStatus: StatusCount[]
  byBuilding: BuildingReport[]
  byCategory: CategoryReport[]
  byStaff: StaffReport[]
}

export interface TicketReportRow {
  ticketId: number
  title: string
  status: string
  priority: string
  createdAt: string
  resolvedAt: string | null
  closedAt: string | null
  buildingId: number
  buildingName: string
  roomNumber: string
  categoryId: number
  categoryName: string
  reporterName: string
  assigneeId: number | null
  assigneeName: string | null
  resolutionHours: number | null
}

export interface ReportFilter {
  buildingId?: number | ''
  categoryId?: number | ''
  from?: string
  to?: string
}

export interface MonthlyReportRow {
  month: number
  ticketsCreated: number
  ticketsResolved: number
  avgResolutionHours: number | null
  urgentPercent: number
}

export interface MonthlyReport {
  year: number
  months: MonthlyReportRow[]
}

export interface MatrixAxisItem {
  id: number
  name: string
}

export interface MatrixCell {
  buildingId: number
  categoryId: number
  count: number
}

export interface BuildingCategoryMatrix {
  buildings: MatrixAxisItem[]
  categories: MatrixAxisItem[]
  cells: MatrixCell[]
}
