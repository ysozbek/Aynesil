<script setup lang="ts">
import { ref, reactive, watch, onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { usePackageStore } from '@/stores/package.store'
import { useRefDataStore } from '@/stores/refdata.store'
import PageHeader from '@/components/shared/PageHeader.vue'
import { programService } from '@/services/program.service'
import type { RefValueItem } from '@/stores/refdata.store'
import type { ProgramListItemDto, ProgramServiceDto } from '@/types/program.types'

const { t } = useI18n()
const route = useRoute()
const router = useRouter()
const store = usePackageStore()
const refData = useRefDataStore()

const packageId = route.params.id as string | undefined
const isEdit = !!packageId

const packageTypes = ref<RefValueItem[]>([])
const programs = ref<ProgramListItemDto[]>([])
const services = ref<ProgramServiceDto[]>([])

const form = reactive({
  code: '',
  name: '',
  packageTypeId: '',
  programId: '',
  programServiceId: '',
  totalCredits: 10,
  validityDays: 365,
  listPrice: 0,
  currency: 'TRY',
})

const errors = reactive<Record<string, string>>({})

// Kredi, seansın hizmetinin programındaki paketten düşer; hizmet seçilirse yalnızca o hizmetin seanslarından.
async function loadServices(programId: string) {
  services.value = []
  if (!programId) return
  const res = await programService.getProgram(programId)
  if (res.success && res.data) services.value = [...res.data.services].sort((a, b) => a.sortOrder - b.sortOrder)
}

watch(() => form.programId, async (programId, previous) => {
  if (previous !== undefined) form.programServiceId = ''
  await loadServices(programId)
})

onMounted(async () => {
  await Promise.all([
    refData.getValues('PACKAGE_TYPE').then(v => { packageTypes.value = v }),
    programService.listPrograms({ page: 1, pageSize: 200, isActive: true }).then((res) => {
      if (res.success && res.data) programs.value = res.data.items
    }),
  ])
  if (isEdit && packageId) {
    await store.fetchDefinition(packageId)
    const d = store.currentDefinition
    if (d) {
      form.code = d.code
      form.name = d.name
      form.packageTypeId = d.packageTypeId
      form.programId = d.programId ?? ''
      await loadServices(form.programId)
      form.programServiceId = d.programServiceId ?? ''
      form.totalCredits = d.totalCredits
      form.validityDays = d.validityDays
      form.listPrice = d.listPrice
      form.currency = d.currency
    }
  }
})

function validate(): boolean {
  Object.keys(errors).forEach(k => delete (errors as Record<string, string>)[k])
  if (!form.name.trim()) errors.name = t('validation.required', { field: t('finance.package.name') })
  if (!form.packageTypeId) errors.packageTypeId = t('validation.required', { field: t('finance.package.type') })
  if (form.totalCredits < 1) errors.totalCredits = t('validation.numeric', { field: t('finance.package.totalCredits') })
  if (form.listPrice < 0) errors.listPrice = t('validation.numeric', { field: t('finance.package.listPrice') })
  return Object.keys(errors).length === 0
}

async function submit() {
  if (!validate()) return
  try {
    if (isEdit && packageId) {
      await store.updateDefinition(packageId, {
        code: form.code,
        name: form.name,
        packageTypeId: form.packageTypeId,
        programId: form.programId || undefined,
        programServiceId: form.programServiceId || undefined,
        totalCredits: form.totalCredits,
        validityDays: form.validityDays,
        listPrice: form.listPrice,
        currency: form.currency,
        rowVersion: store.currentDefinition!.rowVersion,
      })
      router.push({ name: 'package-detail', params: { id: packageId } })
    } else {
      const created = await store.createDefinition({
        code: form.code,
        name: form.name,
        packageTypeId: form.packageTypeId,
        programId: form.programId || undefined,
        programServiceId: form.programServiceId || undefined,
        totalCredits: form.totalCredits,
        validityDays: form.validityDays,
        listPrice: form.listPrice,
        currency: form.currency,
      })
      router.push({ name: 'package-detail', params: { id: created.id } })
    }
  } catch (e: unknown) {
    errors.submit = (e as Error).message
  }
}
</script>

<template>
  <div>
    <PageHeader
      :title="isEdit ? t('finance.package.edit') : t('finance.package.create')"
      :description="isEdit ? t('finance.package.editDescription') : t('finance.package.createDescription')"
    />

    <div class="max-w-2xl">
      <div class="rounded-xl border border-border bg-card shadow-sm p-6 space-y-5">

        <div v-if="errors.submit" class="p-3 rounded-lg bg-red-50 border border-red-200 text-sm text-red-700">
          {{ errors.submit }}
        </div>

        <div v-if="!isEdit">
          <label class="block text-sm font-medium text-foreground mb-1.5">{{ t('finance.package.code') }} <span class="text-red-500">*</span></label>
          <input v-model="form.code" type="text" class="w-full px-3 py-2 text-sm rounded-lg border border-border bg-transparent focus:outline-none focus:ring-1 focus:ring-primary" />
        </div>

        <div>
          <label class="block text-sm font-medium text-foreground mb-1.5">{{ t('finance.package.name') }} <span class="text-red-500">*</span></label>
          <input v-model="form.name" type="text" class="w-full px-3 py-2 text-sm rounded-lg border bg-transparent focus:outline-none focus:ring-1 focus:ring-primary" :class="errors.name ? 'border-red-400' : 'border-border'" />
          <p v-if="errors.name" class="text-xs text-red-500 mt-1">{{ errors.name }}</p>
        </div>

        <div>
          <label class="block text-sm font-medium text-foreground mb-1.5">{{ t('finance.package.type') }} <span class="text-red-500">*</span></label>
          <select v-model="form.packageTypeId" class="w-full px-3 py-2 text-sm rounded-lg border bg-transparent focus:outline-none focus:ring-1 focus:ring-primary" :class="errors.packageTypeId ? 'border-red-400' : 'border-border'">
            <option value="">{{ t('common.select') }}</option>
            <option v-for="pt in packageTypes" :key="pt.id" :value="pt.id">{{ pt.label }}</option>
          </select>
          <p v-if="errors.packageTypeId" class="text-xs text-red-500 mt-1">{{ errors.packageTypeId }}</p>
        </div>

        <div class="grid grid-cols-2 gap-4">
          <div>
            <label class="block text-sm font-medium text-foreground mb-1.5">{{ t('finance.package.program') }}</label>
            <select v-model="form.programId" class="w-full px-3 py-2 text-sm rounded-lg border border-border bg-transparent focus:outline-none focus:ring-1 focus:ring-primary">
              <option value="">{{ t('common.none') }}</option>
              <option v-for="p in programs" :key="p.id" :value="p.id">{{ p.name }}</option>
            </select>
          </div>
          <div>
            <label class="block text-sm font-medium text-foreground mb-1.5">{{ t('finance.package.service') }}</label>
            <select
              v-model="form.programServiceId"
              :disabled="!form.programId"
              class="w-full px-3 py-2 text-sm rounded-lg border border-border bg-transparent focus:outline-none focus:ring-1 focus:ring-primary disabled:opacity-50"
            >
              <option value="">{{ t('finance.package.allServices') }}</option>
              <option v-for="sv in services" :key="sv.id" :value="sv.id">{{ sv.name }}</option>
            </select>
          </div>
          <p class="col-span-2 text-xs text-muted-foreground -mt-2">
            {{ form.programId ? t('finance.package.serviceHint') : t('finance.package.programHint') }}
          </p>
        </div>

        <div class="grid grid-cols-2 gap-4">
          <div>
            <label class="block text-sm font-medium text-foreground mb-1.5">{{ t('finance.package.totalCredits') }}</label>
            <input v-model.number="form.totalCredits" type="number" min="1" class="w-full px-3 py-2 text-sm rounded-lg border border-border bg-transparent focus:outline-none focus:ring-1 focus:ring-primary" />
          </div>
          <div>
            <label class="block text-sm font-medium text-foreground mb-1.5">{{ t('finance.package.validityDays') }}</label>
            <input v-model.number="form.validityDays" type="number" min="1" class="w-full px-3 py-2 text-sm rounded-lg border border-border bg-transparent focus:outline-none focus:ring-1 focus:ring-primary" />
          </div>
        </div>

        <div class="grid grid-cols-2 gap-4">
          <div>
            <label class="block text-sm font-medium text-foreground mb-1.5">{{ t('finance.package.listPrice') }}</label>
            <input v-model.number="form.listPrice" type="number" min="0" step="0.01" class="w-full px-3 py-2 text-sm rounded-lg border border-border bg-transparent focus:outline-none focus:ring-1 focus:ring-primary" />
          </div>
          <div>
            <label class="block text-sm font-medium text-foreground mb-1.5">{{ t('finance.package.currency') }}</label>
            <select v-model="form.currency" class="w-full px-3 py-2 text-sm rounded-lg border border-border bg-transparent focus:outline-none focus:ring-1 focus:ring-primary">
              <option value="TRY">TRY</option>
              <option value="USD">USD</option>
              <option value="EUR">EUR</option>
            </select>
          </div>
        </div>

        <div class="flex justify-end gap-3 pt-2">
          <button @click="router.back()" class="px-4 py-2 text-sm border border-border rounded-lg hover:bg-accent">{{ t('common.cancel') }}</button>
          <button @click="submit" :disabled="store.saving" class="px-4 py-2 text-sm bg-primary text-primary-foreground rounded-lg hover:opacity-90 disabled:opacity-50">
            {{ store.saving ? t('common.saving') : t('common.save') }}
          </button>
        </div>
      </div>
    </div>
  </div>
</template>
