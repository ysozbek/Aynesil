<template>
  <div>
    <PageHeader :title="t('notification.triggers.title')" :description="t('notification.triggers.subtitle')" />

    <p v-if="error" class="mb-4 text-sm text-red-600 bg-red-50 rounded-lg px-3 py-2">{{ error }}</p>
    <p v-else-if="notice" class="mb-4 text-sm text-green-700 bg-green-50 rounded-lg px-3 py-2">{{ notice }}</p>

    <DataTable
      :columns="columns"
      :rows="rows as unknown as Row[]"
      :loading="loading"
      :empty-text="t('notification.triggers.empty')"
    >
      <template #cell-triggerCode="{ value }">
        <span class="font-medium text-foreground">{{ refLabel('NOTIFICATION_TYPE', value as string) }}</span>
      </template>
      <template #cell-templateCode="{ value }">
        <span class="font-mono text-xs text-muted-foreground">{{ value ?? '—' }}</span>
      </template>
      <template #cell-offsetMinutes="{ value }">
        <span class="text-muted-foreground">{{ formatOffset(value as number) }}</span>
      </template>
      <template #cell-isActive="{ row }">
        <span
          class="inline-flex items-center rounded-full px-2 py-0.5 text-xs font-medium"
          :class="row.isActive ? 'bg-green-50 text-green-700' : 'bg-amber-50 text-amber-700'"
        >
          {{ row.isActive ? t('notification.triggers.running') : t('notification.triggers.paused') }}
        </span>
      </template>
      <template #actions="{ row }">
        <div class="flex items-center justify-end" @click.stop>
          <span v-if="!row.corporationId" class="text-xs text-muted-foreground">
            {{ t('notification.triggers.platformDefault') }}
          </span>
          <button
            v-else
            :disabled="busyId === row.id"
            class="px-2.5 py-1 text-xs rounded-lg border border-border hover:bg-accent disabled:opacity-50"
            @click="toggle(row as unknown as NotificationTriggerConfigListItemDto)"
          >
            {{ row.isActive ? t('notification.triggers.pause') : t('notification.triggers.resume') }}
          </button>
        </div>
      </template>
    </DataTable>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { notificationService } from '@/services/notification.service'
import { useRefLabels } from '@/composables/useRefLabels'
import PageHeader from '@/components/shared/PageHeader.vue'
import DataTable from '@/components/shared/DataTable.vue'
import type { Column } from '@/components/shared/DataTable.vue'
import type { NotificationTriggerConfigListItemDto } from '@/types/notification.types'

type Row = Record<string, unknown>

const { t } = useI18n()
const { refLabel } = useRefLabels(['NOTIFICATION_TYPE'])

const rows = ref<NotificationTriggerConfigListItemDto[]>([])
const loading = ref(false)
const busyId = ref<string | null>(null)
const error = ref<string | null>(null)
const notice = ref<string | null>(null)

const columns = computed<Column<Row>[]>(() => [
  { key: 'triggerCode', label: t('notification.triggers.event') },
  { key: 'templateCode', label: t('notification.triggers.template'), width: '200px' },
  { key: 'offsetMinutes', label: t('notification.triggers.timing'), width: '160px' },
  { key: 'channelCount', label: t('notification.triggers.channels'), width: '90px' },
  { key: 'isActive', label: t('common.status'), width: '130px' },
])

/** -1440 → "1 gün önce", 90 → "90 dakika sonra", 0 → "Olay anında". */
function formatOffset(minutes: number): string {
  if (!minutes) return t('notification.triggers.atEvent')
  const abs = Math.abs(minutes)
  const amount = abs % 1440 === 0
    ? t('notification.triggers.days', { n: abs / 1440 })
    : abs % 60 === 0
      ? t('notification.triggers.hours', { n: abs / 60 })
      : t('notification.triggers.minutes', { n: abs })
  return t(minutes < 0 ? 'notification.triggers.before' : 'notification.triggers.after', { amount })
}

async function load() {
  loading.value = true
  error.value = null
  try {
    const res = await notificationService.listTriggers()
    if (res.success && res.data) rows.value = res.data.items
  } catch (e: unknown) {
    error.value = (e as Error).message
  } finally {
    loading.value = false
  }
}

async function toggle(row: NotificationTriggerConfigListItemDto) {
  busyId.value = row.id
  error.value = null
  notice.value = null
  try {
    const res = await notificationService.setTriggerActive(row.id, !row.isActive)
    if (!res.success || !res.data) throw new Error(res.message)
    const updated = res.data
    rows.value = rows.value.map(r => (r.id === updated.id ? updated : r))
    notice.value = updated.isActive ? t('notification.triggers.resumedToast') : t('notification.triggers.pausedToast')
  } catch (e: unknown) {
    error.value = (e as Error).message
  } finally {
    busyId.value = null
  }
}

onMounted(load)
</script>
