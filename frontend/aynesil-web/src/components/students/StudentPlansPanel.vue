<script setup lang="ts">
/** Öğrenci detayı → BEP ve Değerlendirmeler: öğrencinin BEP/IEP planları ve değerlendirme oturumları. */
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { bepService } from '@/services/bep.service'
import { assessmentService } from '@/services/assessment.service'
import { usePermission } from '@/composables/usePermission'
import { Permissions } from '@/constants/permissions'
import StatusBadge from '@/components/shared/StatusBadge.vue'
import StudentSection from './StudentSection.vue'
import type { EducationPlanListItemDto } from '@/types/bep.types'
import type { AssessmentSessionListItemDto } from '@/types/assessment.types'

const props = defineProps<{ studentId: string }>()
const { t } = useI18n()
const router = useRouter()
const { can } = usePermission()

const canPlans = can(Permissions.EducationPlans.Read)
const canAssessments = can(Permissions.AssessmentSessions.Read)

const plans = ref<EducationPlanListItemDto[]>([])
const sessions = ref<AssessmentSessionListItemDto[]>([])
const loading = ref(true)

onMounted(async () => {
  await Promise.all([
    canPlans && bepService.listPlans({ studentId: props.studentId, page: 1, pageSize: 50 })
      .then((r) => { if (r.success && r.data) plans.value = r.data.items }),
    canAssessments && assessmentService.listSessions({ studentId: props.studentId, page: 1, pageSize: 50 })
      .then((r) => { if (r.success && r.data) sessions.value = r.data.items }),
  ])
  loading.value = false
})

function fmt(d: string | null | undefined): string {
  return d ? new Date(d).toLocaleDateString('tr-TR') : '—'
}
</script>

<template>
  <div class="space-y-5">
    <StudentSection v-if="canPlans" :title="t('student.plans.bep')" :count="plans.length" :loading="loading"
      :empty="plans.length === 0" :empty-text="t('student.plans.noBep')">
      <template #actions>
        <button v-if="can(Permissions.EducationPlans.Create)" type="button" class="text-xs text-primary hover:underline"
          @click="router.push({ name: 'bep-new', query: { studentId } })">+ {{ t('student.plans.newBep') }}</button>
      </template>
      <ul class="divide-y divide-border">
        <li v-for="p in plans" :key="p.id" class="px-5 py-3 flex items-center gap-3 hover:bg-accent/30 cursor-pointer"
          @click="router.push({ name: 'bep-detail', params: { id: p.id } })">
          <div class="flex-1 min-w-0">
            <p class="text-sm font-medium text-foreground">{{ p.title }} <span class="text-xs text-muted-foreground">v{{ p.version }}</span></p>
            <p class="text-xs text-muted-foreground">
              {{ [p.academicPeriodName, `${fmt(p.effectiveFrom)} – ${fmt(p.effectiveTo)}`].filter(Boolean).join(' · ') }}
              <span v-if="p.guardianVisible"> · {{ t('student.plans.guardianVisible') }}</span>
            </p>
          </div>
          <StatusBadge entity="educationPlan" :status="p.status" />
        </li>
      </ul>
    </StudentSection>

    <StudentSection v-if="canAssessments" :title="t('student.plans.assessments')" :count="sessions.length" :loading="loading"
      :empty="sessions.length === 0" :empty-text="t('student.plans.noAssessments')">
      <template #actions>
        <button v-if="can(Permissions.AssessmentSessions.Create)" type="button" class="text-xs text-primary hover:underline"
          @click="router.push({ name: 'assessment-sessions-new', query: { studentId } })">+ {{ t('student.plans.newAssessment') }}</button>
      </template>
      <ul class="divide-y divide-border">
        <li v-for="s in sessions" :key="s.id" class="px-5 py-3 flex items-center gap-3 hover:bg-accent/30 cursor-pointer"
          @click="router.push({ name: 'assessment-session-detail', params: { id: s.id } })">
          <div class="flex-1 min-w-0">
            <p class="text-sm font-medium text-foreground">{{ s.templateName ?? '—' }} <span class="text-xs text-muted-foreground">v{{ s.templateVersion }}</span></p>
            <p class="text-xs text-muted-foreground">{{ [fmt(s.scheduledAt), s.assessorName, s.campusName].filter(Boolean).join(' · ') }}</p>
          </div>
          <span v-if="s.totalScore !== null && s.totalScore !== undefined" class="text-sm font-mono font-semibold text-primary">{{ s.totalScore }}</span>
          <StatusBadge entity="assessmentSession" :status="s.status" />
        </li>
      </ul>
    </StudentSection>
  </div>
</template>
