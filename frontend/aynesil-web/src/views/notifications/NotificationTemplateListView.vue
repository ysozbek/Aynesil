<template>
  <div>
    <PageHeader :title="t('notification.templates.title')" :description="t('notification.templates.subtitle')">
      <button
        v-if="can(Permissions.NotificationTemplates.Create)"
        class="flex items-center gap-2 px-4 py-2 bg-primary text-primary-foreground rounded-lg text-sm font-medium hover:opacity-90"
        @click="router.push({ name: 'notification-template-new' })"
      >
        <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 4v16m8-8H4" />
        </svg>
        {{ t('notification.templates.create') }}
      </button>
    </PageHeader>

    <p v-if="store.error" class="mb-4 text-sm text-red-600 bg-red-50 rounded-lg px-3 py-2">{{ store.error }}</p>

    <div class="mb-4 flex flex-wrap items-end gap-3">
      <div class="flex-1 min-w-[160px]">
        <label class="block text-xs font-medium text-muted-foreground mb-1">{{ t('common.search') }}</label>
        <input
          v-model="filters.search"
          type="text"
          :placeholder="t('common.search')"
          class="w-full h-9 px-3 text-sm rounded-lg border border-border bg-transparent focus:outline-none focus:ring-1 focus:ring-primary"
          @keyup.enter="load(1)"
        />
      </div>
      <div>
        <label class="block text-xs font-medium text-muted-foreground mb-1">{{ t('common.status') }}</label>
        <select v-model="filters.isActive" class="h-9 px-3 text-sm rounded-lg border border-border bg-transparent" @change="load(1)">
          <option value="">{{ t('common.allStatuses') }}</option>
          <option value="true">{{ t('common.active') }}</option>
          <option value="false">{{ t('common.passive') }}</option>
        </select>
      </div>
      <button class="h-9 px-3 text-sm rounded-lg border border-border hover:bg-accent" @click="load(1)">
        {{ t('common.filter') }}
      </button>
    </div>

    <DataTable
      :columns="columns"
      :rows="store.templateList.items as unknown as Row[]"
      :loading="store.loading"
      :empty-text="t('common.noData')"
    >
      <template #cell-code="{ value }">
        <span class="font-mono text-xs text-foreground">{{ value }}</span>
      </template>
      <template #cell-categoryCode="{ value }">
        <span class="text-muted-foreground">{{ refLabel('NOTIFICATION_CATEGORY', value as string | null) }}</span>
      </template>
      <template #cell-typeCode="{ value }">
        <span class="text-muted-foreground">{{ refLabel('NOTIFICATION_TYPE', value as string | null) }}</span>
      </template>
      <template #cell-isActive="{ value }">
        <StatusBadge :value="Boolean(value)" />
      </template>
      <template #cell-updatedAt="{ value }">
        <span class="text-muted-foreground">{{ formatDate(value as string) }}</span>
      </template>
      <template #actions="{ row }">
        <div class="flex items-center justify-end gap-1" @click.stop>
          <button
            v-if="can(Permissions.NotificationTemplates.Update)"
            class="px-2.5 py-1 text-xs rounded-lg border border-border hover:bg-accent"
            @click="router.push({ name: 'notification-template-edit', params: { id: row.id as string } })"
          >
            {{ t('common.edit') }}
          </button>
          <button
            v-if="can(Permissions.NotificationTemplates.Delete)"
            class="px-2.5 py-1 text-xs rounded-lg border border-border text-red-600 hover:bg-red-50"
            @click="deleteId = row.id as string"
          >
            {{ t('common.delete') }}
          </button>
        </div>
      </template>
    </DataTable>

    <div class="mt-4">
      <Pagination
        :page="store.templateList.page"
        :page-size="store.templateList.pageSize"
        :total-count="store.templateList.totalCount"
        :total-pages="store.templateList.totalPages"
        :has-previous-page="store.templateList.hasPreviousPage"
        :has-next-page="store.templateList.hasNextPage"
        @update:page="(p) => load(p)"
        @update:page-size="(s) => { pageSize = s; load(1) }"
      />
    </div>

    <ConfirmModal
      :open="deleteId !== null"
      :title="t('notification.templates.deleteTitle')"
      :message="t('notification.templates.deleteMessage')"
      :confirm-label="t('common.delete')"
      :loading="store.saving"
      @confirm="doDelete"
      @cancel="deleteId = null"
    />
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { useNotificationTemplateStore } from '@/stores/notificationTemplate.store'
import { usePermission } from '@/composables/usePermission'
import { useRefLabels } from '@/composables/useRefLabels'
import { Permissions } from '@/constants/permissions'
import PageHeader from '@/components/shared/PageHeader.vue'
import DataTable from '@/components/shared/DataTable.vue'
import Pagination from '@/components/shared/Pagination.vue'
import ConfirmModal from '@/components/shared/ConfirmModal.vue'
import StatusBadge from '@/components/shared/StatusBadge.vue'
import type { Column } from '@/components/shared/DataTable.vue'

type Row = Record<string, unknown>

const { t } = useI18n()
const router = useRouter()
const { can } = usePermission()
const { refLabel } = useRefLabels(['NOTIFICATION_CATEGORY', 'NOTIFICATION_TYPE'])
const store = useNotificationTemplateStore()

const filters = ref({ isActive: '', search: '' })
const pageSize = ref(20)
const deleteId = ref<string | null>(null)

const columns = computed<Column<Row>[]>(() => [
  { key: 'code', label: t('notification.templates.code') },
  { key: 'categoryCode', label: t('notification.templates.category'), width: '180px' },
  { key: 'typeCode', label: t('notification.templates.type'), width: '200px' },
  { key: 'isActive', label: t('common.status'), width: '110px' },
  { key: 'updatedAt', label: t('common.updatedAt'), width: '150px' },
])

function load(page = 1) {
  store.fetchTemplates({
    page,
    pageSize: pageSize.value,
    isActive: filters.value.isActive === '' ? undefined : filters.value.isActive === 'true',
    search: filters.value.search || undefined,
  })
}

function formatDate(d?: string): string {
  return d ? new Date(d).toLocaleDateString('tr-TR') : '—'
}

async function doDelete() {
  if (!deleteId.value) return
  try {
    await store.deleteTemplate(deleteId.value)
    deleteId.value = null
    load(store.templateList.page)
  } catch (e: unknown) {
    store.error = (e as Error).message
    deleteId.value = null
  }
}

onMounted(() => load())
</script>
