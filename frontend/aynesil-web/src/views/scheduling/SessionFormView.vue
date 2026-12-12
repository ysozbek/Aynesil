<script setup lang="ts">
import { ref, reactive, computed, watch, onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { useSessionStore } from '@/stores/session.store'
import { useRefDataStore } from '@/stores/refdata.store'
import { campusService } from '@/services/campus.service'
import { schedulingService } from '@/services/scheduling.service'
import { programService, studentProgramService } from '@/services/program.service'
import PageHeader from '@/components/shared/PageHeader.vue'
import { localInputToIso, isoToLocalInput } from '@/utils/datetime'
import RoomPicker from '@/components/pickers/RoomPicker.vue'
import StudentPicker from '@/components/pickers/StudentPicker.vue'
import EducatorPicker from '@/components/pickers/EducatorPicker.vue'
import type { RefValueItem } from '@/stores/refdata.store'
import type { CampusListItemDto } from '@/types/campus.types'
import type { StudentProgramListItemDto, ProgramServiceDto } from '@/types/program.types'
import type { SessionDto } from '@/types/scheduling.types'
import DateInput from '@/components/shared/DateInput.vue'

// Hizmete bağlı seansın süresi elle girilmez (V67): bitiş = başlangıç + seans sayısı × hizmetin seans süresi.
// Hizmetsiz seansta (değerlendirme, görüşme) bitiş elle girilir; böyle seans paketten hak düşmez.

const { t } = useI18n()
const route = useRoute()
const router = useRouter()
const store = useSessionStore()
const refData = useRefDataStore()

const sessionId = route.params.id as string | undefined
const isEdit = !!sessionId
/** Telafi: ?makeupFor=<kaçırılan seans id> — hizmet, seans sayısı ve öğrenci kaçırılan seanstan gelir. */
const makeupForId = (route.query.makeupFor as string | undefined) || undefined

const sessionTypes = ref<RefValueItem[]>([])
const campuses = ref<CampusListItemDto[]>([])
const studentPrograms = ref<StudentProgramListItemDto[]>([])
const programServices = ref<ProgramServiceDto[]>([])
/** Telafi ya da düzenleme: hizmet sabittir. */
const fixedService = ref<{ id: string; name: string; minutes: number | null } | null>(null)
const editDurationMinutes = ref(0)

const form = reactive({
  campusId: '',
  roomId: '',
  sessionTypeId: '',
  title: '',
  startsAt: '',
  endsAt: '',
  studentId: '',
  studentProgramId: '',
  programServiceId: '',
  unitCount: 1,
  educatorId: '',
  isMakeup: false,
})

const errors = reactive<Record<string, string>>({})

watch(() => form.campusId, (_, previous) => {
  if (previous !== undefined && previous !== '') form.roomId = ''
})

watch(() => form.studentId, async (studentId) => {
  if (fixedService.value) return
  form.studentProgramId = ''
  studentPrograms.value = []
  if (!studentId) return
  const res = await studentProgramService.listStudentPrograms({ studentId, status: 'active', page: 1, pageSize: 50 })
  if (res.success && res.data) studentPrograms.value = res.data.items
  if (studentPrograms.value.length === 1) form.studentProgramId = studentPrograms.value[0].id
})

watch(() => form.studentProgramId, async (spId) => {
  if (fixedService.value) return
  form.programServiceId = ''
  programServices.value = []
  const sp = studentPrograms.value.find((p) => p.id === spId)
  if (!sp) return
  if (sp.campusId && !form.campusId) form.campusId = sp.campusId
  const res = await programService.getProgram(sp.programId)
  if (res.success && res.data) programServices.value = [...res.data.services].sort((a, b) => a.sortOrder - b.sortOrder)
  if (programServices.value.length === 1) form.programServiceId = programServices.value[0].id
})

const selectedService = computed(() => {
  if (fixedService.value) return fixedService.value
  const s = programServices.value.find((x) => x.id === form.programServiceId)
  return s ? { id: s.id, name: s.name, minutes: s.defaultDurationMinutes } : null
})

/** Hizmetli seansın dakika cinsinden süresi; düzenlemede mevcut süre korunur. */
const serviceMinutes = computed(() => {
  if (!selectedService.value) return 0
  if (isEdit) return editDurationMinutes.value
  return (selectedService.value.minutes ?? 0) * form.unitCount
})

const computedEnd = computed(() => {
  if (!selectedService.value || !form.startsAt || !serviceMinutes.value) return ''
  const end = new Date(new Date(form.startsAt).getTime() + serviceMinutes.value * 60000)
  return end.toLocaleString('tr-TR', { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit' })
})

function applyFixedService(s: SessionDto) {
  fixedService.value = s.programServiceId
    ? { id: s.programServiceId, name: s.programServiceName ?? '—', minutes: null }
    : null
  form.programServiceId = s.programServiceId ?? ''
  form.unitCount = s.unitCount ?? 1
}

onMounted(async () => {
  await Promise.all([
    refData.getValues('SESSION_TYPE').then(v => { sessionTypes.value = v }),
    campusService.list({ page: 1, pageSize: 200 }).then((res) => {
      if (res.success && res.data) campuses.value = res.data.items
    }),
  ])
  if (isEdit && sessionId) {
    await store.fetchSession(sessionId)
    const s = store.currentSession
    if (s) {
      form.campusId = s.campusId ?? ''
      form.roomId = s.roomId ?? ''
      form.sessionTypeId = s.sessionTypeId
      form.title = s.title ?? ''
      form.startsAt = isoToLocalInput(s.startsAt)
      form.endsAt = isoToLocalInput(s.endsAt)
      applyFixedService(s)
      editDurationMinutes.value = Math.round((new Date(s.endsAt).getTime() - new Date(s.startsAt).getTime()) / 60000)
    }
  } else if (makeupForId) {
    const res = await schedulingService.getSession(makeupForId)
    const missed = res.success ? res.data : null
    if (missed) {
      applyFixedService(missed)
      form.isMakeup = true
      form.sessionTypeId = missed.sessionTypeId
      form.campusId = missed.campusId ?? ''
      form.title = missed.title ?? ''
      form.studentId = (route.query.studentId as string | undefined) ?? missed.participants[0]?.studentId ?? ''
      form.educatorId = missed.educators.find((e) => e.role === 'lead')?.educatorId ?? ''
      if (fixedService.value) {
        // Kaçırılan seansın süresinden birim süreyi çıkar (seans sayısı aynı kalır).
        const minutes = Math.round((new Date(missed.endsAt).getTime() - new Date(missed.startsAt).getTime()) / 60000)
        fixedService.value.minutes = Math.round(minutes / Math.max(1, missed.unitCount ?? 1))
      }
    }
  }
})

function validate(): boolean {
  Object.keys(errors).forEach(k => delete (errors as Record<string, string>)[k])
  if (!form.title.trim()) errors.title = t('validation.required', { field: t('scheduling.session.titleField') })
  if (!form.sessionTypeId) errors.sessionTypeId = t('validation.required', { field: t('scheduling.session.type') })
  if (!form.startsAt) errors.startsAt = t('validation.required', { field: t('scheduling.session.startsAt') })
  if (form.studentId && !fixedService.value && studentPrograms.value.length > 0 && !form.studentProgramId) {
    errors.studentProgramId = t('validation.required', { field: t('scheduling.session.studentProgram') })
  }
  if (selectedService.value) {
    if (!isEdit && !fixedService.value && !selectedService.value.minutes) {
      errors.programServiceId = t('scheduling.session.serviceDurationMissing')
    }
    if (!Number.isInteger(form.unitCount) || form.unitCount < 1) {
      errors.unitCount = t('validation.required', { field: t('scheduling.session.unitCount') })
    }
  } else if (!form.endsAt) {
    errors.endsAt = t('validation.required', { field: t('scheduling.session.endsAt') })
  }
  return Object.keys(errors).length === 0
}

async function submit() {
  if (!validate()) return
  const hasService = !!selectedService.value
  try {
    if (isEdit && sessionId) {
      await store.rescheduleSession(sessionId, {
        newStartsAt: localInputToIso(form.startsAt),
        newEndsAt: hasService ? undefined : localInputToIso(form.endsAt),
        roomId: form.roomId || undefined,
        rowVersion: store.currentSession!.rowVersion,
      })
      router.push({ name: 'session-detail', params: { id: sessionId } })
    } else {
      const created = await store.createSession({
        campusId: form.campusId || undefined,
        roomId: form.roomId || undefined,
        sessionTypeId: form.sessionTypeId,
        title: form.title,
        startsAt: localInputToIso(form.startsAt),
        endsAt: hasService ? undefined : localInputToIso(form.endsAt),
        programServiceId: form.programServiceId || undefined,
        unitCount: hasService ? form.unitCount : undefined,
        isMakeup: form.isMakeup,
        participantStudentIds: form.studentId ? [form.studentId] : [],
        educatorAssignments: form.educatorId ? [{ educatorId: form.educatorId, role: 'lead' }] : [],
      })
      router.push({ name: 'session-detail', params: { id: created.id } })
    }
  } catch (e: unknown) {
    errors.submit = (e as Error).message
  }
}

const inputClass = 'w-full px-3 py-2 text-sm rounded-lg border bg-transparent focus:outline-none focus:ring-1 focus:ring-primary'
</script>

<template>
  <div>
    <PageHeader
      :title="isEdit ? t('scheduling.session.edit') : t('scheduling.session.create')"
      :description="isEdit ? t('scheduling.session.editDescription') : t('scheduling.session.createDescription')"
    />

    <div class="max-w-2xl">
      <div class="rounded-xl border border-border bg-card shadow-sm p-6 space-y-5">

        <div v-if="errors.submit" class="p-3 rounded-lg bg-red-50 border border-red-200 text-sm text-red-700">
          {{ errors.submit }}
        </div>

        <div v-if="form.isMakeup" class="p-3 rounded-lg bg-blue-50 border border-blue-200 text-sm text-blue-800">
          {{ t('scheduling.makeup.createFromMissedHint') }}
        </div>

        <div>
          <label class="block text-sm font-medium text-foreground mb-1.5">
            {{ t('scheduling.session.titleField') }} <span class="text-red-500">*</span>
          </label>
          <input
            v-model="form.title"
            type="text"
            :class="[inputClass, errors.title ? 'border-red-400' : 'border-border']"
          />
          <p v-if="errors.title" class="text-xs text-red-500 mt-1">{{ errors.title }}</p>
        </div>

        <div>
          <label class="block text-sm font-medium text-foreground mb-1.5">
            {{ t('scheduling.session.type') }} <span class="text-red-500">*</span>
          </label>
          <select
            v-model="form.sessionTypeId"
            :class="[inputClass, errors.sessionTypeId ? 'border-red-400' : 'border-border']"
          >
            <option value="">{{ t('common.select') }}</option>
            <option v-for="st in sessionTypes" :key="st.id" :value="st.id">{{ st.label }}</option>
          </select>
          <p v-if="errors.sessionTypeId" class="text-xs text-red-500 mt-1">{{ errors.sessionTypeId }}</p>
        </div>

        <!-- Kim + hangi hizmet (yeni seans) -->
        <template v-if="!isEdit">
          <div class="grid grid-cols-2 gap-4">
            <div>
              <label class="block text-sm font-medium text-foreground mb-1.5">{{ t('scheduling.session.student') }}</label>
              <StudentPicker v-model="form.studentId" :disabled="!!fixedService" />
            </div>
            <div>
              <label class="block text-sm font-medium text-foreground mb-1.5">{{ t('scheduling.recurring.leadEducator') }}</label>
              <EducatorPicker v-model="form.educatorId" />
            </div>
            <p class="col-span-2 text-xs text-muted-foreground -mt-2">{{ t('scheduling.session.participantsLaterHint') }}</p>
          </div>

          <div v-if="!fixedService && form.studentId" class="grid grid-cols-2 gap-4">
            <div>
              <label class="block text-sm font-medium text-foreground mb-1.5">{{ t('scheduling.session.studentProgram') }}</label>
              <select
                v-model="form.studentProgramId"
                :class="[inputClass, errors.studentProgramId ? 'border-red-400' : 'border-border']"
              >
                <option value="">{{ t('common.select') }}</option>
                <option v-for="sp in studentPrograms" :key="sp.id" :value="sp.id">{{ sp.programName }}</option>
              </select>
              <p v-if="errors.studentProgramId" class="text-xs text-red-500 mt-1">{{ errors.studentProgramId }}</p>
              <p v-else-if="studentPrograms.length === 0" class="text-xs text-amber-600 mt-1">{{ t('scheduling.recurring.noActivePrograms') }}</p>
            </div>
            <div>
              <label class="block text-sm font-medium text-foreground mb-1.5">{{ t('scheduling.session.service') }}</label>
              <select
                v-model="form.programServiceId"
                :disabled="!form.studentProgramId"
                :class="[inputClass, errors.programServiceId ? 'border-red-400' : 'border-border', !form.studentProgramId ? 'opacity-50' : '']"
              >
                <option value="">{{ t('scheduling.session.noService') }}</option>
                <option v-for="sv in programServices" :key="sv.id" :value="sv.id">
                  {{ sv.name }}<template v-if="sv.defaultDurationMinutes"> · {{ t('scheduling.session.minutesPerSession', { n: sv.defaultDurationMinutes }) }}</template>
                </option>
              </select>
              <p v-if="errors.programServiceId" class="text-xs text-red-500 mt-1">{{ errors.programServiceId }}</p>
            </div>
            <p v-if="form.studentProgramId && !form.programServiceId" class="col-span-2 text-xs text-amber-600 -mt-2">
              {{ t('scheduling.session.noServiceNoCredit') }}
            </p>
          </div>
        </template>

        <div v-if="fixedService" class="text-sm">
          <span class="text-muted-foreground">{{ t('scheduling.session.service') }}:</span>
          <span class="font-medium text-foreground ml-1">{{ fixedService.name }}</span>
          <span class="text-muted-foreground ml-2">· {{ t('scheduling.session.unitCountValue', { n: form.unitCount }) }}</span>
        </div>

        <!-- Zaman -->
        <div class="grid grid-cols-2 gap-4">
          <div>
            <label class="block text-sm font-medium text-foreground mb-1.5">
              {{ t('scheduling.session.startsAt') }} <span class="text-red-500">*</span>
            </label>
            <DateInput
              v-model="form.startsAt"
              type="datetime-local"
              :class="[inputClass, errors.startsAt ? 'border-red-400' : 'border-border']"
            />
            <p v-if="errors.startsAt" class="text-xs text-red-500 mt-1">{{ errors.startsAt }}</p>
          </div>

          <div v-if="selectedService && !fixedService">
            <label class="block text-sm font-medium text-foreground mb-1.5">
              {{ t('scheduling.session.unitCount') }} <span class="text-red-500">*</span>
            </label>
            <input
              v-model.number="form.unitCount"
              type="number"
              min="1"
              step="1"
              :class="[inputClass, errors.unitCount ? 'border-red-400' : 'border-border']"
            />
            <p v-if="errors.unitCount" class="text-xs text-red-500 mt-1">{{ errors.unitCount }}</p>
          </div>
          <div v-else-if="selectedService" class="flex items-end pb-2">
            <p class="text-xs text-muted-foreground">{{ isEdit ? t('scheduling.session.serviceKeepsDuration') : '' }}</p>
          </div>
          <div v-else>
            <label class="block text-sm font-medium text-foreground mb-1.5">
              {{ t('scheduling.session.endsAt') }} <span class="text-red-500">*</span>
            </label>
            <DateInput
              v-model="form.endsAt"
              type="datetime-local"
              :class="[inputClass, errors.endsAt ? 'border-red-400' : 'border-border']"
            />
            <p v-if="errors.endsAt" class="text-xs text-red-500 mt-1">{{ errors.endsAt }}</p>
          </div>

          <p v-if="selectedService && serviceMinutes" class="col-span-2 text-xs text-muted-foreground -mt-2">
            {{ t('scheduling.session.computedDuration', { n: serviceMinutes }) }}<template v-if="computedEnd"> · {{ t('scheduling.session.computedEnd', { time: computedEnd }) }}</template>
          </p>
        </div>

        <div class="grid grid-cols-2 gap-4">
          <div>
            <label class="block text-sm font-medium text-foreground mb-1.5">{{ t('campus.name') }}</label>
            <select
              v-model="form.campusId"
              :disabled="isEdit"
              :class="[inputClass, 'border-border disabled:opacity-50']"
            >
              <option value="">{{ t('common.allCampuses') }}</option>
              <option v-for="c in campuses" :key="c.id" :value="c.id">{{ c.name }}</option>
            </select>
          </div>
          <div>
            <label class="block text-sm font-medium text-foreground mb-1.5">{{ t('scheduling.session.room') }}</label>
            <RoomPicker v-model="form.roomId" :campus-id="form.campusId" />
          </div>
        </div>

        <div class="flex justify-end gap-3 pt-2">
          <button
            @click="router.back()"
            class="px-4 py-2 text-sm border border-border rounded-lg hover:bg-accent"
          >{{ t('common.cancel') }}</button>
          <button
            @click="submit"
            :disabled="store.saving"
            class="px-4 py-2 text-sm bg-primary text-primary-foreground rounded-lg hover:opacity-90 disabled:opacity-50"
          >
            {{ store.saving ? t('common.saving') : t('common.save') }}
          </button>
        </div>
      </div>
    </div>
  </div>
</template>
