<template>
  <div class="space-y-4">
    <div v-if="store.loading" class="space-y-2">
      <div v-for="i in 3" :key="i" class="h-16 rounded-xl bg-accent animate-pulse" />
    </div>

    <div v-else-if="!store.meetingHistory.length" class="rounded-xl border border-border bg-card shadow-sm py-10 text-center text-sm text-muted-foreground">
      {{ t('portal.meetings.noMeetings') }}
    </div>

    <div v-else class="w-full overflow-x-auto rounded-xl border border-border bg-card shadow-sm">
        <table class="w-full">
          <thead class="border-b border-border bg-accent/40">
            <tr>
              <th class="px-4 py-3 text-left text-sm font-semibold text-foreground whitespace-nowrap">{{ t('portal.meetings.title') }}</th>
              <th class="px-4 py-3 text-left text-sm font-semibold text-foreground whitespace-nowrap">{{ t('portal.meetings.date') }}</th>
              <th class="px-4 py-3 text-left text-sm font-semibold text-foreground whitespace-nowrap">{{ t('common.status') }}</th>
              <th class="px-4 py-3 text-left text-sm font-semibold text-foreground whitespace-nowrap">{{ t('portal.meetings.attendance') }}</th>
            </tr>
          </thead>
          <tbody class="divide-y divide-border">
            <tr v-for="m in store.meetingHistory" :key="m.id" class="hover:bg-accent/30">
              <td class="px-4 py-3 text-sm text-foreground font-medium">{{ m.title }}</td>
              <td class="px-4 py-3 text-sm text-foreground text-muted-foreground">{{ m.scheduledAt ? formatDateTime(m.scheduledAt) : '—' }}</td>
              <td class="px-4 py-3 text-sm text-foreground"><StatusBadge entity="meeting" :status="m.status" /></td>
              <td class="px-4 py-3 text-sm text-foreground">
                <StatusBadge v-if="m.guardianAttendance" entity="meetingAttendance" :status="m.guardianAttendance" />
                <span v-else class="text-muted-foreground">—</span>
              </td>
            </tr>
          </tbody>
        </table>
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

function formatDateTime(d: string): string {
  return new Date(d).toLocaleString('tr-TR', { dateStyle: 'medium', timeStyle: 'short' })
}
onMounted(() => store.fetchMeetings(props.studentId))
</script>
