<script setup lang="ts">
import { reactive, ref, computed, onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { useConsultancyStore } from '@/stores/consultancy.store'
import { useRefDataStore } from '@/stores/refdata.store'
import PageHeader from '@/components/shared/PageHeader.vue'
import ConsultancyPlanPicker, { type ConsultancyPlanOption } from '@/components/pickers/ConsultancyPlanPicker.vue'
import DateInput from '@/components/shared/DateInput.vue'

const { t } = useI18n()
const route = useRoute()
const router = useRouter()
const store = useConsultancyStore()
const refDataStore = useRefDataStore()

const isEdit = computed(() => !!route.params.id)
const id = route.params.id as string | undefined
const errorMsg = ref('')
const agreementTypes = ref<Awaited<ReturnType<typeof refDataStore.getValues>>>([])

const form = reactive({
  title: '',
  agreementTypeId: '',
  consultancyPlanId: (route.query.planId as string) ?? '',
  startDate: '',
  endDate: '',
  description: '',
})

const errors = reactive({
  title: '',
  consultancyPlanId: '',
})

// Kurum plandan gelir (backend sözleşmenin kurumunu planınkinden alır); yalnızca gösterilir.
const planInstitutionName = ref('')
function onPlanSelect(option: ConsultancyPlanOption | null) {
  planInstitutionName.value = option?.institutionName ?? ''
}

function validate(): boolean {
  errors.title = ''
  errors.consultancyPlanId = ''
  let valid = true
  if (!form.title.trim()) { errors.title = t('validation.required', { field: t('consultancyContract.fields.title') }); valid = false }
  if (!isEdit.value && !form.consultancyPlanId) { errors.consultancyPlanId = t('validation.required', { field: t('consultancyContract.fields.plan') }); valid = false }
  return valid
}

async function handleSubmit() {
  if (!validate()) return
  errorMsg.value = ''
  try {
    if (isEdit.value && id) {
      const cur = store.currentAgreement
      if (!cur) return
      await store.updateAgreement(id, {
        agreementTypeId: form.agreementTypeId || undefined,
        title: form.title,
        description: form.description || undefined,
        startDate: form.startDate || undefined,
        endDate: form.endDate || undefined,
        rowVersion: cur.rowVersion,
      })
      router.push(`/consultancy/agreements/${id}`)
    } else {
      const result = await store.createAgreement({
        consultancyPlanId: form.consultancyPlanId,
        agreementTypeId: form.agreementTypeId || undefined,
        title: form.title,
        description: form.description || undefined,
        startDate: form.startDate || undefined,
        endDate: form.endDate || undefined,
      })
      router.push(`/consultancy/agreements/${result.id}`)
    }
  } catch (e: unknown) {
    errorMsg.value = (e as Error).message
  }
}

onMounted(async () => {
  agreementTypes.value = await refDataStore.getValues('agreement_type')
  if (isEdit.value && id) {
    await store.fetchAgreement(id)
    const a = store.currentAgreement
    if (a) {
      form.title = a.title
      form.agreementTypeId = a.agreementTypeId ?? ''
      form.startDate = a.startDate ?? ''
      form.endDate = a.endDate ?? ''
      form.description = a.description ?? ''
    }
  }
})
</script>

<template>
  <div>
    <PageHeader :title="isEdit ? t('consultancyContract.form.editTitle') : t('consultancyContract.form.newTitle')">
      <button
        @click="router.push('/consultancy/agreements')"
        class="px-4 py-2 text-sm rounded-lg border border-border hover:bg-accent"
      >
        {{ t('common.back') }}
      </button>
    </PageHeader>

    <form
      class="max-w-2xl rounded-xl border border-border bg-card shadow-sm p-6 space-y-4"
      @submit.prevent="handleSubmit"
    >
      <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
        <div class="sm:col-span-2">
          <label class="block text-sm font-medium text-foreground mb-1">{{ t('consultancyContract.fields.title') }} *</label>
          <input
            v-model="form.title"
            type="text"
            required
            :class="['w-full h-10 px-3 text-sm rounded-lg border bg-transparent', errors.title ? 'border-red-500' : 'border-border']"
          />
          <p v-if="errors.title" class="text-xs text-red-600 mt-1">{{ errors.title }}</p>
        </div>
        <div>
          <label class="block text-sm font-medium text-foreground mb-1">{{ t('consultancyContract.fields.type') }}</label>
          <select v-model="form.agreementTypeId" class="w-full h-10 px-3 text-sm rounded-lg border border-border bg-transparent">
            <option value="">{{ t('common.select') }}</option>
            <option v-for="type in agreementTypes" :key="type.id" :value="type.id">{{ type.label || type.code }}</option>
          </select>
        </div>
        <div v-if="!isEdit">
          <label class="block text-sm font-medium text-foreground mb-1">{{ t('consultancyContract.fields.plan') }} *</label>
          <ConsultancyPlanPicker
            v-model="form.consultancyPlanId"
            :invalid="!!errors.consultancyPlanId"
            @select="onPlanSelect"
          />
          <p v-if="errors.consultancyPlanId" class="text-xs text-red-600 mt-1">{{ errors.consultancyPlanId }}</p>
        </div>
        <div v-if="!isEdit">
          <label class="block text-sm font-medium text-foreground mb-1">{{ t('consultancyContract.fields.institution') }}</label>
          <div class="w-full h-10 px-3 flex items-center text-sm rounded-lg border border-border bg-muted/40 text-muted-foreground">
            {{ planInstitutionName || t('consultancyContract.form.institutionFromPlan') }}
          </div>
        </div>
        <div>
          <label class="block text-sm font-medium text-foreground mb-1">{{ t('consultancyContract.fields.startDate') }}</label>
          <DateInput v-model="form.startDate" type="date" class="w-full h-10 px-3 text-sm rounded-lg border border-border bg-transparent" />
        </div>
        <div>
          <label class="block text-sm font-medium text-foreground mb-1">{{ t('consultancyContract.fields.endDate') }}</label>
          <DateInput v-model="form.endDate" type="date" class="w-full h-10 px-3 text-sm rounded-lg border border-border bg-transparent" />
        </div>
        <div class="sm:col-span-2">
          <label class="block text-sm font-medium text-foreground mb-1">{{ t('consultancyContract.fields.description') }}</label>
          <textarea v-model="form.description" rows="4" class="w-full px-3 py-2 text-sm rounded-lg border border-border bg-transparent" />
        </div>
      </div>

      <p v-if="errorMsg" class="text-sm text-red-600 bg-red-50 rounded-lg px-3 py-2">{{ errorMsg }}</p>

      <div class="flex justify-end gap-2 pt-2">
        <button type="button" @click="router.push('/consultancy/agreements')" class="px-4 py-2 text-sm rounded-lg border border-border hover:bg-accent">
          {{ t('common.cancel') }}
        </button>
        <button
          type="submit"
          :disabled="store.saving"
          class="px-4 py-2 text-sm rounded-lg bg-primary text-primary-foreground font-medium hover:opacity-90 disabled:opacity-50"
        >
          {{ store.saving ? t('common.saving') : t('common.save') }}
        </button>
      </div>
    </form>
  </div>
</template>
