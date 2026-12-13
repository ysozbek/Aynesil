<template>
  <div>
    <PageHeader :title="t('notification.dashboard.title')" :description="t('notification.dashboard.subtitle')">
      <button
        v-if="can(Permissions.NotificationTemplates.Read)"
        class="px-4 py-2 border border-border rounded-lg text-sm font-medium hover:bg-accent"
        @click="router.push({ name: 'notification-templates' })"
      >
        {{ t('notification.nav.templates') }}
      </button>
      <button
        class="px-4 py-2 border border-border rounded-lg text-sm font-medium hover:bg-accent"
        @click="router.push({ name: 'notification-preferences' })"
      >
        {{ t('notification.nav.preferences') }}
      </button>
    </PageHeader>

    <div class="grid grid-cols-2 md:grid-cols-4 gap-4 mb-6">
      <div class="rounded-xl border border-border bg-card p-5 shadow-sm">
        <p class="text-2xl font-bold text-primary">{{ store.notificationList.totalCount }}</p>
        <p class="text-xs text-muted-foreground mt-1">{{ t('notification.dashboard.total') }}</p>
      </div>
      <div class="rounded-xl border border-border bg-card p-5 shadow-sm">
        <p class="text-2xl font-bold text-amber-600">{{ store.unreadCount }}</p>
        <p class="text-xs text-muted-foreground mt-1">{{ t('notification.dashboard.unread') }}</p>
      </div>
      <div class="rounded-xl border border-border bg-card p-5 shadow-sm">
        <p class="text-2xl font-bold text-green-600">%{{ readRate }}</p>
        <p class="text-xs text-muted-foreground mt-1">{{ t('notification.dashboard.readRate') }}</p>
      </div>
      <div class="rounded-xl border border-border bg-card p-5 shadow-sm">
        <p class="text-2xl font-bold text-foreground">{{ can(Permissions.NotificationTemplates.Read) ? templateStore.templateList.totalCount : '—' }}</p>
        <p class="text-xs text-muted-foreground mt-1">{{ t('notification.dashboard.templates') }}</p>
      </div>
    </div>

    <div class="rounded-xl border border-border bg-card shadow-sm overflow-hidden">
      <div class="flex items-center justify-between p-4 border-b border-border">
        <h3 class="font-semibold text-foreground">{{ t('notification.dashboard.recent') }}</h3>
        <button class="text-xs text-primary hover:underline" @click="router.push({ name: 'notification-list' })">
          {{ t('common.viewAll') }}
        </button>
      </div>
      <div v-if="store.loading" class="p-4 space-y-3">
        <div v-for="i in 4" :key="i" class="h-12 rounded-lg bg-accent animate-pulse" />
      </div>
      <div v-else-if="!store.notificationList.items.length" class="py-10 text-center text-sm text-muted-foreground">
        {{ t('common.noData') }}
      </div>
      <div v-else class="divide-y divide-border">
        <div
          v-for="n in store.notificationList.items.slice(0, 10)"
          :key="n.id"
          class="flex items-start gap-3 px-4 py-3 hover:bg-accent/30 cursor-pointer transition-colors"
          @click="router.push({ name: 'notification-detail', params: { id: n.id } })"
        >
          <span :class="['w-2 h-2 rounded-full mt-1.5 shrink-0', n.isRead ? 'bg-gray-300' : 'bg-primary']" />
          <div class="flex-1 min-w-0">
            <p class="text-sm font-medium text-foreground truncate">{{ n.subject ?? n.body.slice(0, 60) }}</p>
            <p class="text-xs text-muted-foreground mt-0.5">{{ formatDateTime(n.createdAt) }}</p>
          </div>
          <span v-if="n.categoryCode" class="px-2 py-0.5 rounded-full text-xs font-medium bg-accent text-muted-foreground shrink-0">
            {{ refLabel('NOTIFICATION_CATEGORY', n.categoryCode) }}
          </span>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { usePermission } from '@/composables/usePermission'
import { Permissions } from '@/constants/permissions'
import PageHeader from '@/components/shared/PageHeader.vue'
import { useNotificationStore } from '@/stores/notification.store'
import { useNotificationTemplateStore } from '@/stores/notificationTemplate.store'
import { useRefLabels } from '@/composables/useRefLabels'

const { refLabel } = useRefLabels(['NOTIFICATION_CATEGORY'])
const { t } = useI18n()
const router = useRouter()
const { can } = usePermission()

const store = useNotificationStore()
const templateStore = useNotificationTemplateStore()

const readRate = computed(() => {
  const total = store.notificationList.totalCount
  if (!total) return 0
  return Math.round(((total - Math.min(store.unreadCount, total)) / total) * 100)
})

function formatDateTime(d: string): string {
  return new Date(d).toLocaleString('tr-TR', { dateStyle: 'medium', timeStyle: 'short' })
}

onMounted(async () => {
  await Promise.all([
    store.fetchNotifications({ page: 1, pageSize: 20 }),
    store.fetchUnreadCount(),
    can(Permissions.NotificationTemplates.Read) ? templateStore.fetchTemplates({ page: 1, pageSize: 1 }) : Promise.resolve(),
  ])
})
</script>
