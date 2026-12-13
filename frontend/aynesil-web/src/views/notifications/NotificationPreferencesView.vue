<template>
  <div>
    <PageHeader :title="t('notification.preferences.title')" :description="t('notification.preferences.subtitle')" />

    <div v-if="prefStore.loading" class="max-w-3xl py-16 text-center text-sm text-muted-foreground">
      {{ t('common.loading') }}
    </div>

    <div
      v-else-if="!prefStore.preferences.length"
      class="max-w-3xl rounded-xl border border-border bg-card shadow-sm py-10 text-center text-sm text-muted-foreground"
    >
      {{ t('notification.preferences.noPreferences') }}
    </div>

    <form v-else class="max-w-3xl space-y-4" @submit.prevent="save">
      <div
        v-for="(group, category) in groupedPreferences"
        :key="category"
        class="rounded-xl border border-border bg-card shadow-sm overflow-hidden"
      >
        <h3 class="px-5 py-3 border-b border-border font-semibold text-foreground">
          {{ category ? refLabel('NOTIFICATION_CATEGORY', category) : t('notification.preferences.defaultCategory') }}
        </h3>
        <div class="divide-y divide-border">
          <label
            v-for="pref in group"
            :key="pref.id"
            class="flex items-center justify-between px-5 py-3 cursor-pointer hover:bg-accent/30"
          >
            <span class="text-sm text-foreground">
              {{ pref.channelCode ? refLabel('NOTIFICATION_CHANNEL', pref.channelCode) : t('notification.preferences.allChannels') }}
            </span>
            <input v-model="localPrefs[pref.id]" type="checkbox" class="w-4 h-4 accent-primary" />
          </label>
        </div>
      </div>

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
import { ref, computed, onMounted } from 'vue'
import { useNotificationPreferenceStore } from '@/stores/notificationPreference.store'
import { useI18n } from 'vue-i18n'
import { useRefLabels } from '@/composables/useRefLabels'
import PageHeader from '@/components/shared/PageHeader.vue'

const { t } = useI18n()
const { refLabel } = useRefLabels(['NOTIFICATION_CHANNEL', 'NOTIFICATION_CATEGORY'])
const saved = ref(false)

const prefStore = useNotificationPreferenceStore()
const localPrefs = ref<Record<string, boolean>>({})
const saveError = ref<string | null>(null)

const groupedPreferences = computed(() => {
  const groups: Record<string, typeof prefStore.preferences> = {}
  for (const p of prefStore.preferences) {
    const key = p.categoryCode ?? ''
    if (!groups[key]) groups[key] = []
    groups[key].push(p)
  }
  return groups
})

async function save() {
  saveError.value = null
  saved.value = false
  try {
    await prefStore.savePreferences({
      preferences: prefStore.preferences.map(p => ({
        categoryId: p.categoryId,
        channelId: p.channelId,
        isEnabled: localPrefs.value[p.id] ?? p.isEnabled,
      })),
    })
    saved.value = true
  } catch (e: unknown) {
    saveError.value = (e as Error).message
  }
}

onMounted(async () => {
  await prefStore.fetchPreferences()
  for (const p of prefStore.preferences) {
    localPrefs.value[p.id] = p.isEnabled
  }
})
</script>
