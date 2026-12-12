/**
 * Scheduling & Session type definitions.
 * Mirrors Aynesil.Application.Features.Scheduling.Dtos.SchedulingDtos
 */
import type { PagedQuery, SortedPageQuery } from './api.types'

// ── Rooms ──────────────────────────────────────────────────────────────────────

export interface RoomDto {
  id: string
  corporationId: string
  campusId: string | null
  campusName: string | null
  roomTypeId?: string
  meetingUrl?: string
  code: string
  name: string
  capacity: number
  isVirtual: boolean
  isActive: boolean
  rowVersion: number
}

export interface RoomListItemDto {
  id: string
  campusId: string | null
  campusName: string | null
  code: string
  name: string
  capacity: number
  isVirtual: boolean
  isActive: boolean
}

export interface RoomListQuery extends PagedQuery {
  campusId?: string
  isActive?: boolean
}

export interface CreateRoomPayload {
  /** Required for physical rooms; must be omitted for virtual rooms. */
  campusId?: string
  code: string
  name: string
  capacity: number
  isVirtual: boolean
}

export interface UpdateRoomPayload {
  code: string
  name: string
  capacity: number
  roomTypeId?: string
  meetingUrl?: string
  rowVersion: number
}

// ── Calendar Entries ───────────────────────────────────────────────────────────

export interface CalendarEntryDto {
  id: string
  corporationId: string
  campusId: string | null
  title: string
  entryType: string
  startsAt: string
  endsAt: string
  isAllDay: boolean
  createdAt: string
  /** Yalnızca oluşturma yanıtında: "planlı seansları iptal et" seçildiyse iptal edilen seans sayısı. */
  cancelledSessionCount?: number
}

export interface CreateCalendarEntryPayload {
  /** Boş = kurum geneli (tüm kampüsler). */
  campusId?: string
  title: string
  entryType: string
  startsAt: string
  endsAt: string
  isAllDay: boolean
  /** Aralıktaki planlı seansları iptal et (gerekçe: kaydın adı). */
  cancelPlannedSessions?: boolean
}

// ── Recurring Schedules ────────────────────────────────────────────────────────

export type RecurrenceFrequency = 'weekly' | 'biweekly' | 'monthly'

export type EducatorRole = 'lead' | 'assistant' | 'observer' | 'supervisor'

/** Mirrors EducatorAssignment / RecurringScheduleEducatorDto on the API. */
export interface RecurringScheduleEducator {
  educatorId: string
  role: EducatorRole
}

/** Mirrors RecurringScheduleDto on the API. Weekdays: 0 = Sunday … 6 = Saturday. */
export interface RecurringScheduleDto {
  id: string
  corporationId: string
  campusId?: string
  studentProgramId?: string
  sessionTypeId?: string
  roomId?: string
  frequency: RecurrenceFrequency
  intervalCount: number
  byWeekday?: number[]
  byMonthday?: number[]
  startTime: string
  durationMinutes: number
  rangeStart: string
  rangeEnd?: string
  maxOccurrences?: number
  isActive: boolean
  createdAt: string
  rowVersion: number
  programServiceId?: string
  educators: RecurringScheduleEducator[]
  /** Üretilen her seansın seans sayısı (V67). */
  unitCount: number
}

/** Mirrors RecurringScheduleListItemDto on the API. */
export interface RecurringScheduleListItemDto {
  id: string
  corporationId: string
  campusId?: string
  sessionTypeId?: string
  frequency: RecurrenceFrequency
  startTime: string
  durationMinutes: number
  rangeStart: string
  rangeEnd?: string
  isActive: boolean
  campusName?: string
  roomId?: string
  roomName?: string
  studentProgramId?: string
  studentFullName?: string
  programName?: string
  programServiceName?: string
  leadEducatorName?: string
  generatedCount: number
  /** 0 = Sunday … 6 = Saturday. */
  byWeekday?: number[]
  unitCount: number
}

export interface RecurringScheduleListQuery extends SortedPageQuery {
  campusId?: string
  isActive?: boolean
}

/** Mirrors CreateRecurringScheduleRequest on the API. Weekdays: 0 = Sunday … 6 = Saturday. */
export interface CreateRecurringSchedulePayload {
  campusId?: string
  studentProgramId?: string
  programServiceId?: string
  educators?: RecurringScheduleEducator[]
  roomId?: string
  sessionTypeId: string
  frequency: RecurrenceFrequency
  intervalCount: number
  byWeekday?: number[]
  byMonthday?: number[]
  /** HH:mm:ss */
  startTime: string
  /** Yalnızca hizmetsiz planda; hizmetli planda süre = unitCount × hizmetin standart süresi. */
  durationMinutes?: number
  /** Hizmetli planda üretilen her seansın seans sayısı. */
  unitCount?: number
  rangeStart: string
  rangeEnd?: string
  maxOccurrences?: number
}

