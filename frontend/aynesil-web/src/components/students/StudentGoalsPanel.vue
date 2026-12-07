<script setup lang="ts">
/**
 * Öğrenci detayı → Hedefler: öğrencinin bireysel hedefleri (goals.student_goal).
 * Varsayılan olarak aktif hedefler; "Tümü" ile ulaşılan, bırakılan ve bekleyenler de görünür.
 * Hedef eklemek / ayrıntı ve ilerleme kaydı için hedef sayfalarına gidilir.
 */
import { onMounted, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { goalService } from '@/services/goal.service'
import { usePermission } from '@/composables/usePermission'
import { Permissions } from '@/constants/permissions'
import StatusBadge from '@/components/shared/StatusBadge.vue'
import type { StudentGoalListItemDto } from '@/types/goal.types'

const props = defineProps<{ studentId: string }>()

const { t } = useI18n()
const router = useRouter()
const { can } = usePermission()

const goals = ref<StudentGoalListItemDto[]>([])
const total = ref(0)
const loading = ref(false)
const error = ref('')
const onlyActive = ref(true)

async function load() {
  loading.value = true
  error.value = ''
  try {
    const res = await goalService.listStudentGoals({
      studentId: props.studentId,
      status: onlyActive.value ? 'active' : undefined,
      page: 1,
      pageSize: 100,
    })
    if (res.success && res.data) {
      goals.value = res.data.items
      total.value = res.data.totalCount
    } else {
      error.value = res.message ?? t('common.error')
    }
  } finally {
    loading.value = false
  }
}

onMounted(load)
watch([() => props.studentId, onlyActive], load)

function formatDate(val: string | null | undefined): string {
  return val ? new Date(val).toLocaleDateString('tr-TR') : '—'
}
function horizonLabel(h: string): string {
  return h === 'long_term' ? t('goal.studentGoal.horizonOptions.long_term') : t('goal.studentGoal.horizonOptions.short_term')
}
function horizonColor(h: string): string {
  return h === 'long_term' ? 'bg-purple-100 text-purple-700' : 'bg-blue-100 text-blue-700'
}
function trendDisplay(trend: string | null): string {
  return trend === 'improving' ? '↑' : trend === 'declining' ? '↓' : trend === 'stable' ? '→' : '—'
}
function trendColor(trend: string | null): string {
  return trend === 'improving' ? 'text-emerald-600' : trend === 'declining' ? 'text-red-600' : 'text-gray-500'
}
</script>

<template>
  <div>
    <div class="flex items-center justify-between gap-3 mb-4 flex-wrap">
      <div class="inline-flex rounded-lg border border-border p-0.5 text-sm">
        <button
          type="button"
          :class="['px-3 py-1 rounded-md', onlyActive ? 'bg-primary text-primary-foreground' : 'text-muted-foreground hover:text-foreground']"
          @click="onlyActive = true"
        >{{ t('student.goals.activeOnly') }}</button>
        <button
          type="button"
          :class="['px-3 py-1 rounded-md', !onlyActive ? 'bg-primary text-primary-foreground' : 'text-muted-foreground hover:text-foreground']"
          @click="onlyActive = false"
        >{{ t('common.all') }}</button>
      </div>
      <button
        v-if="can(Permissions.StudentGoals.Create)"
        type="button"
        class="inline-flex items-center gap-2 px-3 py-2 bg-primary text-primary-foreground rounded-lg text-sm font-medium hover:opacity-90"
        @click="router.push({ name: 'student-goal-new', query: { studentId } })"
      >
        <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 4v16m8-8H4" />
        </svg>
        {{ t('goal.studentGoal.create') }}
      </button>
    </div>

    <div class="rounded-xl border border-border bg-card shadow-sm overflow-hidden">
      <div class="px-5 py-4 border-b border-border flex items-center justify-between">
        <h3 class="font-semibold text-foreground">{{ t('student.tab.goals') }}</h3>
        <span v-if="loading" class="w-4 h-4 rounded-full border-2 border-primary border-t-transparent animate-spin" />
        <span v-else class="text-xs text-muted-foreground">{{ total }}</span>
      </div>

      <p v-if="error" class="p-6 text-sm text-red-600">{{ error }}</p>
      <div v-else-if="loading && goals.length === 0" class="p-8 text-center text-sm text-muted-foreground">
        {{ t('common.loading') }}
      </div>
      <div v-else-if="goals.length === 0" class="p-10 text-center text-sm text-muted-foreground">
        {{ onlyActive ? t('student.goals.noActive') : t('student.goals.none') }}
      </div>
      <ul v-else class="divide-y divide-border">
        <li
          v-for="g in goals"
          :key="g.id"
          class="px-5 py-3 hover:bg-accent/30 cursor-pointer"
          @click="router.push({ name: 'student-goal-detail', params: { id: g.id } })"
        >
          <div class="flex items-start gap-3">
            <div class="flex-1 min-w-0">
              <p class="text-sm font-medium text-foreground">{{ g.statement }}</p>
              <p class="text-xs text-muted-foreground mt-1 flex flex-wrap items-center gap-x-2 gap-y-1">
                <span :class="['px-2 py-0.5 rounded-full font-medium', horizonColor(g.horizon)]">{{ horizonLabel(g.horizon) }}</span>
                <span v-if="g.categoryLabel">{{ g.categoryLabel }}</span>
                <span v-if="g.developmentAreaLabel">· {{ g.developmentAreaLabel }}</span>
                <span>· {{ t('goal.studentGoal.targetDate') }}: {{ formatDate(g.targetDate) }}</span>
              </p>
            </div>
            <div class="flex items-center gap-3 shrink-0">
              <div v-if="g.latestPercentComplete !== null && g.latestPercentComplete !== undefined" class="flex items-center gap-2" :title="t('goal.progress.percentComplete')">
                <div class="bg-gray-200 rounded-full h-1.5 w-20">
                  <div class="bg-primary h-1.5 rounded-full" :style="{ width: `${g.latestPercentComplete}%` }" />
                </div>
                <span class="text-xs font-mono text-muted-foreground w-9 text-right">{{ g.latestPercentComplete }}%</span>
              </div>
              <span :class="['text-base font-bold w-4 text-center', trendColor(g.latestTrend)]">{{ trendDisplay(g.latestTrend) }}</span>
              <StatusBadge entity="studentGoal" :status="g.status" />
            </div>
          </div>
        </li>
      </ul>
    </div>
  </div>
</template>
