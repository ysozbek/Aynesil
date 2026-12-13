<template>
  <div>
    <PageHeader :title="t('notification.list.title')">
      <button class="px-4 py-2 text-sm rounded-lg border border-border hover:bg-accent" @click="router.back()">
        {{ t('common.back') }}
      </button>
    </PageHeader>

    <div v-if="store.loading" class="max-w-3xl py-16 text-center text-sm text-muted-foreground">
      {{ t('common.loading') }}
    </div>

    <div v-else-if="notification" class="max-w-3xl rounded-xl border border-border bg-card shadow-sm">
      <div class="flex items-start justify-between gap-4 p-6 border-b border-border">
        <div>
          <h2 class="text-lg font-semibold text-foreground">{{ notification.subject ?? t('notification.noSubject') }}</h2>
          <div class="flex flex-wrap gap-2 mt-2">
            <span v-if="notification.categoryCode" class="px-2 py-0.5 rounded-full text-xs font-medium bg-accent text-muted-foreground">
              {{ refLabel('NOTIFICATION_CATEGORY', notification.categoryCode) }}
            </span>
            <span
              :class="['px-2 py-0.5 rounded-full text-xs font-medium',
                       notification.isRead ? 'bg-gray-100 text-gray-600' : 'bg-primary/10 text-primary']"
            >
              {{ notification.isRead ? t('notification.read') : t('notification.unread') }}
            </span>
          </div>
        </div>
        <button
          v-if="!notification.isRead"
          class="px-3 py-1.5 text-sm rounded-lg border border-border hover:bg-accent disabled:opacity-50 shrink-0"
          :disabled="store.saving"
          @click="markRead"
        >
          {{ t('notification.actions.markRead') }}
        </button>
      </div>

      <p class="p-6 whitespace-pre-wrap text-sm text-foreground leading-relaxed">{{ notification.body }}</p>

      <dl class="grid grid-cols-1 sm:grid-cols-3 gap-4 px-6 py-4 border-t border-border text-sm">
        <div>
          <dt class="text-xs text-muted-foreground">{{ t('common.createdAt') }}</dt>
          <dd class="text-foreground mt-0.5">{{ formatDateTime(notification.createdAt) }}</dd>
        </div>
        <div v-if="notification.readAt">
          <dt class="text-xs text-muted-foreground">{{ t('notification.readAt') }}</dt>
          <dd class="text-foreground mt-0.5">{{ formatDateTime(notification.readAt) }}</dd>
        </div>
        <div>
          <dt class="text-xs text-muted-foreground">{{ t('common.status') }}</dt>
          <dd class="text-foreground mt-0.5">{{ statusLabel(notification.status) }}</dd>
        </div>
      </dl>
    </div>

    <div v-else class="max-w-3xl rounded-xl border border-border bg-card shadow-sm py-12 text-center text-sm text-muted-foreground">
      {{ t('errors.notFound') }}
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, computed, onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import PageHeader from '@/components/shared/PageHeader.vue'
import { useNotificationStore } from '@/stores/notification.store'
import type { NotificationListItemDto } from '@/types/notification.types'
import { useRefLabels } from '@/composables/useRefLabels'

const { refLabel } = useRefLabels(['NOTIFICATION_CATEGORY'])

const { t, te } = useI18n()
const route = useRoute()
const router = useRouter()

function statusLabel(status: string): string {
  const key = `notification.statuses.${status}`
  return te(key) ? t(key) : status
}
const store = useNotificationStore()
const id = computed(() => route.params.id as string)

const notification = computed<NotificationListItemDto | undefined>(() =>
  store.notificationList.items.find(n => n.id === id.value)
)

function formatDateTime(d: string): string {
  return new Date(d).toLocaleString('tr-TR', { dateStyle: 'long', timeStyle: 'short' })
}

async function markRead() {
  await store.markRead(id.value)
}

onMounted(async () => {
  if (!notification.value) {
    await store.fetchNotifications({ page: 1, pageSize: 100 })
  }
  if (notification.value && !notification.value.isRead) {
    await markRead()
  }
})
</script>
