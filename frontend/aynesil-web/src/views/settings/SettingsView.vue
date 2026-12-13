<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import type { RouteLocationRaw } from 'vue-router'
import PageHeader from '@/components/shared/PageHeader.vue'
import { usePermission } from '@/composables/usePermission'
import { useAuthStore } from '@/stores/auth.store'
import { Permissions } from '@/constants/permissions'

const { t } = useI18n()
const { can } = usePermission()
const auth = useAuthStore()

interface SettingsLink {
  key: string
  to: RouteLocationRaw
}

// Her kart mevcut bir ekrana gider; yalnızca kullanıcının açabildikleri gösterilir.
const links = computed<SettingsLink[]>(() => {
  const items: SettingsLink[] = []
  const corporationId = auth.user?.corporationId
  if (corporationId && can(Permissions.Corporation.Read)) {
    items.push({ key: 'corporation', to: { name: 'corporation-settings', params: { id: corporationId } } })
  }
  if (can(Permissions.NotificationTemplates.Read)) {
    items.push({ key: 'notificationTemplates', to: { name: 'notification-templates' } })
  }
  if (can(Permissions.NotificationTriggers.Manage)) {
    items.push({ key: 'notificationTriggers', to: { name: 'notification-triggers' } })
  }
  items.push({ key: 'notificationPreferences', to: { name: 'notification-preferences' } })
  if (can(Permissions.RefData.Read)) {
    items.push({ key: 'referenceData', to: { name: 'reference-data' } })
  }
  return items
})
</script>

<template>
  <div>
    <PageHeader :title="t('navigation.settings')" :description="t('settings.subtitle')" />

    <div class="grid gap-4 md:grid-cols-2 max-w-5xl">
      <RouterLink
        v-for="link in links"
        :key="link.key"
        :to="link.to"
        class="group rounded-xl border border-border bg-card shadow-sm p-5 hover:border-primary/50 hover:bg-accent/30 transition-colors"
      >
        <div class="flex items-center justify-between gap-3">
          <h2 class="text-base font-semibold text-foreground">{{ t(`settings.links.${link.key}.title`) }}</h2>
          <span class="text-muted-foreground group-hover:text-primary" aria-hidden="true">→</span>
        </div>
        <p class="mt-1 text-sm text-muted-foreground">{{ t(`settings.links.${link.key}.description`) }}</p>
      </RouterLink>
    </div>
  </div>
</template>
