<template>
  <div class="space-y-6">
    <div v-if="store.loading" class="space-y-2">
      <div v-for="i in 3" :key="i" class="h-16 rounded-xl bg-accent animate-pulse" />
    </div>

    <template v-else>
      <section>
        <h3 class="text-sm font-semibold text-foreground mb-2">{{ t('portal.sessions.upcoming') }}</h3>
        <div v-if="upcomingSessions.length" class="rounded-xl border border-border bg-card shadow-sm overflow-hidden divide-y divide-border">
          <div v-for="s in upcomingSessions" :key="s.id" class="flex items-center justify-between gap-4 px-4 py-3 border-l-4 border-l-primary">
            <div class="min-w-0">
              <p class="text-sm font-medium text-foreground">{{ s.title ?? t('portal.sessions.session') }}</p>
              <p class="text-xs text-muted-foreground">{{ formatDateTime(s.startsAt) }} – {{ formatTime(s.endsAt) }}</p>
            </div>
            <StatusBadge entity="session" :status="s.status" />
          </div>
        </div>
        <p v-else class="text-sm text-muted-foreground">{{ t('portal.sessions.noUpcoming') }}</p>
      </section>

      <section>
        <h3 class="text-sm font-semibold text-foreground mb-2">{{ t('portal.sessions.history') }}</h3>
        <div class="w-full overflow-x-auto rounded-xl border border-border bg-card shadow-sm">
          <table class="w-full">
            <thead class="border-b border-border bg-accent/40">
              <tr>
                <th class="px-4 py-3 text-left text-sm font-semibold text-foreground whitespace-nowrap">{{ t('portal.sessions.title') }}</th>
                <th class="px-4 py-3 text-left text-sm font-semibold text-foreground whitespace-nowrap">{{ t('portal.sessions.date') }}</th>
                <th class="px-4 py-3 text-left text-sm font-semibold text-foreground whitespace-nowrap">{{ t('common.status') }}</th>
              </tr>
            </thead>
            <tbody class="divide-y divide-border">
              <tr v-if="!store.sessionList.length">
                <td colspan="3" class="px-4 py-8 text-center text-sm text-muted-foreground">{{ t('common.noData') }}</td>
              </tr>
              <template v-for="s in store.sessionList" :key="s.id">
                <tr class="hover:bg-accent/30">
                  <td class="px-4 py-3 text-sm text-foreground font-medium">{{ s.title ?? t('portal.sessions.session') }}</td>
                  <td class="px-4 py-3 text-sm text-foreground text-muted-foreground">{{ formatDateTime(s.startsAt) }}</td>
                  <td class="px-4 py-3 text-sm text-foreground"><StatusBadge entity="session" :status="s.status" /></td>
                </tr>
                <tr v-if="s.notes?.length">
                  <td colspan="3" class="px-4 py-3 bg-accent/20">
                    <p class="text-xs font-semibold text-muted-foreground mb-1">{{ t('portal.sessions.notes') }}</p>
                    <div v-for="n in s.notes" :key="n.id" class="mb-2 last:mb-0">
                      <p class="text-sm text-foreground whitespace-pre-line">{{ n.body }}</p>
                      <p class="text-xs text-muted-foreground">
                        {{ formatDateTime(n.createdAt) }}
                        <span v-if="n.editedAt" class="ml-2 italic" :title="formatDateTime(n.editedAt)">
                          · {{ t('portal.sessions.noteEdited') }}
                        </span>
                      </p>
                    </div>
                  </td>
                </tr>
              </template>
            </tbody>
          </table>
        </div>

        <div v-if="store.sessionPage > 1 || store.sessionHasNext" class="flex items-center justify-center gap-2 mt-4">
          <button
            class="px-3 py-1.5 text-sm rounded-lg border border-border hover:bg-accent disabled:opacity-40"
            :disabled="store.sessionPage <= 1"
            @click="load(store.sessionPage - 1)"
          >
            ‹
          </button>
          <span class="px-3 text-sm text-muted-foreground">{{ store.sessionPage }}</span>
          <button
            class="px-3 py-1.5 text-sm rounded-lg border border-border hover:bg-accent disabled:opacity-40"
            :disabled="!store.sessionHasNext"
            @click="load(store.sessionPage + 1)"
          >
            ›
          </button>
        </div>
      </section>
    </template>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted } from 'vue'
import { useParentPortalStore } from '@/stores/parentPortal.store'
import StatusBadge from '@/components/shared/StatusBadge.vue'
import { useI18n } from 'vue-i18n'

const props = defineProps<{ studentId: string }>()
const store = useParentPortalStore()
const { t } = useI18n()

const upcomingSessions = computed(() =>
  store.sessionList.filter(s => {
    const start = new Date(s.startsAt)
    return start >= new Date() && s.status !== 'cancelled'
  })
)

function formatDateTime(d: string): string {
  return new Date(d).toLocaleString('tr-TR', { dateStyle: 'medium', timeStyle: 'short' })
}
function formatTime(d: string): string {
  return new Date(d).toLocaleTimeString('tr-TR', { hour: '2-digit', minute: '2-digit' })
}
async function load(page = 1) {
  await store.fetchSessions({
    studentId: props.studentId,
    page,
    pageSize: 20,
  })
}

onMounted(() => load())
</script>
