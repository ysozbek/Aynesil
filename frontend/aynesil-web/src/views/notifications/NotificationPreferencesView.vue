<template>
  <div>
    <PageHeader :title="t('notification.preferences.title')" :description="t('notification.preferences.subtitle')" />

    <div v-if="loading" class="max-w-4xl py-16 text-center text-sm text-muted-foreground">
      {{ t('common.loading') }}
    </div>

    <div
      v-else-if="!categories.length || !channels.length"
      class="max-w-4xl rounded-xl border border-border bg-card shadow-sm py-10 text-center text-sm text-muted-foreground"
    >
      {{ t('notification.preferences.noPreferences') }}
    </div>

    <form v-else class="max-w-4xl space-y-4" @submit.prevent="save">
      <div class="rounded-xl border border-border bg-card shadow-sm overflow-x-auto">
        <table class="w-full text-sm">
          <thead>
            <tr class="border-b border-border">
              <th class="px-5 py-3 text-left font-semibold text-foreground">{{ t('notification.preferences.category') }}</th>
              <th
                v-for="ch in channels"
                :key="ch.id"
                class="px-4 py-3 text-center font-semibold text-foreground whitespace-nowrap"
              >
                {{ ch.label }}
              </th>
            </tr>
          </thead>
          <tbody class="divide-y divide-border">
            <tr v-for="cat in categories" :key="cat.id" class="hover:bg-accent/30">
              <td class="px-5 py-3 text-foreground">{{ cat.label }}</td>
              <td v-for="ch in channels" :key="ch.id" class="px-4 py-3 text-center">
                <input
                  v-model="matrix[cellKey(cat.id, ch.id)]"
                  type="checkbox"
                  class="w-4 h-4 accent-primary cursor-pointer"
                  :aria-label="`${cat.label} – ${ch.label}`"
                />
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <p class="text-xs text-muted-foreground">{{ t('notification.preferences.deliveryNote') }}</p>

      <p v-if="saveError" class="text-sm text-red-600 bg-red-50 rounded-lg px-3 py-2">{{ saveError }}</p>
      <p v-else-if="saved" class="text-sm text-green-700 bg-green-50 rounded-lg px-3 py-2">{{ t('notification.preferences.saved') }}</p>

      <div class="flex justify-end">
        <button
          type="submit"
          :disabled="prefStore.saving"
          class="px-4 py-2 rounded-lg text-sm font-medium bg-primary text-primary-foreground hover:opacity-90 disabled:opacity-50"
        >
          {{ prefStore.saving ? t('common.saving') : t('common.save') }}
        </button>
      </div>
    </form>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { useI18n } from 'vue-i18n'
import { useNotificationPreferenceStore } from '@/stores/notificationPreference.store'
import { useRefDataStore, type RefValueItem } from '@/stores/refdata.store'
import PageHeader from '@/components/shared/PageHeader.vue'

const { t } = useI18n()
const prefStore = useNotificationPreferenceStore()
const refData = useRefDataStore()

const categories = ref<RefValueItem[]>([])
const channels = ref<RefValueItem[]>([])
// Konu × kanal hücreleri. Kaydı olmayan hücre açık sayılır (tablodaki varsayılan is_enabled = true).
const matrix = ref<Record<string, boolean>>({})
const loading = ref(true)
const saved = ref(false)
const saveError = ref<string | null>(null)

function cellKey(categoryId: string, channelId: string) {
  return `${categoryId}|${channelId}`
}

function buildMatrix() {
  const stored = new Map<string, boolean>()
  for (const p of prefStore.preferences) {
    if (p.categoryId && p.channelId) stored.set(cellKey(p.categoryId, p.channelId), p.isEnabled)
  }
  const next: Record<string, boolean> = {}
  for (const cat of categories.value) {
    for (const ch of channels.value) {
      const key = cellKey(cat.id, ch.id)
      next[key] = stored.get(key) ?? true
    }
  }
  matrix.value = next
}

async function save() {
  saveError.value = null
  saved.value = false
  try {
    await prefStore.savePreferences({
      preferences: categories.value.flatMap(cat =>
        channels.value.map(ch => ({
          categoryId: cat.id,
          channelId: ch.id,
          isEnabled: matrix.value[cellKey(cat.id, ch.id)] ?? true,
        })),
      ),
    })
    buildMatrix()
    saved.value = true
  } catch (e: unknown) {
    saveError.value = (e as Error).message
  }
}

onMounted(async () => {
  try {
    const [cats, chs] = await Promise.all([
      refData.getValues('NOTIFICATION_CATEGORY'),
      refData.getValues('NOTIFICATION_CHANNEL'),
      prefStore.fetchPreferences(),
    ])
    const bySort = (a: RefValueItem, b: RefValueItem) => a.sortOrder - b.sortOrder
    categories.value = [...cats].sort(bySort)
    channels.value = [...chs].sort(bySort)
    buildMatrix()
  } finally {
    loading.value = false
  }
})
</script>
