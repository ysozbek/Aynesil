<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { useStudentStore } from '@/stores/student.store'
import { useGoalStore } from '@/stores/goal.store'
import { useProgramStore } from '@/stores/program.store'
import StatusBadge from '@/components/shared/StatusBadge.vue'
import { careTeamService } from '@/services/careTeam.service'
import { useRefDataStore } from '@/stores/refdata.store'
import { useModule } from '@/composables/useModule'
import { Modules } from '@/constants/modules'
import { Permissions } from '@/constants/permissions'
import { toLocalDateString } from '@/utils/datetime'
import { schedulingService } from '@/services/scheduling.service'
import { assessmentService } from '@/services/assessment.service'
import { usePermission } from '@/composables/usePermission'
import type { AttendanceSummaryDto } from '@/types/scheduling.types'
import type { AssessmentSessionListItemDto } from '@/types/assessment.types'
import type { CareTeamAssignmentListItemDto, StudentSessionEducatorDto } from '@/types/careTeam.types'

const { t } = useI18n()
const route = useRoute()
const router = useRouter()
const store = useStudentStore()
const goalStore = useGoalStore()
const programStore = useProgramStore()
const refData = useRefDataStore()
const careTeamModule = useModule(Modules.CareTeam)

// "Atanmış eğitmenler": bakım ekibi varsa o; boşsa seanslardan türetilen eğitmenler (etiketli) + "Ekibe ekle".
const team = ref<CareTeamAssignmentListItemDto[]>([])
const sessionEducators = ref<StudentSessionEducatorDto[]>([])
const educatorsError = ref('')
const addingEducatorId = ref('')
const roleLabels = ref<Record<string, string>>({})
const { can } = usePermission()
const upcomingCount = ref<number | null>(null)
const attendance = ref<AttendanceSummaryDto | null>(null)
const assessments = ref<AssessmentSessionListItemDto[]>([])
const assessmentCount = ref<number | null>(null)

async function loadActivity() {
  await Promise.all([
    can(Permissions.Sessions.Read) && schedulingService
      .listSessions({ studentId: id.value, from: new Date().toISOString(), page: 1, pageSize: 1 })
      .then((r) => { if (r.success && r.data) upcomingCount.value = r.data.totalCount }),
    can(Permissions.Attendance.Read) && schedulingService.getAttendanceSummary(id.value)
      .then((r) => { if (r.success) attendance.value = r.data ?? null }),
    can(Permissions.AssessmentSessions.Read) && assessmentService
      .listSessions({ studentId: id.value, page: 1, pageSize: 5 })
      .then((r) => { if (r.success && r.data) { assessments.value = r.data.items; assessmentCount.value = r.data.totalCount } }),
  ])
}

const id = computed(() => route.params.id as string)
const summary = computed(() => store.summary)

const activeGoals = computed(() =>
  goalStore.studentGoalList.items.filter(g => g.status === 'active'),
)

async function loadEducators() {
  educatorsError.value = ''
  team.value = []
  if (careTeamModule.visible(Permissions.CareTeam.Read)) {
    try {
      const res = await careTeamService.list(id.value)
      team.value = res.success && res.data ? res.data : []
      const roles = await refData.getValues('care_team_role')
      roleLabels.value = Object.fromEntries(roles.map((r) => [r.id, r.label]))
    } catch (e: unknown) {
      educatorsError.value = (e as Error).message
    }
  }
  sessionEducators.value = []
  if (team.value.length === 0) {
    try {
      const res = await careTeamService.sessionEducators(id.value)
      sessionEducators.value = res.success && res.data ? res.data : []
    } catch (e: unknown) {
      educatorsError.value = (e as Error).message
    }
  }
}

async function addToTeam(educatorId: string) {
  addingEducatorId.value = educatorId
  educatorsError.value = ''
  try {
    const roles = await refData.getValues('care_team_role')
    const roleId = roles.find((r) => r.isDefault)?.id ?? roles[0]?.id
    if (!roleId) return
    await careTeamService.assign(id.value, {
      educatorId, roleId, isPrimary: false, activeFrom: toLocalDateString(),
    })
    await loadEducators()
  } catch (e: unknown) {
    educatorsError.value = (e as Error).message
  } finally {
    addingEducatorId.value = ''
  }
}

onMounted(async () => {
  await Promise.all([
    loadEducators(),
    store.fetchSummary(id.value),
    goalStore.fetchStudentGoals({ studentId: id.value, status: 'active', pageSize: 10 }),
    programStore.fetchStudentPrograms({ studentId: id.value, pageSize: 10 }),
    loadActivity(),
  ])
})

