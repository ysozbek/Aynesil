<script setup lang="ts">
import { ref, reactive, watch, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { useMakeupSessionStore } from '@/stores/makeupSession.store'
import { usePermission } from '@/composables/usePermission'
import DataTable from '@/components/shared/DataTable.vue'
import Pagination from '@/components/shared/Pagination.vue'
import PageHeader from '@/components/shared/PageHeader.vue'
import ConfirmModal from '@/components/shared/ConfirmModal.vue'
import FormModal from '@/components/shared/FormModal.vue'
import StudentPicker from '@/components/pickers/StudentPicker.vue'
import type { Column } from '@/components/shared/DataTable.vue'
import StatusBadge from '@/components/shared/StatusBadge.vue'
import { schedulingService } from '@/services/scheduling.service'
import { endOfDayIso, startOfDayIso, toLocalDateString } from '@/utils/datetime'
import type { MakeupRequestListItemDto, SessionListItemDto } from '@/types/scheduling.types'
import { Permissions } from '@/constants/permissions'
import DateInput from '@/components/shared/DateInput.vue'

const { t } = useI18n()
const router = useRouter()
const store = useMakeupSessionStore()
const { can } = usePermission()

const query = reactive({
  studentId: '',
  status: '',
  page: 1,
  pageSize: 20,
})

watch(() => [query.status, query.studentId, query.page], () => loadList())
onMounted(loadList)

async function loadList() {
  await store.fetchMakeupRequests({
    status: query.status || undefined,
    studentId: query.studentId || undefined,
    page: query.page,
    pageSize: query.pageSize,
  })
}

// Backend list DTO: id, studentId, studentFullName, missedSessionId, status,
// requestedAt, expiresOn. (see Aynesil.Application.Features.Scheduling.Dtos)
const columns: Column<MakeupRequestListItemDto>[] = [
  { key: 'studentFullName', label: t('student.fullName') },
  { key: 'missedSessionId', label: t('scheduling.makeup.missedSession') },
  { key: 'status', label: t('common.status'), width: '110px' },
  { key: 'expiresOn', label: t('scheduling.makeup.expiresOn'), width: '110px' },
  { key: 'requestedAt', label: t('scheduling.makeup.requestedAt'), sortable: true, width: '120px' },
]

function formatDate(val: unknown): string {
  if (!val) return '—'
  return new Date(String(val)).toLocaleDateString('tr-TR')
}

// Backend status values: `requested`, `approved`, `scheduled`, `completed`,
// `rejected`, `expired` (MakeupRequest domain + db/layer2_sped/06_scheduling.sql).
// ── Create ────────────────────────────────────────────────────────────────────
// The audit found no `/scheduling/makeup-requests/new` route; create inline.
const showCreate = ref(false)
const createForm = reactive({
  studentId: '',
  missedSessionId: '',
  note: '',
  expiresOn: '',
})
const createError = ref('')

// Kaçırılan seans: seçilen öğrencinin son 90 gündeki (bugüne kadar) seansları.
const missedSessionOptions = ref<SessionListItemDto[]>([])
const missedSessionsLoading = ref(false)
let missedSeq = 0

watch(() => createForm.studentId, async (studentId) => {
  createForm.missedSessionId = ''
  missedSessionOptions.value = []
  if (!studentId) return
  const seq = ++missedSeq
  missedSessionsLoading.value = true
  try {
    const from = new Date()
    from.setDate(from.getDate() - 90)
    const res = await schedulingService.getStudentCalendar(studentId, {
      from: startOfDayIso(toLocalDateString(from)),
      to: endOfDayIso(toLocalDateString(new Date())),
    })
    if (seq === missedSeq && res.success && res.data) {
      missedSessionOptions.value = [...res.data].sort((a, b) => b.startsAt.localeCompare(a.startsAt))
    }
  } catch {
    if (seq === missedSeq) missedSessionOptions.value = []
  } finally {
    if (seq === missedSeq) missedSessionsLoading.value = false
  }
})

function openCreate() {
  createForm.studentId = query.studentId || ''
  createForm.missedSessionId = ''
  createForm.note = ''
  createForm.expiresOn = ''
  createError.value = ''
  showCreate.value = true
}

async function submitCreate() {
  if (!createForm.studentId) {
    createError.value = t('validation.required', { field: t('student.fullName') })
    return
  }
  try {
    await store.createMakeupRequest({
      studentId: createForm.studentId,
      missedSessionId: createForm.missedSessionId || undefined,
      note: createForm.note || undefined,
      expiresOn: createForm.expiresOn || undefined,
    })
    showCreate.value = false
    await loadList()
  } catch (e: unknown) {
    createError.value = (e as Error).message
  }
}

// Quick approve modal
const approveTarget = ref<MakeupRequestListItemDto | null>(null)
const approveLoading = ref(false)

async function doApprove() {
  if (!approveTarget.value) return
  approveLoading.value = true
  // Load the full DTO so we can send the current rowVersion.
  await store.fetchMakeupRequest(approveTarget.value.id)
  try {
    await store.approveRequest(approveTarget.value.id, {
      rowVersion: store.currentRequest!.rowVersion,
    })
    approveTarget.value = null
    await loadList()
  } finally {
    approveLoading.value = false
  }
}

// ── Telafi seansı ata (onaylı talep) ─────────────────────────────────────────
// Seans, öğrencinin takviminden seçilir (backend, seansın katılımcıları arasında öğrenci yoksa reddeder).
const assignTarget = ref<MakeupRequestListItemDto | null>(null)
const assignSessions = ref<SessionListItemDto[]>([])
const assignSessionId = ref('')
const assignError = ref('')
const assignLoadingSessions = ref(false)

async function openAssign(row: MakeupRequestListItemDto) {
  assignTarget.value = row
  assignSessionId.value = ''
  assignError.value = ''
  assignSessions.value = []
  assignLoadingSessions.value = true
  try {
    const from = new Date()
    const to = new Date()
    to.setDate(to.getDate() + 90)
    const res = await schedulingService.getStudentCalendar(row.studentId, {
      from: startOfDayIso(toLocalDateString(from)),
      to: endOfDayIso(toLocalDateString(to)),
    })
    // Telafi, kaçırılan seansın hizmetini ve seans sayısını devralır (V67): yalnızca uyan seanslar listelenir.
    let missedService: { programServiceId?: string; unitCount: number } | null = null
    if (row.missedSessionId) {
      const m = await schedulingService.getSession(row.missedSessionId)
      if (m.success && m.data?.programServiceId) missedService = { programServiceId: m.data.programServiceId, unitCount: m.data.unitCount }
    }
    if (res.success && res.data) {
      assignSessions.value = res.data
        .filter((s) => !missedService || (s.programServiceId === missedService.programServiceId && s.unitCount === missedService.unitCount))
        .filter((s) => s.id !== row.missedSessionId && (s.status === 'scheduled' || s.status === 'rescheduled'))
        .sort((a, b) => Number(b.isMakeup) - Number(a.isMakeup) || a.startsAt.localeCompare(b.startsAt))
    }
  } catch (e: unknown) {
    assignError.value = (e as Error).message
  } finally {
    assignLoadingSessions.value = false
  }
}

async function doAssign() {
  if (!assignTarget.value) return
  if (!assignSessionId.value) { assignError.value = t('scheduling.makeup.assignSessionRequired'); return }
  assignError.value = ''
  try {
    await store.fetchMakeupRequest(assignTarget.value.id)
    await store.assignMakeupSession(assignTarget.value.id, {
      makeupSessionId: assignSessionId.value,
      rowVersion: store.currentRequest!.rowVersion,
    })
    assignTarget.value = null
    await loadList()
  } catch (e: unknown) {
    assignError.value = (e as Error).message
  }
}

// ── Tamamla (seans atanmış talep) ────────────────────────────────────────────
const completeTarget = ref<MakeupRequestListItemDto | null>(null)
const completeError = ref('')

async function doComplete() {
  if (!completeTarget.value) return
  completeError.value = ''
  try {
    await store.fetchMakeupRequest(completeTarget.value.id)
    await store.completeMakeupRequest(completeTarget.value.id, store.currentRequest!.rowVersion)
    completeTarget.value = null
    await loadList()
  } catch (e: unknown) {
    completeError.value = (e as Error).message
  }
}

function formatDateTime(val: string): string {
  return new Date(val).toLocaleString('tr-TR', { dateStyle: 'short', timeStyle: 'short' })
}

const rejectModal = ref(false)
const rejectTarget = ref<MakeupRequestListItemDto | null>(null)
const rejectReason = ref('')
const rejectLoading = ref(false)

async function doReject() {
  if (!rejectTarget.value) return
  rejectLoading.value = true
  await store.fetchMakeupRequest(rejectTarget.value.id)
  try {
    // Backend `RejectMakeupRequest` body: { note, rowVersion } — `note`, not `reason`.
    await store.rejectRequest(rejectTarget.value.id, {
      note: rejectReason.value || undefined,
      rowVersion: store.currentRequest!.rowVersion,
    })
    rejectModal.value = false
    rejectTarget.value = null
    rejectReason.value = ''
    await loadList()
  } finally {
    rejectLoading.value = false
  }
}
</script>

<template>
  <div>
    <PageHeader :title="t('scheduling.makeup.title')" :description="t('scheduling.makeup.description')">
      <button
        v-if="can(Permissions.MakeupRequests.Request)"
        @click="openCreate"
        class="flex items-center gap-2 px-4 py-2 bg-primary text-primary-foreground rounded-lg text-sm font-medium hover:opacity-90"
      >
        <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 4v16m8-8H4" />
        </svg>
        {{ t('scheduling.makeup.create') }}
      </button>
    </PageHeader>

    <div class="mb-4 flex items-center gap-3 flex-wrap">
      <select v-model="query.status" @change="query.page = 1" class="h-9 px-3 text-sm rounded-lg border border-border bg-transparent focus:outline-none focus:ring-1 focus:ring-primary">
        <option value="">{{ t('common.allStatuses') }}</option>
        <option value="requested">{{ t('statusBadge.makeupRequest.requested') }}</option>
        <option value="approved">{{ t('statusBadge.makeupRequest.approved') }}</option>
        <option value="rejected">{{ t('statusBadge.makeupRequest.rejected') }}</option>
        <option value="scheduled">{{ t('statusBadge.makeupRequest.scheduled') }}</option>
        <option value="completed">{{ t('statusBadge.makeupRequest.completed') }}</option>
        <option value="expired">{{ t('statusBadge.makeupRequest.expired') }}</option>
      </select>
    </div>

    <DataTable
      :columns="columns"
      :rows="store.requestList.items"
      :loading="store.loading"
      @row-click="(row) => router.push({ name: 'makeup-request-detail', params: { id: row.id } })"
    >
      <template #cell-missedSessionId="{ row }">
        <span class="text-xs text-muted-foreground">{{ row.missedSessionStartsAt ? formatDateTime(row.missedSessionStartsAt) : '—' }}</span>
      </template>
      <template #cell-expiresOn="{ value }">{{ formatDate(value) }}</template>
      <template #cell-requestedAt="{ value }">{{ formatDate(value) }}</template>
      <template #cell-status="{ row }">
        <StatusBadge entity="makeupRequest" :status="row.status" />
      </template>
      <template #actions="{ row }">
        <div class="flex items-center justify-end gap-1" @click.stop>
          <button
            v-if="can(Permissions.MakeupRequests.Manage) && row.status === 'requested'"
            @click="approveTarget = row"
            class="p-1.5 rounded-lg hover:bg-green-50 text-muted-foreground hover:text-green-600"
            :title="t('scheduling.makeup.approve')"
          >
            <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M5 13l4 4L19 7" />
            </svg>
          </button>
          <button
            v-if="can(Permissions.MakeupRequests.Manage) && row.status === 'requested'"
            @click="rejectTarget = row; rejectModal = true"
            class="p-1.5 rounded-lg hover:bg-red-50 text-muted-foreground hover:text-red-600"
            :title="t('scheduling.makeup.reject')"
          >
            <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M6 18L18 6M6 6l12 12" />
            </svg>
          </button>
          <button
            v-if="can(Permissions.MakeupRequests.Manage) && row.status === 'approved'"
            @click="openAssign(row)"
            class="px-2.5 py-1 text-xs rounded-lg border border-border hover:bg-accent"
          >
            {{ t('scheduling.makeup.assignSession') }}
          </button>
          <button
            v-if="can(Permissions.MakeupRequests.Manage) && row.status === 'scheduled'"
            @click="completeTarget = row; completeError = ''"
            class="px-2.5 py-1 text-xs rounded-lg border border-border hover:bg-accent"
          >
            {{ t('scheduling.makeup.complete') }}
          </button>
          <button
            @click="router.push({ name: 'makeup-request-detail', params: { id: row.id } })"
            class="p-1.5 rounded-lg hover:bg-accent text-muted-foreground hover:text-foreground"
            :title="t('common.view')"
          >
            <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M15 12a3 3 0 11-6 0 3 3 0 016 0zM2.458 12C3.732 7.943 7.523 5 12 5c4.478 0 8.268 2.943 9.542 7-1.274 4.057-5.064 7-9.542 7-4.477 0-8.268-2.943-9.542-7z" />
            </svg>
          </button>
        </div>
      </template>
    </DataTable>

    <div class="mt-4">
      <Pagination
        :page="store.requestList.page"
        :page-size="store.requestList.pageSize"
        :total-count="store.requestList.totalCount"
        :total-pages="store.requestList.totalPages"
        :has-previous-page="store.requestList.hasPreviousPage"
        :has-next-page="store.requestList.hasNextPage"
        @update:page="(p) => { query.page = p }"
        @update:page-size="(s) => { query.pageSize = s; query.page = 1 }"
      />
    </div>

    <ConfirmModal
      :open="!!approveTarget"
      :title="t('scheduling.makeup.approveTitle')"
      :message="t('scheduling.makeup.approveMessage', { student: approveTarget?.studentFullName })"
      :confirm-label="t('scheduling.makeup.approve')"
      :loading="approveLoading"
      @confirm="doApprove"
      @cancel="approveTarget = null"
    />

    <FormModal
      :open="!!assignTarget"
      :title="t('scheduling.makeup.assignTitle')"
      :subtitle="assignTarget?.studentFullName"
      :saving="store.saving"
      @submit="doAssign"
      @close="assignTarget = null"
    >
      <div class="space-y-3">
        <p v-if="assignError" class="text-sm text-red-600 bg-red-50 rounded-lg px-3 py-2">{{ assignError }}</p>
        <p class="text-xs text-muted-foreground">{{ t('scheduling.makeup.assignHint') }}</p>
        <button
          v-if="assignTarget?.missedSessionId"
          type="button"
          class="text-sm text-primary hover:underline"
          @click="router.push({ name: 'session-new', query: { makeupFor: assignTarget.missedSessionId, studentId: assignTarget.studentId } })"
        >+ {{ t('scheduling.makeup.createMakeupSession') }}</button>
        <p v-if="assignLoadingSessions" class="text-sm text-muted-foreground">{{ t('common.loading') }}</p>
        <p v-else-if="!assignSessions.length" class="text-sm text-muted-foreground">{{ t('scheduling.makeup.noSessions') }}</p>
        <select
          v-else
          v-model="assignSessionId"
          class="w-full px-3 py-2 text-sm rounded-lg border border-border bg-transparent focus:outline-none focus:ring-1 focus:ring-primary"
        >
          <option value="">{{ t('common.select') }}</option>
          <option v-for="s in assignSessions" :key="s.id" :value="s.id">
            {{ formatDateTime(s.startsAt) }} · {{ s.sessionTypeName ?? s.title ?? '—' }}<template v-if="s.roomName"> · {{ s.roomName }}</template><template v-if="s.isMakeup"> · {{ t('scheduling.makeup.makeupSession') }}</template>
          </option>
        </select>
      </div>
    </FormModal>

    <ConfirmModal
      :open="!!completeTarget"
      :title="t('scheduling.makeup.completeTitle')"
      :message="completeError || t('scheduling.makeup.completeMessage', { student: completeTarget?.studentFullName })"
      :confirm-label="t('scheduling.makeup.complete')"
      confirm-class="bg-primary text-primary-foreground hover:opacity-90"
      :loading="store.saving"
      @confirm="doComplete"
      @cancel="completeTarget = null"
    />

    <!-- Create modal (no dedicated form view). -->
    <FormModal
      :open="showCreate"
      :title="t('scheduling.makeup.createTitle')"
      :saving="store.saving"
      @submit="submitCreate"
      @close="showCreate = false"
    >
      <div class="space-y-3">
        <p v-if="createError" class="text-sm text-red-600 bg-red-50 rounded-lg px-3 py-2">
          {{ createError }}
        </p>
        <div>
          <label class="block text-sm font-medium mb-1">{{ t('student.fullName') }} *</label>
          <StudentPicker v-model="createForm.studentId" />
        </div>
        <div>
          <label class="block text-sm font-medium mb-1">{{ t('scheduling.makeup.missedSession') }}</label>
          <select
            v-model="createForm.missedSessionId"
            :disabled="!createForm.studentId || missedSessionsLoading"
            class="w-full px-3 py-2 text-sm rounded-lg border border-border bg-transparent focus:outline-none focus:ring-1 focus:ring-primary disabled:opacity-60"
          >
            <option value="">
              {{ !createForm.studentId ? t('scheduling.makeup.missedSessionPickStudent') : missedSessionsLoading ? t('common.loading') : missedSessionOptions.length ? t('common.select') : t('scheduling.makeup.noPastSessions') }}
            </option>
            <option v-for="s in missedSessionOptions" :key="s.id" :value="s.id">
              {{ formatDateTime(s.startsAt) }} · {{ s.sessionTypeName ?? s.title ?? '—' }} · {{ t(`statusBadge.session.${s.status}`) }}
            </option>
          </select>
          <p class="mt-1 text-xs text-muted-foreground">{{ t('scheduling.makeup.missedSessionHint') }}</p>
        </div>
        <div>
          <label class="block text-sm font-medium mb-1">{{ t('scheduling.makeup.expiresOn') }}</label>
          <DateInput
            v-model="createForm.expiresOn"
            type="date"
            class="w-full px-3 py-2 text-sm rounded-lg border border-border bg-transparent focus:outline-none focus:ring-1 focus:ring-primary"
          />
        </div>
        <div>
          <label class="block text-sm font-medium mb-1">{{ t('scheduling.makeup.note') }}</label>
          <textarea
            v-model="createForm.note"
            rows="3"
            class="w-full px-3 py-2 text-sm rounded-lg border border-border bg-transparent focus:outline-none focus:ring-1 focus:ring-primary resize-none"
          />
        </div>
      </div>
    </FormModal>

    <!-- Reject Modal -->
    <div v-if="rejectModal" class="fixed inset-0 z-50 flex items-center justify-center bg-black/30">
      <div class="bg-card rounded-xl shadow-xl p-6 w-full max-w-md border border-border">
        <h3 class="font-semibold text-foreground mb-4">{{ t('scheduling.makeup.rejectTitle') }}</h3>
        <textarea
          v-model="rejectReason"
          :placeholder="t('scheduling.makeup.rejectReason')"
          rows="3"
          class="w-full px-3 py-2 text-sm rounded-lg border border-border bg-transparent focus:outline-none focus:ring-1 focus:ring-primary resize-none"
        />
        <div class="flex justify-end gap-2 mt-4">
          <button @click="rejectModal = false; rejectTarget = null" class="px-4 py-2 text-sm border border-border rounded-lg hover:bg-accent">{{ t('common.cancel') }}</button>
          <button @click="doReject" :disabled="rejectLoading" class="px-4 py-2 text-sm bg-red-600 text-white rounded-lg hover:bg-red-700 disabled:opacity-50">
            {{ rejectLoading ? t('common.saving') : t('scheduling.makeup.reject') }}
          </button>
        </div>
      </div>
    </div>
  </div>
</template>
