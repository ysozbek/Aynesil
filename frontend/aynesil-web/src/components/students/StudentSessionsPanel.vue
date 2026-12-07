<script setup lang="ts">
/**
 * Öğrenci detayı → Seanslar: devam özeti, yaklaşan ve geçmiş seanslar (geçmişte öğrencinin yoklama durumu),
 * telafi talepleri. Her bölüm kendi okuma iznine bağlıdır.
 */
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { schedulingService } from '@/services/scheduling.service'
import { usePermission } from '@/composables/usePermission'
import { Permissions } from '@/constants/permissions'
import StatusBadge from '@/components/shared/StatusBadge.vue'
import StudentSection from './StudentSection.vue'
import type { AttendanceSummaryDto, MakeupRequestListItemDto, SessionListItemDto } from '@/types/scheduling.types'

const props = defineProps<{ studentId: string }>()
const { t } = useI18n()
const router = useRouter()
const { can } = usePermission()

const canSessions = can(Permissions.Sessions.Read)
const canAttendance = can(Permissions.Attendance.Read)
const canMakeup = can(Permissions.MakeupRequests.Read)

const summary = ref<AttendanceSummaryDto | null>(null)
const upcoming = ref<SessionListItemDto[]>([])
const past = ref<SessionListItemDto[]>([])
const pastTotal = ref(0)
const attendanceBySession = ref<Record<string, string>>({})
const makeups = ref<MakeupRequestListItemDto[]>([])
const loading = ref(true)

onMounted(async () => {
  const now = new Date().toISOString()
  await Promise.all([
    canAttendance && schedulingService.getAttendanceSummary(props.studentId).then((r) => { if (r.success) summary.value = r.data ?? null }),
    canAttendance && schedulingService.getStudentAttendance(props.studentId, { page: 1, pageSize: 100 }).then((r) => {
      if (r.success && r.data) attendanceBySession.value = Object.fromEntries(r.data.items.map((a) => [a.sessionId, a.status]))
    }),
    canSessions && schedulingService.listSessions({ studentId: props.studentId, from: now, sortBy: 'startsAt', sortDirection: 'asc', page: 1, pageSize: 10 })
      .then((r) => { if (r.success && r.data) upcoming.value = r.data.items }),
    canSessions && schedulingService.listSessions({ studentId: props.studentId, to: now, sortBy: 'startsAt', sortDirection: 'desc', page: 1, pageSize: 15 })
      .then((r) => { if (r.success && r.data) { past.value = r.data.items; pastTotal.value = r.data.totalCount } }),
    canMakeup && schedulingService.listMakeupRequests({ studentId: props.studentId, page: 1, pageSize: 20 })
      .then((r) => { if (r.success && r.data) makeups.value = r.data.items }),
  ])
  loading.value = false
})

function fmt(dt: string | null | undefined, withTime = true): string {
  if (!dt) return '—'
  const d = new Date(dt)
  return withTime
    ? d.toLocaleString('tr-TR', { day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit' })
    : d.toLocaleDateString('tr-TR')
}
function openSession(id: string) { router.push({ name: 'session-detail', params: { id } }) }
</script>

<template>
  <div class="space-y-5">
    <!-- Devam özeti -->
    <div v-if="canAttendance && summary" class="grid grid-cols-2 md:grid-cols-6 gap-3">
      <div class="rounded-xl border border-border bg-card p-4 md:col-span-2">
        <p class="text-xs text-muted-foreground">{{ t('scheduling.attendance.rate') }}</p>
        <p class="text-2xl font-bold text-foreground">%{{ Math.round(summary.attendanceRate) }}</p>
        <p class="text-xs text-muted-foreground">{{ t('student.sessions.totalSessions', { n: summary.totalSessions }) }}</p>
      </div>
      <div v-for="(n, key) in { present: summary.presentCount, absent: summary.absentCount, late: summary.lateCount, excused: summary.excusedCount }"
        :key="key" class="rounded-xl border border-border bg-card p-4">
        <p class="text-xs text-muted-foreground">{{ t(`statusBadge.attendance.${key}`) }}</p>
        <p class="text-xl font-semibold text-foreground">{{ n }}</p>
      </div>
    </div>

    <StudentSection v-if="canSessions" :title="t('common.upcomingSessions')" :count="upcoming.length" :loading="loading"
      :empty="upcoming.length === 0" :empty-text="t('student.sessions.noUpcoming')">
      <ul class="divide-y divide-border">
        <li v-for="s in upcoming" :key="s.id" class="px-5 py-3 flex items-center gap-3 hover:bg-accent/30 cursor-pointer" @click="openSession(s.id)">
          <div class="flex-1 min-w-0">
            <p class="text-sm font-medium text-foreground">{{ fmt(s.startsAt) }}<span v-if="s.isMakeup" class="ml-2 text-xs text-amber-700">{{ t('student.sessions.makeup') }}</span></p>
            <p class="text-xs text-muted-foreground">{{ [s.sessionTypeName, s.title, s.roomName, s.campusName].filter(Boolean).join(' · ') }}</p>
          </div>
          <StatusBadge entity="session" :status="s.status" />
        </li>
      </ul>
    </StudentSection>

    <StudentSection v-if="canSessions" :title="t('student.sessions.past')" :count="pastTotal" :loading="loading"
      :empty="past.length === 0" :empty-text="t('student.sessions.noPast')">
      <ul class="divide-y divide-border">
        <li v-for="s in past" :key="s.id" class="px-5 py-3 flex items-center gap-3 hover:bg-accent/30 cursor-pointer" @click="openSession(s.id)">
          <div class="flex-1 min-w-0">
            <p class="text-sm font-medium text-foreground">{{ fmt(s.startsAt) }}<span v-if="s.isMakeup" class="ml-2 text-xs text-amber-700">{{ t('student.sessions.makeup') }}</span></p>
            <p class="text-xs text-muted-foreground">{{ [s.sessionTypeName, s.title, s.roomName].filter(Boolean).join(' · ') }}</p>
          </div>
          <StatusBadge v-if="attendanceBySession[s.id]" entity="attendance" :status="attendanceBySession[s.id]" :title="t('student.sessions.attendance')" />
          <StatusBadge entity="session" :status="s.status" />
        </li>
      </ul>
    </StudentSection>

    <StudentSection v-if="canMakeup" :title="t('scheduling.makeup.title')" :count="makeups.length" :loading="loading"
      :empty="makeups.length === 0" :empty-text="t('student.sessions.noMakeup')"
      @view-all="router.push({ name: 'makeup-requests' })">
      <ul class="divide-y divide-border">
        <li v-for="m in makeups" :key="m.id" class="px-5 py-3 flex items-center gap-3 hover:bg-accent/30 cursor-pointer"
          @click="router.push({ name: 'makeup-request-detail', params: { id: m.id } })">
          <div class="flex-1 min-w-0">
            <p class="text-sm text-foreground">{{ t('student.sessions.requestedAt') }}: {{ fmt(m.requestedAt, false) }}</p>
            <p v-if="m.expiresOn" class="text-xs text-muted-foreground">{{ t('student.sessions.expiresOn') }}: {{ fmt(m.expiresOn, false) }}</p>
          </div>
          <StatusBadge entity="makeupRequest" :status="m.status" />
        </li>
      </ul>
    </StudentSection>
  </div>
</template>
