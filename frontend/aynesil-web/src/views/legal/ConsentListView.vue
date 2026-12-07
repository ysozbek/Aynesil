<script setup lang="ts">
import { ConsentState } from '@/constants/statuses'
import { reactive, watch, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { useConsentStore } from '@/stores/consent.store'
import PageHeader from '@/components/shared/PageHeader.vue'
import DataTable from '@/components/shared/DataTable.vue'
import Pagination from '@/components/shared/Pagination.vue'
import type { Column } from '@/components/shared/DataTable.vue'
import StatusBadge from '@/components/shared/StatusBadge.vue'
import { templateRefLabel } from '@/utils/legalTemplate'
import type { ConsentListQuery, StudentConsentListItemDto } from '@/types/legal.types'
import { useRefLabels } from '@/composables/useRefLabels'

const { refLabel } = useRefLabels(['CONSENT_TYPE'])

const { t } = useI18n()
const router = useRouter()
const consentStore = useConsentStore()

const filters = reactive<ConsentListQuery>({
  page: 1,
  pageSize: 20,
  state: '',
})

const columns: Column<StudentConsentListItemDto>[] = [
  { key: 'studentFullName', label: t('legal.consent.fields.student') },
  { key: 'consentTypeCode', label: t('legal.consent.fields.consentType') },
  { key: 'templateCode', label: t('legal.consent.fields.template') },
  { key: 'grantedAt', label: t('legal.consent.fields.grantedAt'), width: '120px' },
  { key: 'validUntil', label: t('legal.consent.fields.validUntil'), width: '110px' },
  { key: 'state', label: t('common.status'), width: '120px' },
]

function formatDate(dt: unknown) {
  if (!dt) return '—'
  return new Date(String(dt)).toLocaleDateString('tr-TR')
}

function doFetch() {
  filters.page = 1
  consentStore.fetchConsents(filters)
}

function resetFilters() {
  filters.state = ''
  filters.page = 1
  consentStore.fetchConsents(filters)
}

watch(
  () => filters.page,
  () => consentStore.fetchConsents(filters)
)

onMounted(() => consentStore.fetchConsents(filters))
</script>

<template>
  <div>
    <PageHeader :title="t('legal.consent.list.title')" :description="t('legal.consent.list.subtitle')" />

    <div class="mb-4 flex flex-wrap items-end gap-3">
      <div>
        <label class="block text-xs font-medium text-muted-foreground mb-1">{{ t('common.status') }}</label>
        <select
          v-model="filters.state"
          class="h-9 px-3 text-sm rounded-lg border border-border bg-transparent"
          @change="doFetch"
        >
          <option value="">{{ t('common.allStatuses') }}</option>
          <option :value="ConsentState.Granted">{{ t('statusBadge.consent.granted') }}</option>
          <option :value="ConsentState.Withdrawn">{{ t('statusBadge.consent.withdrawn') }}</option>
          <option :value="ConsentState.Expired">{{ t('statusBadge.consent.expired') }}</option>
        </select>
      </div>
      <button
        @click="resetFilters"
        class="h-9 px-3 text-sm rounded-lg border border-border hover:bg-accent"
      >
        {{ t('common.cancel') }}
      </button>
    </div>

    <DataTable
      :columns="columns"
      :rows="consentStore.consents.items"
      :loading="consentStore.loading"
      :empty-text="t('legal.consent.list.noData')"
      @row-click="(row) => router.push({ name: 'consent-detail', params: { id: row.id } })"
    >
      <template #cell-studentFullName="{ value }">
        <span class="font-medium text-foreground">{{ value ?? '—' }}</span>
      </template>
      <template #cell-consentTypeCode="{ value }">
        <span class="text-muted-foreground">{{ refLabel('CONSENT_TYPE', value as string | null) }}</span>
      </template>
      <template #cell-templateCode="{ row }">
        <span class="text-muted-foreground">
          {{ templateRefLabel(row) ?? '—' }}
        </span>
      </template>
      <template #cell-grantedAt="{ value }">{{ formatDate(value) }}</template>
      <template #cell-validUntil="{ value }">{{ value ?? '—' }}</template>
      <template #cell-state="{ value }">
        <StatusBadge entity="consent" :status="String(value)" />
      </template>
      <template #actions="{ row }">
        <div class="flex items-center justify-end gap-1" @click.stop>
          <button
            @click="router.push({ name: 'consent-detail', params: { id: row.id } })"
            class="p-1.5 rounded-lg hover:bg-accent text-muted-foreground hover:text-foreground"
            :title="t('common.view')"
          >
            <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M15 12a3 3 0 11-6 0 3 3 0 016 0z" />
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M2.458 12C3.732 7.943 7.523 5 12 5c4.478 0 8.268 2.943 9.542 7-1.274 4.057-5.064 7-9.542 7-4.477 0-8.268-2.943-9.542-7z" />
            </svg>
          </button>
        </div>
      </template>
    </DataTable>

    <div class="mt-4">
      <Pagination
        :page="consentStore.consents.page"
        :page-size="consentStore.consents.pageSize"
        :total-count="consentStore.consents.totalCount"
        :total-pages="consentStore.consents.totalPages"
        :has-previous-page="consentStore.consents.hasPreviousPage"
        :has-next-page="consentStore.consents.hasNextPage"
        @update:page="(p) => { filters.page = p }"
        @update:page-size="(s) => { filters.pageSize = s; filters.page = 1; consentStore.fetchConsents(filters) }"
      />
    </div>
  </div>
</template>
