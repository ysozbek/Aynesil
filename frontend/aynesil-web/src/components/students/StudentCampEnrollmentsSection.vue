<script setup lang="ts">
/** Öğrenci detayı → Programlar (alt kısım): öğrencinin kamp kayıtları. Yalnızca kamp modülü açıksa. */
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { campService } from '@/services/camp.service'
import { useModule } from '@/composables/useModule'
import { Modules } from '@/constants/modules'
import { Permissions } from '@/constants/permissions'
import StatusBadge from '@/components/shared/StatusBadge.vue'
import StudentSection from './StudentSection.vue'
import type { CampEnrollmentListItemDto } from '@/types/camp.types'

const props = defineProps<{ studentId: string }>()
const { t } = useI18n()
const router = useRouter()
const visible = useModule(Modules.Camps).visible(Permissions.CampEnrollments.Read)

const items = ref<CampEnrollmentListItemDto[]>([])
const loading = ref(true)

onMounted(async () => {
  if (visible) {
    const r = await campService.listStudentEnrollments(props.studentId)
    if (r.success && r.data) items.value = r.data.items
  }
  loading.value = false
})
</script>

<template>
  <StudentSection v-if="visible" class="mt-5" :title="t('student.camps.title')" :count="items.length" :loading="loading"
    :empty="items.length === 0" :empty-text="t('student.camps.none')">
    <ul class="divide-y divide-border">
      <li v-for="e in items" :key="e.id" class="px-5 py-3 flex items-center gap-3 hover:bg-accent/30 cursor-pointer"
        @click="router.push({ name: 'camp-enrollment', params: { periodId: e.campPeriodId } })">
        <div class="flex-1 min-w-0">
          <p class="text-sm font-medium text-foreground">{{ e.campName ?? '—' }}</p>
          <p class="text-xs text-muted-foreground">{{ e.periodName ?? '—' }} · {{ new Date(e.enrolledAt).toLocaleDateString('tr-TR') }}</p>
        </div>
        <StatusBadge entity="campEnrollment" :status="e.status" />
      </li>
    </ul>
  </StudentSection>
</template>
