<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { consultancyService } from '@/services/consultancy.service'
import EntityPicker from './EntityPicker.vue'
import type { PickerOption } from './types'

export interface ConsultancyPlanOption extends PickerOption {
  institutionId: string
  institutionName: string
}

defineProps<{
  modelValue: string
  disabled?: boolean
  invalid?: boolean
  placeholder?: string
  size?: 'sm' | 'md'
}>()

const emit = defineEmits<{
  'update:modelValue': [id: string]
  select: [option: ConsultancyPlanOption | null]
}>()

const { t } = useI18n()

async function search(term: string): Promise<PickerOption[]> {
  const res = await consultancyService.listPlans({
    search: term || undefined,
    page: 1,
    pageSize: 20,
  })
  if (!res.success || !res.data) return []
  return res.data.items.map((p): ConsultancyPlanOption => ({
    id: p.id,
    label: p.name,
    sublabel: [p.institutionName, t(`statusBadge.consultancyPlan.${p.status}`)].filter(Boolean).join(' · '),
    institutionId: p.institutionId,
    institutionName: p.institutionName,
  }))
}

async function resolve(id: string): Promise<PickerOption | null> {
  const res = await consultancyService.getPlan(id)
  if (!res.success || !res.data) return null
  const option: ConsultancyPlanOption = {
    id,
    label: res.data.name,
    institutionId: res.data.institutionId,
    institutionName: res.data.institutionName ?? '',
  }
  emit('select', option)
  return option
}
</script>

<template>
  <EntityPicker
    :model-value="modelValue"
    :search="search"
    :resolve="resolve"
    :disabled="disabled"
    :invalid="invalid"
    :size="size"
    :placeholder="placeholder || t('pickers.consultancyPlan')"
    @update:model-value="(id) => emit('update:modelValue', id)"
    @select="(o) => emit('select', o as ConsultancyPlanOption | null)"
  />
</template>
