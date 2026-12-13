<template>
  <div>
    <PageHeader :title="isEdit ? t('notification.templates.edit') : t('notification.templates.create')">
      <button class="px-4 py-2 text-sm rounded-lg border border-border hover:bg-accent" @click="router.back()">
        {{ t('common.back') }}
      </button>
    </PageHeader>

    <div v-if="store.loading && isEdit" class="py-16 text-center text-sm text-muted-foreground">
      {{ t('common.loading') }}
    </div>

    <form v-else class="max-w-3xl space-y-6" @submit.prevent="submit">
      <!-- Temel bilgiler -->
      <div class="rounded-xl border border-border bg-card shadow-sm p-6 space-y-4">
        <h2 class="text-base font-semibold text-foreground">{{ t('notification.templates.basicInfo') }}</h2>

        <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <div>
            <label class="block text-sm font-medium text-foreground mb-1">{{ t('notification.templates.code') }} *</label>
            <input
              v-model="form.code"
              type="text"
              :disabled="isEdit"
              :placeholder="t('notification.templates.codePlaceholder')"
              :class="[inputClass, 'font-mono disabled:opacity-60', errors.code ? 'border-red-400' : 'border-border']"
            />
            <p v-if="errors.code" class="text-xs text-red-600 mt-1">{{ errors.code }}</p>
          </div>

          <div v-if="isEdit">
            <label class="block text-sm font-medium text-foreground mb-1">{{ t('notification.templates.status') }}</label>
            <label class="flex items-center gap-2 h-10 text-sm text-foreground cursor-pointer">
              <input v-model="form.isActive" type="checkbox" />
              {{ form.isActive ? t('common.active') : t('common.passive') }}
            </label>
          </div>

          <div>
            <label class="block text-sm font-medium text-foreground mb-1">{{ t('notification.templates.category') }}</label>
            <select v-model="form.categoryId" :class="[inputClass, 'border-border']">
              <option value="">—</option>
              <option v-for="v in categories" :key="v.id" :value="v.id">{{ v.label }}</option>
            </select>
          </div>

          <div>
            <label class="block text-sm font-medium text-foreground mb-1">{{ t('notification.templates.type') }}</label>
            <select v-model="form.typeId" :class="[inputClass, 'border-border']">
              <option value="">—</option>
              <option v-for="v in types" :key="v.id" :value="v.id">{{ v.label }}</option>
            </select>
          </div>
        </div>
      </div>

      <!-- Çeviriler -->
      <div class="rounded-xl border border-border bg-card shadow-sm p-6 space-y-4">
        <div class="flex items-center justify-between">
          <h2 class="text-base font-semibold text-foreground">{{ t('notification.templates.translations') }}</h2>
          <button type="button" class="px-3 py-1.5 text-xs rounded-lg border border-border hover:bg-accent" @click="addTranslation">
            + {{ t('notification.templates.addTranslation') }}
          </button>
        </div>

        <div v-for="(tr, idx) in form.translations" :key="idx" class="rounded-lg border border-border p-4 space-y-3">
          <div class="flex items-end justify-between gap-3">
            <div class="w-28">
              <label class="block text-xs font-medium text-muted-foreground mb-1">{{ t('notification.templates.locale') }}</label>
              <input v-model="tr.locale" type="text" maxlength="5" placeholder="tr" :class="[inputClass, 'border-border']" />
            </div>
            <button
              v-if="form.translations.length > 1"
              type="button"
              class="px-2.5 py-1 text-xs rounded-lg border border-border text-red-600 hover:bg-red-50"
              @click="removeTranslation(idx)"
            >
              {{ t('common.delete') }}
            </button>
          </div>
          <div>
            <label class="block text-xs font-medium text-muted-foreground mb-1">{{ t('notification.templates.subject') }}</label>
            <input v-model="tr.subject" type="text" :placeholder="t('notification.templates.subjectPlaceholder')" :class="[inputClass, 'border-border']" />
          </div>
          <div>
            <label class="block text-xs font-medium text-muted-foreground mb-1">{{ t('notification.templates.body') }} *</label>
            <textarea
              v-model="tr.body"
              rows="5"
              :placeholder="t('notification.templates.bodyPlaceholder')"
              :class="['w-full px-3 py-2 text-sm rounded-lg border bg-transparent focus:outline-none focus:ring-1 focus:ring-primary',
                       errors[`body${idx}`] ? 'border-red-400' : 'border-border']"
            />
            <p v-if="errors[`body${idx}`]" class="text-xs text-red-600 mt-1">{{ errors[`body${idx}`] }}</p>
          </div>
        </div>
        <p class="text-xs text-muted-foreground">{{ t('notification.templates.variablesHint') }}</p>
      </div>

      <p v-if="submitError" class="text-sm text-red-600 bg-red-50 rounded-lg px-3 py-2">{{ submitError }}</p>

      <div class="flex justify-end gap-3">
        <button type="button" class="px-4 py-2 rounded-lg text-sm font-medium border border-border hover:bg-accent" @click="router.back()">
          {{ t('common.cancel') }}
        </button>
        <button
          type="submit"
          :disabled="store.saving"
          class="px-4 py-2 rounded-lg text-sm font-medium bg-primary text-primary-foreground hover:opacity-90 disabled:opacity-50"
        >
          {{ store.saving ? t('common.saving') : t('common.save') }}
        </button>
      </div>
    </form>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { useNotificationTemplateStore } from '@/stores/notificationTemplate.store'
