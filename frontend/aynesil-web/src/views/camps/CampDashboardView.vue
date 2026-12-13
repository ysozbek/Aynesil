<template>
  <div>
    <PageHeader :title="t('camp.dashboard.title')" :description="t('camp.dashboard.subtitle')">
      <button
        v-if="visible(Permissions.Camps.Read)"
        type="button"
        class="px-4 py-2 border border-border rounded-lg text-sm font-medium hover:bg-accent"
        @click="router.push({ name: 'camp-performance' })"
      >
        {{ t('camp.performance.link') }}
      </button>
      <button
        v-if="visible(Permissions.Camps.Create)"
        type="button"
        class="flex items-center gap-2 px-4 py-2 bg-primary text-primary-foreground rounded-lg text-sm font-medium hover:opacity-90"
        @click="router.push({ name: 'camp-new' })"
      >
        <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 4v16m8-8H4" />
        </svg>
        {{ t('camp.new') }}
      </button>
    </PageHeader>

    <p v-if="campStore.error" class="mb-4 text-sm text-red-600 bg-red-50 rounded-lg px-3 py-2">{{ campStore.error }}</p>

    <div class="grid grid-cols-2 md:grid-cols-4 gap-4 mb-6">
      <div class="rounded-xl border border-border bg-card p-5 shadow-sm">
        <p class="text-2xl font-bold text-primary">{{ campStore.campList.totalCount }}</p>
        <p class="text-xs text-muted-foreground mt-1">{{ t('camp.dashboard.totalCamps') }}</p>
      </div>
      <div class="rounded-xl border border-border bg-card p-5 shadow-sm">
        <p class="text-2xl font-bold text-green-600">{{ activeCamps.length }}</p>
        <p class="text-xs text-muted-foreground mt-1">{{ t('camp.dashboard.activeCamps') }}</p>
      </div>
      <div class="rounded-xl border border-border bg-card p-5 shadow-sm">
        <p class="text-2xl font-bold text-amber-600">{{ totalEnrolled }}</p>
        <p class="text-xs text-muted-foreground mt-1">{{ t('camp.dashboard.totalEnrolled') }}</p>
      </div>
      <div class="rounded-xl border border-border bg-card p-5 shadow-sm">
        <p class="text-2xl font-bold text-blue-600">{{ totalPeriods }}</p>
        <p class="text-xs text-muted-foreground mt-1">{{ t('camp.dashboard.totalPeriods') }}</p>
      </div>
    </div>

    <div class="flex items-center justify-between mb-3">
      <h3 class="font-semibold text-foreground">{{ t('camp.dashboard.activeCampsList') }}</h3>
      <button class="text-xs text-primary hover:underline" @click="router.push({ name: 'camps' })">
        {{ t('common.viewAll') }}
      </button>
    </div>

    <DataTable
      :columns="columns"
      :rows="activeCamps as unknown as Row[]"
      :loading="campStore.loading"
      :empty-text="t('camp.dashboard.noCamps')"
      @row-click="(row) => router.push({ name: 'camp-detail', params: { id: row.id as string } })"
    >
      <template #cell-code="{ value }">
        <span class="font-mono text-xs text-muted-foreground">{{ value }}</span>
      </template>
      <template #cell-name="{ value }">
        <span class="font-medium text-foreground">{{ value }}</span>
      </template>
      <template #cell-location="{ value }">
        <span class="text-muted-foreground">{{ value ?? '—' }}</span>
      </template>
      <template #cell-capacity="{ value }">{{ value ?? '—' }}</template>
    </DataTable>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { useCampStore } from '@/stores/camp.store'
import { useModule } from '@/composables/useModule'
import { Modules } from '@/constants/modules'
import { Permissions } from '@/constants/permissions'
import PageHeader from '@/components/shared/PageHeader.vue'
import DataTable from '@/components/shared/DataTable.vue'
import type { Column } from '@/components/shared/DataTable.vue'

type Row = Record<string, unknown>

const { t } = useI18n()
const router = useRouter()
const campStore = useCampStore()
const { visible } = useModule(Modules.Camps)

const columns = computed<Column<Row>[]>(() => [
  { key: 'code', label: t('camp.fields.code'), width: '160px' },
  { key: 'name', label: t('camp.fields.name') },
  { key: 'location', label: t('camp.fields.location') },
  { key: 'capacity', label: t('camp.fields.capacity'), width: '110px', align: 'center' },
  { key: 'periodCount', label: t('camp.fields.periods'), width: '110px', align: 'center' },
])

const activeCamps = computed(() => campStore.campList.items.filter((c) => c.isActive))
const totalPeriods = computed(() => campStore.campList.items.reduce((acc, c) => acc + c.periodCount, 0))
/** Kayıt sayısı liste DTO'sunda yok; performans özetindeki (kamp başına) toplam kayıtlardan. */
const totalEnrolled = computed(() => campStore.performance.reduce((acc, p) => acc + p.totalEnrolled, 0))

onMounted(async () => {
  await campStore.fetchCamps({ pageSize: 50 })
  await campStore.fetchPerformance()
})
</script>