/** Mirrors AddRecurrenceExceptionRequest on the API. */
export interface AddRecurringExceptionPayload {
  /** ISO date (YYYY-MM-DD) for the occurrence being overridden. */
  exceptionDate: string
  /** `skip` | `reschedule` | `cancel`. */
  action: 'skip' | 'reschedule' | 'cancel'
  /** Required when action = 'reschedule'. */
  newStartAt?: string
  reason?: string
}

/** Mirrors BulkGenerateRequest on the API. */
export interface BulkGeneratePayload {
  /** ISO date (YYYY-MM-DD) start of the window. */
  windowStart: string
  /** ISO date (YYYY-MM-DD) end of the window. */
  windowEnd: string
}

export interface BulkCancelPayload {
  /** `YYYY-MM-DD` */
  from: string
  /** `YYYY-MM-DD` (gün dahil) */
  to: string
  reason?: string
}

export interface BulkReassignRoomPayload {
  newRoomId: string
  /** `YYYY-MM-DD`: future sessions from this date are moved (no end date on the backend). */
  from: string
}

// ── Sessions ──────────────────────────────────────────────────────────────────

export interface SessionParticipantDto {
  studentId: string
  studentFullName: string
  role: string
  /** Package credits consumed by this session (deducted automatically on completion) */
  creditsConsumed: number
}

export interface SessionEducatorDto {
  educatorId: string
  educatorFullName: string
  role: string
}

export interface SessionGoalDto {
  studentGoalId: string
  goalStatement: string
  workedOn: boolean
  progressNote?: string
  measuredValue?: number
}

export interface SessionNoteDto {
  id: string
  sessionId: string
  body: string
  parentVisible: boolean
  authoredBy?: string
  authorName?: string
  createdAt: string
  updatedAt: string
  /** Metin son düzenleme zamanı (V55); null = hiç düzenlenmedi. */
  editedAt?: string | null
  /** Notun ilgili olduğu öğrenci (V56); veli portalı yalnızca bu öğrencinin velilerine gösterir. */
  studentId?: string | null
  studentName?: string | null
  rowVersion: number
}

export interface AttendanceDto {
  id: string
  sessionId: string
  studentId: string
  studentFullName: string
  status: string
  reasonId?: string
  reasonLabel?: string
  minutesAttended?: number
  note?: string
  recordedAt: string
  recordedBy?: string
  recordedByName?: string
}

export interface SessionDto {
  id: string
  corporationId: string
  campusId: string | null
  campusName?: string
  roomId?: string
  roomName?: string
  sessionTypeId: string
  sessionTypeName?: string
  recurringScheduleId?: string
  programServiceId?: string
  programServiceName?: string
  /** Seans sayısı: kredi bu kadar düşer (V67). */
  unitCount: number
  title: string | null
  startsAt: string
  endsAt: string
  status: string
  isMakeup: boolean
  participants: SessionParticipantDto[]
  educators: SessionEducatorDto[]
  goals: SessionGoalDto[]
  notes: SessionNoteDto[]
  attendances: AttendanceDto[]
  rowVersion: number
}

export interface SessionListItemDto {
  id: string
  campusId: string | null
  campusName?: string
  roomName?: string
  sessionTypeId: string
  sessionTypeName?: string
  title: string | null
  startsAt: string
  endsAt: string
  status: string
  isMakeup: boolean
  participantCount: number
  educatorCount: number
  programServiceId?: string
  unitCount: number
}

export interface SessionListQuery extends PagedQuery {
  /** Yalnızca bu öğrencinin katılımcı olduğu seanslar. */
  studentId?: string
  campusId?: string
  roomId?: string
  sessionTypeId?: string
  status?: string
  from?: string
  to?: string
  isMakeup?: boolean
}

/** Mirrors ScheduleSessionRequest on the API. */
export interface CreateSessionPayload {
  sessionTypeId: string
  startsAt: string
  /** Yalnızca hizmetsiz seansta; hizmetli seansta bitiş = başlangıç + unitCount × hizmetin standart süresi. */
  endsAt?: string
  /** Hizmetli seansın seans sayısı (varsayılan 1). */
  unitCount?: number
  campusId?: string
  roomId?: string
  recurringScheduleId?: string
  programServiceId?: string
  title?: string
  isMakeup: boolean
  participantStudentIds: string[]
  educatorAssignments: RecurringScheduleEducator[]
}

