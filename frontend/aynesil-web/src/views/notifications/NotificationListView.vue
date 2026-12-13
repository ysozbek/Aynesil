<template>
  <div>
    <PageHeader :title="t('notification.list.title')" :description="t('notification.list.subtitle')">
      <button
        class="px-4 py-2 border border-border rounded-lg text-sm font-medium hover:bg-accent disabled:opacity-50"
        :disabled="store.saving || store.unreadCount === 0"
        @click="markAll"
      >
        {{ store.saving ? t('common.saving') : t('notification.actions.markAllRead') }}
      </button>
    </PageHeader>

    <div class="mb-4 flex flex-wrap items-end gap-3">
      <div>
        <label class="block text-xs font-medium text-muted-foreground mb-1">{{ t('notification.filter.isRead') }}</label>
        <select v-model="filters.isRead" class="h-9 px-3 text-sm rounded-lg border border-border bg-transparent" @change="load(1)">
          <option value="">{{ t('common.allStatuses') }}</option>
          <option value="false">{{ t('notification.filter.unreadOnly') }}</option>
          <option value="true">{{ t('notification.filter.readOnly') }}</option>
        </select>
      </div>
      <div>
        <label class="block text-xs font-medium text-muted-foreground mb-1">{{ t('notification.filter.from') }}</label>
        <DateInput v-model="filters.from" type="date" class="h-9 px-3 text-sm rounded-lg border border-border bg-transparent" @change="load(1)" />
      </div>
      <div>
        <label class="block text-xs font-medium text-muted-foreground mb-1">{{ t('notification.filter.to') }}</label>
        <DateInput v-model="filters.to" type="date" class="h-9 px-3 text-sm rounded-lg border border-border bg-transparent" @change="load(1)" />
      </div>
    </div>

    <div v-if="store.loading" class="space-y-2">
      <div v-for="i in 5" :key="i" class="h-20 rounded-xl bg-accent animate-pulse" />
    </div>

    <div
      v-else-if="!store.notificationList.items.length"
      class="rounded-xl border border-border bg-card shadow-sm py-12 text-center text-sm text-muted-foreground"
    >
      {{ t('common.noData') }}
    </div>

    <div v-else class="rounded-xl border border-border bg-card shadow-sm overflow-hidden divide-y divide-border">
      <div
        v-for="n in store.notificationList.items"
        :key="n.id"
        :class="['flex items-start gap-3 px-4 py-3 cursor-pointer transition-colors hover:bg-accent/30 border-l-4',
                 n.isRead ? 'border-l-transparent' : 'border-l-primary']"
        @click="openDetail(n.id)"
      >
        <span :class="['w-2 h-2 rounded-full mt-1.5 shrink-0', n.isRead ? 'bg-gray-300' : 'bg-primary']" />
        <div class="flex-1 min-w-0">
          <p :class="['text-sm text-foreground', n.isRead ? '' : 'font-semibold']">{{ n.subject ?? t('notification.noSubject') }}</p>
          <p class="text-sm text-muted-foreground line-clamp-2 mt-0.5">{{ n.body }}</p>
          <p class="text-xs text-muted-foreground mt-1">{{ formatDateTime(n.createdAt) }}</p>
        </div>
        <div class="flex flex-col items-end gap-1.5 shrink-0">
          <span v-if="n.categoryCode" class="px-2 py-0.5 rounded-full text-xs font-medium bg-accent text-muted-foreground">
            {{ refLabel('NOTIFICATION_CATEGORY', n.categoryCode) }}
          </span>
          <button
            v-if="!n.isRead"
            class="px-2.5 py-1 text-xs rounded-lg border border-border hover:bg-accent"
            @click.stop="markOne(n.id)"
          >
            {{ t('notification.actions.markRead') }}
          </button>
        </div>
      </div>
    </div>

    <div class="mt-4">
      <Pagination
        :page="store.notificationList.page"
        :page-size="store.notificationList.pageSize"
        :total-count="store.notificationList.totalCount"
        :total-pages="store.notificationList.totalPages"
        :has-previous-page="store.notificationList.hasPreviousPage"
        :has-next-page="store.notificationList.hasNextPage"
        @update:page="(p) => load(p)"
        @update:page-size="(s) => { pageSize = s; load(1) }"
      />
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import PageHeader from '@/components/shared/PageHeader.vue'
import Pagination from '@/components/shared/Pagination.vue'
import { useNotificationStore } from '@/stores/notification.store'
import { dateRangeToIso } from '@/utils/datetime'
import { useRefLabels } from '@/composables/useRefLabels'
import DateInput from '@/components/shared/DateInput.vue'

const { refLabel } = useRefLabels(['NOTIFICATION_CATEGORY'])

const store = useNotificationStore()
const router = useRouter()

const { t } = useI18n()
const filters = ref({ isRead: '', from: '', to: '' })
const pageSize = ref(20)

function load(page = 1) {
  store.fetchNotifications({
    page,
    pageSize: pageSize.value,
    isRead: filters.value.isRead === '' ? undefined : filters.value.isRead === 'true',
    ...dateRangeToIso(filters.value.from, filters.value.to),
  })
}

function formatDateTime(d: string): string {
  return new Date(d).toLocaleString('tr-TR', { dateStyle: 'medium', timeStyle: 'short' })
}

async function markOne(id: string) {
  await store.markRead(id)
}

async function markAll() {
  await store.markAllRead()
}

function openDetail(id: string) {
  router.push({ name: 'notification-detail', params: { id } })
}

onMounted(() => {
  load()
  store.fetchUnreadCount()
})
</script>
