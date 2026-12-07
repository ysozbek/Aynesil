<script setup lang="ts">
/**
 * Öğrenci detayı → Sözleşme ve Rızalar (üst kısım): öğrencinin sözleşmeleri ve (kamera modülü açıksa)
 * velilere verilen kamera izleme yetkileri. Rızalar aynı sekmede StudentConsentsPanel'dedir.
 */
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { legalService } from '@/services/legal.service'
import { cameraService } from '@/services/camera.service'
import { usePermission } from '@/composables/usePermission'
import { useModule } from '@/composables/useModule'
import { useRefLabels } from '@/composables/useRefLabels'
import { Modules } from '@/constants/modules'
import { Permissions } from '@/constants/permissions'
import { templateRefLabel } from '@/utils/legalTemplate'
import StatusBadge from '@/components/shared/StatusBadge.vue'
import StudentSection from './StudentSection.vue'
import type { StudentContractListItemDto } from '@/types/legal.types'
import type { ViewingAuthorizationDto } from '@/types/camera.types'

const props = defineProps<{ studentId: string }>()
const { t } = useI18n()
const router = useRouter()
const { can } = usePermission()
const cameraModule = useModule(Modules.Camera)
const { refLabel } = useRefLabels(['ACCESS_TYPE'])

const canContracts = can(Permissions.StudentContracts.Read)
const canAuths = cameraModule.visible(Permissions.ViewingAuthorization.Read)

const contracts = ref<StudentContractListItemDto[]>([])
const auths = ref<ViewingAuthorizationDto[]>([])
const loading = ref(true)

onMounted(async () => {
  await Promise.all([
    canContracts && legalService.listContracts({ studentId: props.studentId, page: 1, pageSize: 50 })
      .then((r) => { if (r.success && r.data) contracts.value = r.data.items }),
    canAuths && cameraService.listAuthorizations({ studentId: props.studentId, page: 1, pageSize: 50 })
      .then((r) => { if (r.success && r.data) auths.value = r.data.items }),
  ])
  loading.value = false
})

function fmt(d: string | null | undefined): string {
  return d ? new Date(d).toLocaleDateString('tr-TR') : '—'
}
</script>

<template>
  <div v-if="canContracts || canAuths" class="space-y-5 mb-5">
    <StudentSection v-if="canContracts" :title="t('student.contracts.title')" :count="contracts.length" :loading="loading"
      :empty="contracts.length === 0" :empty-text="t('student.contracts.none')">
      <template #actions>
        <button v-if="can(Permissions.StudentContracts.Generate)" type="button" class="text-xs text-primary hover:underline"
          @click="router.push({ name: 'contract-new', query: { studentId } })">+ {{ t('legal.contract.new') }}</button>
      </template>
      <ul class="divide-y divide-border">
        <li v-for="c in contracts" :key="c.id" class="px-5 py-3 flex items-center gap-3 hover:bg-accent/30 cursor-pointer"
          @click="router.push({ name: 'contract-detail', params: { id: c.id } })">
          <div class="flex-1 min-w-0">
            <p class="text-sm font-medium text-foreground">{{ templateRefLabel(c) ?? '—' }}</p>
            <p class="text-xs text-muted-foreground">
              {{ fmt(c.startsOn) }} – {{ fmt(c.endsOn) }}<span v-if="c.signedAt"> · {{ t('legal.contract.fields.signedAt') }}: {{ fmt(c.signedAt) }}</span>
            </p>
          </div>
          <StatusBadge entity="contract" :status="c.status" />
        </li>
      </ul>
    </StudentSection>

    <StudentSection v-if="canAuths" :title="t('student.contracts.cameraAuths')" :count="auths.length" :loading="loading"
      :empty="auths.length === 0" :empty-text="t('student.contracts.noCameraAuths')"
      @view-all="router.push({ name: 'camera-authorizations' })">
      <ul class="divide-y divide-border">
        <li v-for="a in auths" :key="a.id" class="px-5 py-3 flex items-center gap-3">
          <div class="flex-1 min-w-0">
            <p class="text-sm font-medium text-foreground">{{ a.guardianFullName ?? '—' }}</p>
            <p class="text-xs text-muted-foreground">{{ refLabel('ACCESS_TYPE', a.accessTypeCode) }} · {{ fmt(a.validFrom) }} – {{ fmt(a.validTo) }}</p>
          </div>
          <StatusBadge entity="viewingAuthorization" :status="a.isRevoked ? 'revoked' : a.isCurrentlyValid ? 'active' : 'expired'" />
        </li>
      </ul>
    </StudentSection>
  </div>
</template>
