<template>
  <div>
    <PageHeader :title="t('portal.notifications.title')" :description="t('portal.notifications.subtitle')" />

    <div v-if="store.loading" class="space-y-2">
      <div v-for="i in 4" :key="i" class="h-20 rounded-xl bg-accent animate-pulse" />
    </div>

    <div v-else-if="!store.portalNotifications.length" class="rounded-xl border border-border bg-card shadow-sm py-12 text-center text-sm text-muted-foreground">
      {{ t('portal.notifications.noNotifications') }}
    </div>

    <template v-else>
      <div class="rounded-xl border border-border bg-card shadow-sm overflow-hidden divide-y divide-border">
        <div
          v-for="n in store.portalNotifications"
          :key="n.id"
          :class="['flex items-start gap-3 px-4 py-3 border-l-4', n.isRead ? 'border-l-transparent' : 'border-l-primary']"
        >
          <span :class="['w-2 h-2 rounded-full mt-1.5 shrink-0', n.isRead ? 'bg-gray-300' : 'bg-primary']" />
          <div class="flex-1 min-w-0">
            <p v-if="n.subject" :class="['text-sm text-foreground', n.isRead ? '' : 'font-semibold']">{{ n.subject }}</p>
            <p class="text-sm text-muted-foreground mt-0.5 whitespace-pre-line">{{ n.body }}</p>
            <p class="text-xs text-muted-foreground mt-1">{{ formatDateTime(n.createdAt) }}</p>
          </div>
          <div class="flex flex-col items-end gap-1.5 shrink-0">
            <span v-if="!n.isRead" class="px-2 py-0.5 rounded-full text-xs font-medium bg-primary/10 text-primary">
              {{ t('portal.notifications.unread') }}
            </span>
            <span v-if="n.categoryCode" class="px-2 py-0.5 rounded-full text-xs font-medium bg-accent text-muted-foreground">
              {{ refLabel('NOTIFICATION_CATEGORY', n.categoryCode) }}
            </span>
          </div>
        </div>
      </div>

      <div v-if="store.notificationPage > 1 || store.notificationHasNext" class="flex items-center justify-center gap-2 mt-4">
        <button
          class="px-3 py-1.5 text-sm rounded-lg border border-border hover:bg-accent disabled:opacity-40"
          :disabled="store.notificationPage <= 1"
          @click="load(store.notificationPage - 1)"
        >
          ‹
        </button>
        <span class="px-3 text-sm text-muted-foreground">{{ store.notificationPage }}</span>
        <button
          class="px-3 py-1.5 text-sm rounded-lg border border-border hover:bg-accent disabled:opacity-40"
          :disabled="!store.notificationHasNext"
          @click="load(store.notificationPage + 1)"
        >
          ›
        </button>
      </div>
    </template>
  </div>
</template>

<script setup lang="ts">
import { onMounted } from 'vue'
import { useParentPortalStore } from '@/stores/parentPortal.store'
import { useRefLabels } from '@/composables/useRefLabels'
import { useI18n } from 'vue-i18n'
import PageHeader from '@/components/shared/PageHeader.vue'

const { refLabel } = useRefLabels(['NOTIFICATION_CATEGORY'])

const store = useParentPortalStore()
const { t } = useI18n()

function formatDateTime(d: string): string {
  return new Date(d).toLocaleString('tr-TR', { dateStyle: 'medium', timeStyle: 'short' })
}

function load(page = 1) {
  store.fetchPortalNotifications(page, 20)
}

onMounted(() => load())
</script>
