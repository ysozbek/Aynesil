<template>
  <div class="space-y-4">
    <div v-if="store.loading" class="space-y-2">
      <div v-for="i in 3" :key="i" class="h-16 rounded-xl bg-accent animate-pulse" />
    </div>

    <div v-else-if="!store.packages.length" class="rounded-xl border border-border bg-card shadow-sm py-10 text-center text-sm text-muted-foreground">
      {{ t('portal.packages.noPackages') }}
    </div>

    <div v-else class="grid grid-cols-1 md:grid-cols-2 gap-4">
      <div v-for="pkg in store.packages" :key="pkg.id" class="rounded-xl border border-border bg-card shadow-sm p-5">
        <div class="flex items-start justify-between gap-4">
          <div>
            <StatusBadge entity="studentPackage" :status="pkg.status" />
            <p v-if="pkg.expiresOn" class="text-xs text-muted-foreground mt-2">
              {{ t('portal.packages.expiresOn') }}: {{ formatDate(pkg.expiresOn) }}
            </p>
          </div>
          <div class="text-right">
            <p class="text-2xl font-bold text-primary">{{ pkg.remainingCredits }}</p>
            <p class="text-xs text-muted-foreground">{{ t('portal.packages.remainingCredits') }} / {{ pkg.totalCredits }}</p>
          </div>
        </div>
        <div class="mt-4">
          <div class="w-full h-2 rounded-full bg-accent overflow-hidden">
            <div class="h-2 rounded-full bg-primary transition-all" :style="{ width: `${remainingPct(pkg)}%` }" />
          </div>
          <p class="text-xs text-muted-foreground mt-1 text-right">%{{ remainingPct(pkg) }} {{ t('portal.packages.remaining') }}</p>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { onMounted } from 'vue'
import { useParentPortalStore } from '@/stores/parentPortal.store'
import StatusBadge from '@/components/shared/StatusBadge.vue'
import { useI18n } from 'vue-i18n'

const props = defineProps<{ studentId: string }>()
const store = useParentPortalStore()
const { t } = useI18n()

function remainingPct(pkg: { remainingCredits: number; totalCredits: number }): number {
  if (!pkg.totalCredits) return 0
  return Math.round(Math.min((pkg.remainingCredits / pkg.totalCredits) * 100, 100))
}

function formatDate(d: string): string {
  return new Date(d).toLocaleDateString('tr-TR')
}

onMounted(() => store.fetchPackages(props.studentId))
</script>