onUnmounted(() => {
  store.clearCurrent()
  goalStore.clearCurrent()
  programStore.clearCurrent()
})

function formatDate(val: string | null): string {
  if (!val) return '—'
  return new Date(val).toLocaleDateString('tr-TR')
}

</script>

<template>
  <div>
    <!-- Back button -->
    <button
      @click="router.push({ name: 'student-detail', params: { id } })"
      class="text-sm text-muted-foreground hover:text-foreground mb-4 flex items-center gap-1"
    >
      <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
        <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M10 19l-7-7m0 0l7-7m-7 7h18" />
      </svg>
      {{ t('student.backToList') }}
    </button>

    <!-- Loading -->
    <div v-if="store.loading && !summary" class="space-y-4">
      <div class="h-32 rounded-xl bg-accent animate-pulse" />
      <div class="grid grid-cols-2 md:grid-cols-4 gap-4">
        <div v-for="i in 4" :key="i" class="h-24 rounded-xl bg-accent animate-pulse" />
      </div>
    </div>

    <template v-else-if="summary">
      <!-- Student Summary Card -->
      <div class="rounded-xl border border-border bg-card p-6 shadow-sm mb-6">
        <div class="flex items-center gap-5">
          <!-- Photo placeholder -->
          <div class="w-16 h-16 rounded-full bg-accent flex items-center justify-center shrink-0">
            <svg class="w-8 h-8 text-muted-foreground" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="1.5" d="M16 7a4 4 0 11-8 0 4 4 0 018 0zM12 14a7 7 0 00-7 7h14a7 7 0 00-7-7z" />
            </svg>
          </div>
          <div>
            <h1 class="text-xl font-bold text-foreground">{{ summary.fullName }}</h1>
            <p class="text-sm text-muted-foreground mt-0.5">
              {{ t('student.studentNo') }}: {{ summary.studentNo ?? '—' }}
            </p>
            <div class="flex items-center gap-2 mt-2 flex-wrap">
              <span
                v-if="summary.statusLabel"
                class="px-2 py-0.5 rounded-full text-xs font-medium bg-blue-100 text-blue-700"
              >{{ summary.statusLabel }}</span>
              <span v-if="summary.primaryCampusName" class="text-xs text-muted-foreground">
                {{ summary.primaryCampusName }}
              </span>
              <span v-if="summary.birthDate" class="text-xs text-muted-foreground">
                {{ formatDate(summary.birthDate) }}
              </span>
            </div>
          </div>
          <div class="ml-auto">
            <button
              @click="router.push({ name: 'student-detail', params: { id } })"
              class="px-3 py-2 text-sm rounded-lg border border-border hover:bg-accent transition-colors"
            >
              {{ t('student.tab.overview') }}
            </button>
          </div>
        </div>
      </div>

      <!-- Stats Row -->
      <div class="grid grid-cols-2 md:grid-cols-4 gap-4 mb-6">
        <div class="rounded-xl border border-border bg-card p-4 shadow-sm text-center">
          <p class="text-2xl font-bold text-foreground">{{ programStore.studentProgramList.totalCount }}</p>
          <p class="text-xs text-muted-foreground mt-1">{{ t('student.tab.programs') }}</p>
        </div>
        <div class="rounded-xl border border-border bg-card p-4 shadow-sm text-center">
          <p class="text-2xl font-bold text-foreground">{{ activeGoals.length }}</p>
          <p class="text-xs text-muted-foreground mt-1">{{ t('common.activeGoals') }}</p>
        </div>
        <div class="rounded-xl border border-border bg-card p-4 shadow-sm text-center">
          <p class="text-2xl font-bold text-foreground">{{ upcomingCount ?? '—' }}</p>
          <p class="text-xs text-muted-foreground mt-1">{{ t('common.upcomingSessions') }}</p>
        </div>
        <div class="rounded-xl border border-border bg-card p-4 shadow-sm text-center">
          <p class="text-2xl font-bold text-foreground">{{ assessmentCount ?? '—' }}</p>
          <p class="text-xs text-muted-foreground mt-1">{{ t('student.plans.assessments') }}</p>
        </div>
      </div>

      <!-- Main Grid -->
      <div class="grid grid-cols-1 md:grid-cols-2 gap-6">

        <!-- Active Programs -->
        <div class="rounded-xl border border-border bg-card shadow-sm">
          <div class="flex items-center justify-between px-5 py-4 border-b border-border">
            <h3 class="font-semibold text-foreground">{{ t('student.tab.programs') }}</h3>
            <span v-if="programStore.loading" class="w-4 h-4 rounded-full border-2 border-primary border-t-transparent animate-spin" />
          </div>
          <div class="p-4">
            <div v-if="programStore.studentProgramList.items.length === 0" class="text-center py-8 text-muted-foreground text-sm">
              {{ t('common.noData') }}
            </div>
            <ul v-else class="space-y-2">
              <li
                v-for="sp in programStore.studentProgramList.items"
                :key="sp.id"
                class="flex items-start justify-between gap-3 py-2 border-b border-border last:border-0"
              >
                <div>
                  <p class="text-sm font-medium text-foreground">{{ sp.programName }}</p>
                  <p class="text-xs text-muted-foreground">{{ sp.programCode }} · {{ sp.programTypeLabel ?? '—' }}</p>
                  <p v-if="sp.startDate" class="text-xs text-muted-foreground">{{ formatDate(sp.startDate) }}</p>
                </div>
                <StatusBadge entity="studentProgram" :status="sp.status" class="shrink-0" />
              </li>
            </ul>
          </div>
        </div>

        <!-- Current Goals -->
        <div class="rounded-xl border border-border bg-card shadow-sm">
          <div class="flex items-center justify-between px-5 py-4 border-b border-border">
            <h3 class="font-semibold text-foreground">{{ t('common.activeGoals') }}</h3>
            <span v-if="goalStore.loading" class="w-4 h-4 rounded-full border-2 border-primary border-t-transparent animate-spin" />
          </div>
          <div class="p-4">
            <div v-if="activeGoals.length === 0" class="text-center py-8 text-muted-foreground text-sm">
              {{ t('common.noData') }}
            </div>
            <ul v-else class="space-y-2">
              <li
                v-for="goal in activeGoals"
                :key="goal.id"
                class="py-2 border-b border-border last:border-0"
              >
                <div class="flex items-start justify-between gap-3">
                  <div class="min-w-0">
                    <p class="text-sm font-medium text-foreground truncate">{{ goal.statement }}</p>
                    <p class="text-xs text-muted-foreground mt-0.5">
                      {{ goal.developmentAreaLabel ?? '—' }}
                      <span v-if="goal.targetDate"> · {{ formatDate(goal.targetDate) }}</span>
                    </p>
                    <div v-if="goal.latestPercentComplete !== null" class="mt-1">
                      <div class="flex items-center gap-2">
                        <div class="flex-1 h-1.5 rounded-full bg-accent overflow-hidden">
                          <div
                            class="h-full rounded-full bg-primary transition-all"
                            :style="{ width: `${goal.latestPercentComplete}%` }"
                          />
                        </div>
                        <span class="text-xs text-muted-foreground">{{ goal.latestPercentComplete }}%</span>
                      </div>
                    </div>
                  </div>
                  <StatusBadge entity="studentGoal" :status="goal.status" class="shrink-0" />
                </div>
              </li>
            </ul>
          </div>
        </div>

        <!-- Assigned Educators: care team, or session-derived fallback -->
        <div class="rounded-xl border border-border bg-card shadow-sm">
          <div class="px-5 py-4 border-b border-border">
            <h3 class="font-semibold text-foreground">{{ t('common.assignedEducators') }}</h3>
          </div>
          <div class="p-4">
            <p v-if="educatorsError" class="mb-3 text-sm text-red-600 bg-red-50 rounded-lg px-3 py-2">{{ educatorsError }}</p>
            <ul v-if="team.length" class="space-y-2">
              <li
                v-for="m in team"
                :key="m.id"
                class="flex items-start justify-between gap-3 py-2 border-b border-border last:border-0"
              >
                <div>
                  <p class="text-sm font-medium text-foreground">{{ m.educatorName }}</p>
                  <p class="text-xs text-muted-foreground">{{ roleLabels[m.roleId] ?? m.roleCode ?? '—' }}</p>
                </div>
                <span
                  v-if="m.isPrimary"
                  class="px-2 py-0.5 rounded-full text-xs font-medium bg-blue-100 text-blue-700 shrink-0"
                >{{ t('careTeam.primary') }}</span>
              </li>
            </ul>
            <template v-else-if="sessionEducators.length">
              <p class="mb-2 text-xs text-muted-foreground">{{ t('careTeam.dashboard.fromSessionsHint') }}</p>
              <ul class="space-y-2">
                <li
                  v-for="e in sessionEducators"
                  :key="e.educatorId"
                  class="flex items-start justify-between gap-3 py-2 border-b border-border last:border-0"
                >
                  <div>
                    <p class="text-sm font-medium text-foreground">
                      {{ e.educatorName }}
                      <span class="ml-1 px-2 py-0.5 rounded-full text-xs font-medium bg-gray-100 text-gray-600">{{ t('common.fromSessions') }}</span>
                    </p>
                    <p class="text-xs text-muted-foreground">{{ t('careTeam.dashboard.sessionCount', { n: e.sessionCount }) }}</p>
                  </div>
                  <button
                    v-if="careTeamModule.visible(Permissions.CareTeam.Assign)"
                    class="px-3 py-1.5 text-xs rounded-lg border border-border hover:bg-accent shrink-0 disabled:opacity-50"
                    :disabled="addingEducatorId === e.educatorId"
                    @click="addToTeam(e.educatorId)"
                  >
                    {{ t('careTeam.dashboard.addToTeam') }}
                  </button>
                </li>
              </ul>
            </template>
            <div v-else class="text-center py-8 text-muted-foreground text-sm">{{ t('common.noData') }}</div>
          </div>
        </div>

        <!-- Attendance Summary -->
        <div class="rounded-xl border border-border bg-card shadow-sm">
          <div class="flex items-center justify-between px-5 py-4 border-b border-border">
            <h3 class="font-semibold text-foreground">{{ t('common.attendanceSummary') }}</h3>
            <button class="text-xs text-primary hover:underline" @click="router.push({ name: 'student-detail', params: { id }, query: { tab: 'sessions' } })">
              {{ t('common.viewAll') }}
            </button>
          </div>
          <div v-if="attendance && attendance.totalSessions > 0" class="p-4">
            <p class="text-3xl font-bold text-foreground">%{{ Math.round(attendance.attendanceRate) }}</p>
            <p class="text-xs text-muted-foreground mb-3">{{ t('student.sessions.totalSessions', { n: attendance.totalSessions }) }}</p>
            <div class="grid grid-cols-4 gap-2 text-center">
              <div v-for="(n, key) in { present: attendance.presentCount, absent: attendance.absentCount, late: attendance.lateCount, excused: attendance.excusedCount }" :key="key">
                <p class="text-lg font-semibold text-foreground">{{ n }}</p>
                <p class="text-xs text-muted-foreground">{{ t(`statusBadge.attendance.${key}`) }}</p>
              </div>
            </div>
          </div>
          <div v-else class="p-4 text-center py-8 text-muted-foreground text-sm">{{ t('common.noData') }}</div>
        </div>

        <!-- Recent Assessments (placeholder) -->
        <div class="rounded-xl border border-border bg-card shadow-sm md:col-span-2">
          <div class="flex items-center justify-between px-5 py-4 border-b border-border">
            <h3 class="font-semibold text-foreground">{{ t('common.recentAssessments') }}</h3>
            <button class="text-xs text-primary hover:underline" @click="router.push({ name: 'student-detail', params: { id }, query: { tab: 'plans' } })">
              {{ t('common.viewAll') }}
            </button>
          </div>
          <ul v-if="assessments.length" class="divide-y divide-border">
            <li v-for="a in assessments" :key="a.id" class="px-5 py-3 flex items-center gap-3 hover:bg-accent/30 cursor-pointer"
              @click="router.push({ name: 'assessment-session-detail', params: { id: a.id } })">
              <div class="flex-1 min-w-0">
                <p class="text-sm font-medium text-foreground">{{ a.templateName ?? '—' }}</p>
                <p class="text-xs text-muted-foreground">{{ a.scheduledAt ? new Date(a.scheduledAt).toLocaleDateString('tr-TR') : '—' }}<span v-if="a.assessorName"> · {{ a.assessorName }}</span></p>
              </div>
              <span v-if="a.totalScore !== null && a.totalScore !== undefined" class="text-sm font-mono font-semibold text-primary">{{ a.totalScore }}</span>
              <StatusBadge entity="assessmentSession" :status="a.status" />
            </li>
          </ul>
          <div v-else class="p-4 text-center py-8 text-muted-foreground text-sm">{{ t('common.noData') }}</div>
        </div>

      </div>
    </template>

    <!-- Not found -->
    <div v-else-if="!store.loading" class="text-center py-24">
      <p class="text-muted-foreground">{{ t('errors.notFound') }}</p>
      <button
        @click="router.push({ name: 'students' })"
        class="mt-4 text-sm text-primary hover:underline"
      >
        ← {{ t('student.backToList') }}
      </button>
    </div>
  </div>
</template>
