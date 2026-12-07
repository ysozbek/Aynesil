<script setup lang="ts">
/** Öğrenci kartı sekmelerinde ortak bölüm kutusu: başlık, sayı/yükleniyor, boş durum ve "tümünü gör" bağlantısı. */
import { useI18n } from 'vue-i18n'

defineProps<{
  title: string
  count?: number | null
  loading?: boolean
  empty?: boolean
  emptyText?: string
  error?: string
}>()
const emit = defineEmits<{ viewAll: [] }>()
const { t } = useI18n()
</script>

<template>
  <div class="rounded-xl border border-border bg-card shadow-sm overflow-hidden">
    <div class="px-5 py-3 border-b border-border flex items-center justify-between gap-3">
      <h3 class="font-semibold text-foreground">{{ title }}</h3>
      <div class="flex items-center gap-3">
        <span v-if="loading" class="w-4 h-4 rounded-full border-2 border-primary border-t-transparent animate-spin" />
        <span v-else-if="count !== null && count !== undefined" class="text-xs text-muted-foreground">{{ count }}</span>
        <slot name="actions" />
        <button v-if="$attrs.onViewAll" type="button" class="text-xs text-primary hover:underline" @click="emit('viewAll')">
          {{ t('common.viewAll') }}
        </button>
      </div>
    </div>
    <p v-if="error" class="px-5 py-4 text-sm text-red-600">{{ error }}</p>
    <div v-else-if="loading && empty" class="px-5 py-6 text-center text-sm text-muted-foreground">{{ t('common.loading') }}</div>
    <div v-else-if="empty" class="px-5 py-6 text-center text-sm text-muted-foreground">{{ emptyText ?? t('common.noData') }}</div>
    <slot v-else />
  </div>
</template>
