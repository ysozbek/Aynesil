<template>
  <div>
    <PageHeader :title="isEdit ? t('camp.form.editTitle') : t('camp.form.newTitle')">
      <button class="px-4 py-2 text-sm rounded-lg border border-border hover:bg-accent" @click="router.back()">
        {{ t('common.back') }}
      </button>
    </PageHeader>

    <form class="max-w-3xl rounded-xl border border-border bg-card shadow-sm p-6 space-y-4" @submit.prevent="handleSubmit">
      <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
        <div>
          <label class="block text-sm font-medium text-foreground mb-1">{{ t('camp.fields.code') }} *</label>
          <input v-model="form.code" type="text" required :disabled="isEdit" :class="[inputClass, 'font-mono disabled:opacity-60']" />
        </div>
        <div>
          <label class="block text-sm font-medium text-foreground mb-1">{{ t('camp.fields.name') }} *</label>
          <input v-model="form.name" type="text" required :class="inputClass" />
        </div>
        <div>
          <label class="block text-sm font-medium text-foreground mb-1">{{ t('camp.fields.type') }}</label>
          <select v-model="form.campTypeId" :class="inputClass">
            <option value="">{{ t('common.select') }}</option>
            <option v-for="ct in campTypes" :key="ct.id" :value="ct.id">{{ ct.label || ct.code }}</option>
          </select>
        </div>
        <div>
          <label class="block text-sm font-medium text-foreground mb-1">{{ t('camp.fields.capacity') }}</label>
          <input v-model.number="form.capacity" type="number" min="1" :class="inputClass" />
        </div>
      </div>
      <div>
        <label class="block text-sm font-medium text-foreground mb-1">{{ t('camp.fields.location') }}</label>
        <input v-model="form.location" type="text" :class="inputClass" />
      </div>
      <div>
        <label class="block text-sm font-medium text-foreground mb-1">{{ t('camp.fields.description') }}</label>
        <textarea
          v-model="form.description"
          rows="3"
          class="w-full px-3 py-2 text-sm rounded-lg border border-border bg-transparent focus:outline-none focus:ring-1 focus:ring-primary"
        />
      </div>

      <p v-if="errorMsg" class="text-sm text-red-600 bg-red-50 rounded-lg px-3 py-2">{{ errorMsg }}</p>

      <div class="flex justify-end gap-3 pt-2">
        <button type="button" class="px-4 py-2 rounded-lg text-sm font-medium border border-border hover:bg-accent" @click="router.back()">
          {{ t('common.cancel') }}
        </button>
        <button
          type="submit"
          :disabled="campStore.saving"
          class="px-4 py-2 rounded-lg text-sm font-medium bg-primary text-primary-foreground hover:opacity-90 disabled:opacity-50"
        >
          {{ campStore.saving ? t('common.saving') : t('common.save') }}
        </button>
      </div>
    </form>
  </div>
</template>

<script setup lang="ts">
import { reactive, ref, computed, onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import PageHeader from '@/components/shared/PageHeader.vue'
import { useCampStore } from '@/stores/camp.store'
import { useRefDataStore } from '@/stores/refdata.store'
import type { RefValueItem } from '@/stores/refdata.store'

const { t } = useI18n()
const inputClass = 'w-full h-10 px-3 text-sm rounded-lg border border-border bg-transparent focus:outline-none focus:ring-1 focus:ring-primary'
const route = useRoute()
const router = useRouter()
const campStore = useCampStore()
const refDataStore = useRefDataStore()

const isEdit = computed(() => !!route.params.id)
const id = route.params.id as string | undefined
const errorMsg = ref('')
const campTypes = ref<RefValueItem[]>([])
const form = reactive({ code: '', name: '', campTypeId: '', capacity: undefined as number | undefined, location: '', description: '' })

async function handleSubmit() {
  errorMsg.value = ''
  try {
    if (isEdit.value && id) {
      const cur = campStore.currentCamp
      if (!cur) return
      await campStore.updateCamp(id, {
        name: form.name, campTypeId: form.campTypeId || undefined,
        capacity: form.capacity, location: form.location || undefined,
        description: form.description || undefined,
        rowVersion: cur.rowVersion,
      })
      router.push(`/camps/${id}`)
    } else {
      const result = await campStore.createCamp({
        code: form.code, name: form.name,
        campTypeId: form.campTypeId || undefined,
        capacity: form.capacity, location: form.location || undefined,
        description: form.description || undefined,
      })
      router.push(`/camps/${result.id}`)
    }
  } catch (e: unknown) { errorMsg.value = (e as Error).message }
}

onMounted(async () => {
  campTypes.value = await refDataStore.getValues('camp_type').catch(() => [])
  if (isEdit.value && id) {
    await campStore.fetchCamp(id)
    const c = campStore.currentCamp
    if (c) {
      form.code = c.code; form.name = c.name
      form.campTypeId = c.campTypeId ?? ''
      form.capacity = c.capacity
      form.location = c.location ?? ''
      form.description = c.description ?? ''
    }
  }
})
</script>
