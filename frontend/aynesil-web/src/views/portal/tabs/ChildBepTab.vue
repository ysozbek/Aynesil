<template>
  <div class="space-y-4">
    <div v-if="store.loading" class="space-y-2">
      <div v-for="i in 3" :key="i" class="h-16 rounded-xl bg-accent animate-pulse" />
    </div>

    <template v-else>
      <p class="text-xs text-muted-foreground">{{ t('portal.bep.hint') }}</p>

      <div v-if="store.bepList.length" class="space-y-3">
        <div v-for="plan in store.bepList" :key="plan.id" class="rounded-xl border border-border bg-card shadow-sm p-4">
          <div class="flex items-start justify-between gap-4">
            <div class="min-w-0">
              <p class="text-sm font-semibold text-foreground">{{ plan.title || t('portal.bep.untitled') }}</p>
              <div class="flex flex-wrap gap-2 mt-1 text-xs text-muted-foreground">
                <span>{{ t('portal.bep.version', { n: plan.version }) }}</span>
                <span v-if="plan.approvedAt">· {{ t('portal.bep.approvedOn') }}: {{ formatDate(plan.approvedAt) }}</span>
                <span v-if="plan.goalCount">· {{ t('portal.bep.goalCount', { n: plan.goalCount }) }}</span>
              </div>
            </div>
            <div class="flex flex-col items-end gap-1 shrink-0">
              <StatusBadge entity="educationPlan" :status="plan.status" />
              <span v-if="isCurrent(plan)" class="text-xs font-medium text-green-600">{{ t('portal.bep.current') }}</span>
            </div>
          </div>
          <p class="mt-3 text-sm text-muted-foreground">
            {{ t('portal.bep.period') }}:
            {{ plan.effectiveFrom ? formatDate(plan.effectiveFrom) : '—' }}
            –
            {{ plan.effectiveTo ? formatDate(plan.effectiveTo) : t('portal.bep.openEnded') }}
          </p>
        </div>
      </div>

      <div v-else class="rounded-xl border border-border bg-card shadow-sm py-10 text-center text-sm text-muted-foreground">
        {{ t('portal.bep.none') }}
      </div>
    </template>
  </div>
</template>

<script setup lang="ts">
import { onMounted } from 'vue'
import { useParentPortalStore } from '@/stores/parentPortal.store'
import StatusBadge from '@/components/shared/StatusBadge.vue'
import { useI18n } from 'vue-i18n'
import type { PortalEducationPlanDto } from '@/types/portal.types'

const props = defineProps<{ studentId: string }>()
const store = useParentPortalStore()
const { t } = useI18n()

function formatDate(d: string): string {
  return new Date(d).toLocaleDateString('tr-TR')
}

/** Bugün plan döneminin içindeyse "güncel" gösterilir. */
function isCurrent(plan: PortalEducationPlanDto): boolean {
  const today = new Date().toISOString().slice(0, 10)
  if (plan.effectiveFrom && plan.effectiveFrom.slice(0, 10) > today) return false
  if (plan.effectiveTo && plan.effectiveTo.slice(0, 10) < today) return false
  return true
}

onMounted(() => store.fetchBep(props.studentId))
</script>
