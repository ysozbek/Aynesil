<template>
  <div class="space-y-4">
    <div v-if="store.loading" class="space-y-2">
      <div v-for="i in 3" :key="i" class="h-16 rounded-xl bg-accent animate-pulse" />
    </div>

    <template v-else-if="store.goalProgress.length">
      <div class="grid grid-cols-3 gap-4">
        <div class="rounded-xl border border-border bg-card shadow-sm p-5">
          <p class="text-2xl font-bold text-foreground">{{ store.goalProgress.length }}</p>
          <p class="text-xs text-muted-foreground mt-1">{{ t('portal.goals.total') }}</p>
        </div>
        <div class="rounded-xl border border-border bg-card shadow-sm p-5">
          <p class="text-2xl font-bold text-primary">{{ activeGoals }}</p>
          <p class="text-xs text-muted-foreground mt-1">{{ t('portal.goals.active') }}</p>
        </div>
        <div class="rounded-xl border border-border bg-card shadow-sm p-5">
          <p class="text-2xl font-bold text-green-600">{{ achievedGoals }}</p>
          <p class="text-xs text-muted-foreground mt-1">{{ t('portal.goals.achieved') }}</p>
        </div>
      </div>

      <div v-for="goal in store.goalProgress" :key="goal.goalId" class="rounded-xl border border-border bg-card shadow-sm p-4">
        <div class="flex items-start justify-between gap-4">
          <div class="min-w-0">
            <p class="text-sm font-medium text-foreground">{{ goal.statement }}</p>
            <div class="flex flex-wrap gap-2 mt-1 text-xs text-muted-foreground">
              <span v-if="goal.horizon">{{ horizonLabel(goal.horizon) }}</span>
              <span v-if="goal.targetDate">· {{ t('portal.goals.targetDate') }}: {{ formatDate(goal.targetDate) }}</span>
            </div>
          </div>
          <div class="flex flex-col items-end gap-1 shrink-0">
            <StatusBadge entity="studentGoal" :status="goal.status" />
            <span v-if="goal.trend" :class="['text-xs font-medium', trendClass(goal.trend)]">
              {{ trendIcon(goal.trend) }} {{ trendLabel(goal.trend) }}
            </span>
          </div>
        </div>

        <div v-if="goal.percentComplete !== undefined && goal.percentComplete !== null" class="mt-3">
          <div class="flex justify-between text-xs text-muted-foreground mb-1">
            <span>{{ t('portal.goals.progress') }}</span>
            <span>%{{ Math.round(goal.percentComplete) }}</span>
          </div>
          <div class="w-full h-2 rounded-full bg-accent overflow-hidden">
            <div
              :class="['h-2 rounded-full transition-all', progressBarClass(goal.percentComplete)]"
              :style="{ width: `${Math.min(goal.percentComplete, 100)}%` }"
            />
          </div>
        </div>
      </div>
    </template>

    <div v-else class="rounded-xl border border-border bg-card shadow-sm py-10 text-center text-sm text-muted-foreground">
      {{ t('portal.goals.noGoals') }}
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted } from 'vue'
import { useParentPortalStore } from '@/stores/parentPortal.store'
import StatusBadge from '@/components/shared/StatusBadge.vue'
import { useI18n } from 'vue-i18n'

const props = defineProps<{ studentId: string }>()
const store = useParentPortalStore()
const { t, te } = useI18n()

function horizonLabel(h: string): string {
  const key = `goal.studentGoal.horizonOptions.${h}`
  return te(key) ? t(key) : h
}
function trendLabel(tr: string): string {
  const key = `goal.progress.trendOptions.${tr}`
  return te(key) ? t(key) : tr
}

const activeGoals = computed(() => store.goalProgress.filter(g => g.status === 'active').length)
const achievedGoals = computed(() => store.goalProgress.filter(g => g.status === 'achieved').length)

function formatDate(d: string): string {
  return new Date(d).toLocaleDateString('tr-TR')
}
function trendClass(t: string): string {
  return t === 'improving' ? 'text-green-600' : t === 'declining' ? 'text-red-600' : 'text-amber-600'
}
function trendIcon(t: string): string {
  return t === 'improving' ? '↑' : t === 'declining' ? '↓' : '→'
}
function progressBarClass(pct: number): string {
  if (pct >= 75) return 'bg-green-500'
  if (pct >= 40) return 'bg-amber-500'
  return 'bg-blue-500'
}

onMounted(() => store.fetchGoalProgress(props.studentId))
</script>