export interface RescheduleSessionPayload {
  newStartsAt: string
  /** Hizmetli seansta gönderilmez: süre korunur. */
  newEndsAt?: string
  roomId?: string
  rowVersion: number
}

export interface CompleteSessionPayload {
  rowVersion: number
}

export interface CancelSessionPayload {
  reason?: string
  rowVersion: number
}

export interface AddParticipantPayload {
  studentId: string
  role?: string
}

export interface AddEducatorPayload {
  educatorId: string
  role?: string
}

export interface UpdateSessionGoalPayload {
  workedOn: boolean
  progressNote?: string
  measuredValue?: number
}

export interface CreateSessionNotePayload {
  body: string
  parentVisible: boolean
  /** Grup seansında veliye görünür not için zorunlu; tek öğrencili seansta sunucu otomatik doldurur. */
  studentId?: string | null
}

export interface UpdateSessionNotePayload {
  body: string
  parentVisible: boolean
  studentId?: string | null
  rowVersion: number
}

// ── Attendance ────────────────────────────────────────────────────────────────

export interface AttendanceSummaryDto {
  studentId: string
  studentFullName: string
  totalSessions: number
  presentCount: number
  absentCount: number
  lateCount: number
  excusedCount: number
  leftEarlyCount: number
  attendanceRate: number
}

export interface RecordAttendancePayload {
  studentId: string
  status: string
  reasonId?: string
  minutesAttended?: number
  note?: string
}

export interface BulkAttendancePayload {
  entries: RecordAttendancePayload[]
}

export interface StudentAttendanceQuery extends SortedPageQuery {
  from?: string
  to?: string
}

// ── Makeup Requests ────────────────────────────────────────────────────────────
// Mirrors Aynesil.Application.Features.Scheduling.Dtos.MakeupRequestDto.

export interface MakeupRequestDto {
  id: string
  corporationId: string
  studentId: string
  studentFullName: string
  missedSessionId?: string
  missedReasonId?: string
  /** `requested` | `approved` | `scheduled` | `completed` | `rejected` | `expired`. */
  status: string
  requestedBy?: string
  requestedAt: string
  makeupSessionId?: string
  completedAt?: string
  expiresOn?: string
  note?: string
  updatedAt: string
  rowVersion: number
}

/** Mirrors MakeupRequestListItemDto on the API. */
export interface MakeupRequestListItemDto {
  id: string
  studentId: string
  studentFullName: string
  missedSessionId?: string
  status: string
  requestedAt: string
  expiresOn?: string
  /** Kaçırılan seansın başlangıcı (seans silinmiş ya da yoksa null). */
  missedSessionStartsAt?: string | null
}

export interface MakeupRequestListQuery extends SortedPageQuery {
  studentId?: string
  status?: string
}

export interface CreateMakeupRequestPayload {
  studentId: string
  missedSessionId?: string
  missedReasonId?: string
  note?: string
  expiresOn?: string
}

export interface ApproveMakeupRequestPayload {
  rowVersion: number
}

export interface RejectMakeupRequestPayload {
  note?: string
  rowVersion: number
}

export interface AssignMakeupSessionPayload {
  makeupSessionId: string
  rowVersion: number
}

// ── Calendar Views ────────────────────────────────────────────────────────────
// School and campus calendars return `CalendarViewDto` ({ sessions, entries });
// room / educator / student calendars return `SessionListItemDto[]`.

export interface CalendarViewDto {
  sessions: SessionListItemDto[]
  entries: CalendarEntryDto[]
}

/**
 * Normalised calendar event used by the Vue calendar UI.
 * Built client-side from the raw API responses — not a backend DTO.
 */
export interface CalendarEventDto {
  id: string
  title: string
  start: string
  end: string
  type: 'session' | 'calendar_entry'
  /** Yalnızca `calendar_entry`: holiday | closure | event | term_break */
  entryType?: string
  isAllDay?: boolean
  status?: string
  roomName?: string
  participantCount?: number
  isMakeup?: boolean
}

export interface CalendarQuery {
  from: string
  to: string
}

// ── Bulk Operation Result ──────────────────────────────────────────────────────

export interface BulkOperationResultDto {
  affectedCount: number
  message: string
  roomConflictSkipped: number
  educatorConflictSkipped: number
  /** Tatil / kapalı gün kaydına denk geldiği için atlanan tarih sayısı (yalnızca seans üretiminde). */
  closureSkipped: number
}

// ── Conflict Check ─────────────────────────────────────────────────────────────

export interface ConflictCheckDto {
  hasRoomConflict: boolean
  hasEducatorConflict: boolean
  conflictingSessionId?: string | null
  conflictingEducatorId?: string | null
}