import { useRefDataStore } from '@/stores/refdata.store'
import type { RefValueItem } from '@/stores/refdata.store'
import PageHeader from '@/components/shared/PageHeader.vue'

const { t } = useI18n()
const route = useRoute()
const router = useRouter()
const store = useNotificationTemplateStore()
const refData = useRefDataStore()

const inputClass = 'w-full h-10 px-3 text-sm rounded-lg border bg-transparent focus:outline-none focus:ring-1 focus:ring-primary'

const isEdit = computed(() => !!route.params.id)
const submitError = ref<string | null>(null)
const categories = ref<RefValueItem[]>([])
const types = ref<RefValueItem[]>([])

const form = ref({
  code: '',
  isActive: true,
  categoryId: '',
  typeId: '',
  translations: [{ locale: 'tr', subject: '', body: '' }],
})
const errors = ref<Record<string, string>>({})

function addTranslation() {
  form.value.translations.push({ locale: '', subject: '', body: '' })
}
function removeTranslation(idx: number) {
  form.value.translations.splice(idx, 1)
}

function validate(): boolean {
  errors.value = {}
  if (!form.value.code.trim()) errors.value.code = t('notification.templates.codeRequired')
  form.value.translations.forEach((tr, idx) => {
    if (!tr.body.trim()) errors.value[`body${idx}`] = t('notification.templates.bodyRequired')
  })
  return Object.keys(errors.value).length === 0
}

async function submit() {
  if (!validate()) return
  submitError.value = null
  const translations = form.value.translations.map((tr) => ({
    locale: tr.locale.trim() || 'tr',
    subject: tr.subject.trim() || undefined,
    body: tr.body,
  }))
  const categoryId = form.value.categoryId || undefined
  const typeId = form.value.typeId || undefined
  try {
    if (isEdit.value) {
      await store.updateTemplate(route.params.id as string, {
        categoryId,
        typeId,
        isActive: form.value.isActive,
        translations,
        rowVersion: store.currentTemplate!.rowVersion,
      })
    } else {
      await store.createTemplate({ code: form.value.code.trim(), categoryId, typeId, translations })
    }
    router.push({ name: 'notification-templates' })
  } catch (e: unknown) {
    submitError.value = (e as Error).message
  }
}

onMounted(async () => {
  const [cats, tps] = await Promise.all([
    refData.getValues('notification_category'),
    refData.getValues('notification_type'),
  ])
  categories.value = cats
  types.value = tps
  if (isEdit.value) {
    await store.fetchTemplate(route.params.id as string)
    const tpl = store.currentTemplate
    if (tpl) {
      form.value.code = tpl.code
      form.value.isActive = tpl.isActive
      form.value.categoryId = tpl.categoryId ?? ''
      form.value.typeId = tpl.typeId ?? ''
      form.value.translations = tpl.translations.map((x) => ({
        locale: x.locale,
        subject: x.subject ?? '',
        body: x.body,
      }))
    }
  }
})
</script>
