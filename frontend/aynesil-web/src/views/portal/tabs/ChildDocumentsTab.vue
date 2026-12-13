<template>
  <div class="space-y-4">
    <div v-if="store.loading" class="space-y-2">
      <div v-for="i in 3" :key="i" class="h-16 rounded-xl bg-accent animate-pulse" />
    </div>

    <div v-else-if="store.documentList.length" class="w-full overflow-x-auto rounded-xl border border-border bg-card shadow-sm">
        <table class="w-full">
          <thead class="border-b border-border bg-accent/40">
            <tr>
              <th class="px-4 py-3 text-left text-sm font-semibold text-foreground whitespace-nowrap">{{ t('portal.documents.name') }}</th>
              <th class="px-4 py-3 text-left text-sm font-semibold text-foreground whitespace-nowrap">{{ t('portal.documents.purpose') }}</th>
              <th class="px-4 py-3 text-left text-sm font-semibold text-foreground whitespace-nowrap">{{ t('portal.documents.size') }}</th>
              <th class="px-4 py-3 text-left text-sm font-semibold text-foreground whitespace-nowrap">{{ t('common.createdAt') }}</th>
            </tr>
          </thead>
          <tbody class="divide-y divide-border">
            <tr v-for="doc in store.documentList" :key="doc.fileId" class="hover:bg-accent/30">
              <td class="px-4 py-3 text-sm text-foreground"><span class="block truncate max-w-xs">{{ doc.originalName }}</span></td>
              <td class="px-4 py-3 text-sm text-foreground text-muted-foreground">{{ doc.purpose ?? '—' }}</td>
              <td class="px-4 py-3 text-sm text-foreground text-muted-foreground">{{ formatSize(doc.byteSize) }}</td>
              <td class="px-4 py-3 text-sm text-foreground text-muted-foreground">{{ formatDate(doc.createdAt) }}</td>
            </tr>
          </tbody>
        </table>
      </div>

    <div v-else class="rounded-xl border border-border bg-card shadow-sm py-10 text-center text-sm text-muted-foreground">
      {{ t('portal.documents.noDocuments') }}
    </div>
  </div>
</template>

<script setup lang="ts">
import { onMounted } from 'vue'
import { useParentPortalStore } from '@/stores/parentPortal.store'
import { useI18n } from 'vue-i18n'

const props = defineProps<{ studentId: string }>()
const store = useParentPortalStore()
const { t } = useI18n()

function formatDate(d: string): string {
  return new Date(d).toLocaleDateString('tr-TR')
}
function formatSize(bytes?: number): string {
  if (!bytes) return '—'
  if (bytes < 1024) return `${bytes} B`
  if (bytes < 1048576) return `${(bytes / 1024).toFixed(1)} KB`
  return `${(bytes / 1048576).toFixed(1)} MB`
}

onMounted(() => store.fetchDocuments(props.studentId))
</script>
