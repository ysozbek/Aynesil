<script setup lang="ts">
/**
 * Yerel ayardan bağımsız tarih / tarih-saat / saat alanı.
 *
 * Tarayıcının yerleşik `<input type="date|datetime-local|time">` alanı biçimi işletim sisteminin / tarayıcının
 * bölge ayarından alır (ör. 12/12/2026, 12:30 PM); sayfa dili bunu değiştirmez. Bu bileşen her zaman
 * Türkiye biçimini gösterir: GG.AA.YYYY ve 24 saat (SS:dd), takvim Pazartesi'den başlar.
 *
 * v-model değeri yerleşik alanla aynıdır, böylece çağıran kod değişmez:
 *   date → 'YYYY-MM-DD', datetime-local → 'YYYY-MM-DDTHH:mm', time → 'HH:mm' (boş → '').
 * Klavyeyle de yazılabilir (ör. 05.01.2027 14:30); alan terk edilince ya da Enter'da okunur.
 */
import { ref, computed, watch, nextTick, onBeforeUnmount } from 'vue'
import { useI18n } from 'vue-i18n'
import {
  addDays, addMonths, eachDayOfInterval, endOfMonth, endOfWeek, format, isValid, parse,
  startOfMonth, startOfWeek, isSameMonth,
} from 'date-fns'
import { tr } from 'date-fns/locale'

defineOptions({ inheritAttrs: false })

const props = withDefaults(defineProps<{
  modelValue?: string | null
  type?: 'date' | 'datetime-local' | 'time'
  min?: string | null
  max?: string | null
  disabled?: boolean
  required?: boolean
  placeholder?: string
}>(), { type: 'date', modelValue: '', min: null, max: null })

const emit = defineEmits<{
  'update:modelValue': [value: string]
  change: [value: string]
}>()

const { t } = useI18n()

const MODEL_FORMAT = { date: 'yyyy-MM-dd', 'datetime-local': "yyyy-MM-dd'T'HH:mm", time: 'HH:mm' } as const
const DISPLAY_FORMAT = { date: 'dd.MM.yyyy', 'datetime-local': 'dd.MM.yyyy HH:mm', time: 'HH:mm' } as const
const PLACEHOLDER = { date: 'GG.AA.YYYY', 'datetime-local': 'GG.AA.YYYY SS:dd', time: 'SS:dd' } as const

const hasDate = computed(() => props.type !== 'time')
const hasTime = computed(() => props.type !== 'date')

function parseModel(value?: string | null): Date | null {
  if (!value) return null
  // Bazı ekranlar saniyeli ('HH:mm:ss') ya da tam ISO değer verebilir: ilk anlamlı kısmı al.
  const v = props.type === 'time' ? value.slice(0, 5) : props.type === 'date' ? value.slice(0, 10) : value.slice(0, 16)
  const d = parse(v, MODEL_FORMAT[props.type], new Date())
  return isValid(d) ? d : null
}

const selected = computed(() => parseModel(props.modelValue))
const text = ref('')
watch([() => props.modelValue, () => props.type], () => {
  text.value = selected.value ? format(selected.value, DISPLAY_FORMAT[props.type]) : ''
}, { immediate: true })

function commit(d: Date | null) {
  const value = d ? format(d, MODEL_FORMAT[props.type]) : ''
  text.value = d ? format(d, DISPLAY_FORMAT[props.type]) : ''
  if (value === (props.modelValue ?? '')) return
  emit('update:modelValue', value)
  emit('change', value)
}

/** Yazılan metni oku: 5.1.2027, 05.01.2027 14:30, 05/01/2027, 1430 gibi girişler kabul edilir. */
function commitText() {
  const raw = text.value.trim()
  if (!raw) { commit(null); return }
  const normalized = raw.replace(/[/-]/g, '.').replace(/\s+/g, ' ')
  const candidates = props.type === 'time'
    ? ['HH:mm', 'H:mm', 'HHmm', 'H']
    : props.type === 'date'
      ? ['dd.MM.yyyy', 'd.M.yyyy', 'dd.MM.yy', 'd.M.yy', 'ddMMyyyy']
      : ['dd.MM.yyyy HH:mm', 'd.M.yyyy H:mm', 'dd.MM.yyyy', 'd.M.yyyy', 'dd.MM.yy HH:mm', 'd.M.yy H:mm']
  for (const f of candidates) {
    const d = parse(normalized, f, selected.value ?? new Date())
    if (isValid(d) && withinRange(d)) { commit(d); return }
  }
  // Okunamadı ya da aralık dışında: önceki değere dön.
  text.value = selected.value ? format(selected.value, DISPLAY_FORMAT[props.type]) : ''
}

// ── Aralık (min / max) ───────────────────────────────────────────────────────
const minDay = computed(() => (props.min ? props.min.slice(0, 10) : null))
const maxDay = computed(() => (props.max ? props.max.slice(0, 10) : null))
function dayAllowed(d: Date) {
  const k = format(d, 'yyyy-MM-dd')
  return (!minDay.value || k >= minDay.value) && (!maxDay.value || k <= maxDay.value)
}
function withinRange(d: Date) {
  return props.type === 'time' || dayAllowed(d)
}

// ── Açılır takvim ────────────────────────────────────────────────────────────
const open = ref(false)
const inputEl = ref<HTMLInputElement | null>(null)
const panelEl = ref<HTMLElement | null>(null)
const panelStyle = ref<Record<string, string>>({})
const viewMonth = ref(startOfMonth(new Date()))

const weekdays = computed(() => {
  const start = startOfWeek(new Date(), { weekStartsOn: 1 })
  return Array.from({ length: 7 }, (_, i) => format(addDays(start, i), 'EEEEEE', { locale: tr }))
})
const monthLabel = computed(() => format(viewMonth.value, 'LLLL yyyy', { locale: tr }))
const days = computed(() => eachDayOfInterval({
  start: startOfWeek(startOfMonth(viewMonth.value), { weekStartsOn: 1 }),
  end: endOfWeek(endOfMonth(viewMonth.value), { weekStartsOn: 1 }),
}))
const todayKey = format(new Date(), 'yyyy-MM-dd')
const selectedKey = computed(() => (selected.value && hasDate.value ? format(selected.value, 'yyyy-MM-dd') : null))

const hours = Array.from({ length: 24 }, (_, i) => i)
const minutes = computed(() => {
  const base = Array.from({ length: 12 }, (_, i) => i * 5)
  const m = selected.value?.getMinutes()
  return m !== undefined && !base.includes(m) ? [...base, m].sort((a, b) => a - b) : base
})
const pad = (n: number) => String(n).padStart(2, '0')

function position() {
  const el = inputEl.value
  if (!el) return
  const r = el.getBoundingClientRect()
  const panelHeight = panelEl.value?.offsetHeight ?? 340
  const below = window.innerHeight - r.bottom
  const top = below < panelHeight + 8 && r.top > panelHeight + 8 ? r.top - panelHeight - 4 : r.bottom + 4
  const left = Math.min(r.left, window.innerWidth - (panelEl.value?.offsetWidth ?? 280) - 8)
  panelStyle.value = { top: `${top}px`, left: `${Math.max(8, left)}px` }
}

async function openPanel() {
  if (props.disabled || open.value) return
  viewMonth.value = startOfMonth(selected.value ?? (minDay.value ? parse(minDay.value, 'yyyy-MM-dd', new Date()) : new Date()))
  open.value = true
  await nextTick()
  position()
}
function closePanel() {
  open.value = false
}

function pickDay(d: Date) {
  if (!dayAllowed(d)) return
  const next = new Date(d)
  if (hasTime.value) {
    const base = selected.value
    next.setHours(base ? base.getHours() : 9, base ? base.getMinutes() : 0, 0, 0)
  }
  commit(next)
  if (!hasTime.value) closePanel()
}

function setTime(part: 'h' | 'm', value: number) {
  const base = selected.value ? new Date(selected.value) : new Date()
  if (!selected.value) base.setHours(9, 0, 0, 0)
  if (part === 'h') base.setHours(value)
  else base.setMinutes(value)
  base.setSeconds(0, 0)
  if (!withinRange(base)) return
  commit(base)
}

function pickToday() {
  const now = new Date()
  if (hasTime.value && selected.value) now.setHours(selected.value.getHours(), selected.value.getMinutes(), 0, 0)
  else if (hasTime.value) now.setMinutes(Math.ceil(now.getMinutes() / 5) * 5 % 60, 0, 0)
  if (!withinRange(now)) return
  viewMonth.value = startOfMonth(now)
  commit(now)
  if (!hasTime.value) closePanel()
}

function clear() {
  commit(null)
  closePanel()
}

function onDocumentPointer(e: Event) {
  const target = e.target as Node
  if (inputEl.value?.contains(target) || panelEl.value?.contains(target)) return
  commitText()
  closePanel()
}
function onKeydown(e: KeyboardEvent) {
  if (e.key === 'Enter') { e.preventDefault(); commitText(); closePanel() }
  else if (e.key === 'Tab') { commitText(); closePanel() }
  else if (e.key === 'Escape') closePanel()
  else if (e.key === 'ArrowDown' && !open.value) openPanel()
}

watch(open, (isOpen) => {
  if (isOpen) {
    document.addEventListener('mousedown', onDocumentPointer, true)
    window.addEventListener('resize', position)
    window.addEventListener('scroll', position, true)
  } else {
    document.removeEventListener('mousedown', onDocumentPointer, true)
    window.removeEventListener('resize', position)
    window.removeEventListener('scroll', position, true)
  }
})
onBeforeUnmount(() => { open.value = false })
</script>

<template>
  <input
    ref="inputEl"
    v-bind="$attrs"
    v-model="text"
    type="text"
    inputmode="numeric"
    autocomplete="off"
    :placeholder="placeholder ?? PLACEHOLDER[type]"
    :disabled="disabled"
    :required="required"
    @focus="openPanel"
    @click="openPanel"
    @blur="() => { if (!open) commitText() }"
    @keydown="onKeydown"
  />
  <!-- Modallar (FormModal, ConfirmModal) z-[9999]: takvim onların üstünde açılmalı. -->
  <Teleport to="body">
    <div
      v-if="open"
      ref="panelEl"
      class="fixed z-[10000] w-[17rem] rounded-xl border border-border bg-card shadow-lg p-3 text-sm select-none"
      :style="panelStyle"
    >
      <template v-if="hasDate">
        <div class="flex items-center justify-between mb-2">
          <button type="button" class="h-7 w-7 rounded-md hover:bg-accent" :aria-label="t('common.datePicker.prevMonth')" @click="viewMonth = addMonths(viewMonth, -1)">‹</button>
          <span class="font-semibold capitalize">{{ monthLabel }}</span>
          <button type="button" class="h-7 w-7 rounded-md hover:bg-accent" :aria-label="t('common.datePicker.nextMonth')" @click="viewMonth = addMonths(viewMonth, 1)">›</button>
        </div>
        <div class="grid grid-cols-7 text-center text-xs text-muted-foreground mb-1">
          <span v-for="w in weekdays" :key="w" class="py-1 capitalize">{{ w }}</span>
        </div>
        <div class="grid grid-cols-7 gap-0.5 text-center">
          <button
            v-for="d in days"
            :key="d.toISOString()"
            type="button"
            :disabled="!dayAllowed(d)"
            class="h-8 rounded-md text-sm transition-colors disabled:opacity-30 disabled:cursor-not-allowed"
            :class="[
              format(d, 'yyyy-MM-dd') === selectedKey
                ? 'bg-primary text-primary-foreground'
                : 'hover:bg-accent',
              !isSameMonth(d, viewMonth) && format(d, 'yyyy-MM-dd') !== selectedKey ? 'text-muted-foreground/50' : '',
              format(d, 'yyyy-MM-dd') === todayKey && format(d, 'yyyy-MM-dd') !== selectedKey ? 'ring-1 ring-primary/50 font-semibold' : '',
            ]"
            @click="pickDay(d)"
          >{{ d.getDate() }}</button>
        </div>
      </template>

      <div v-if="hasTime" class="flex items-center gap-2" :class="hasDate ? 'mt-3 pt-3 border-t border-border' : ''">
        <span class="text-xs text-muted-foreground">{{ t('common.datePicker.time') }}</span>
        <select
          class="flex-1 px-2 py-1 rounded-md border border-border bg-transparent"
          :aria-label="t('common.datePicker.hour')"
          :value="selected ? selected.getHours() : ''"
          @change="setTime('h', Number(($event.target as HTMLSelectElement).value))"
        >
          <option value="" disabled>SS</option>
          <option v-for="h in hours" :key="h" :value="h">{{ pad(h) }}</option>
        </select>
        <span>:</span>
        <select
          class="flex-1 px-2 py-1 rounded-md border border-border bg-transparent"
          :aria-label="t('common.datePicker.minute')"
          :value="selected ? selected.getMinutes() : ''"
          @change="setTime('m', Number(($event.target as HTMLSelectElement).value))"
        >
          <option value="" disabled>dd</option>
          <option v-for="m in minutes" :key="m" :value="m">{{ pad(m) }}</option>
        </select>
      </div>

      <div class="flex items-center justify-between mt-3 pt-2 border-t border-border text-xs">
        <button v-if="hasDate" type="button" class="text-primary hover:underline" @click="pickToday">{{ t('common.datePicker.today') }}</button>
        <span v-else />
        <div class="flex gap-3">
          <button v-if="!required && modelValue" type="button" class="text-muted-foreground hover:underline" @click="clear">{{ t('common.clear') }}</button>
          <button type="button" class="text-muted-foreground hover:underline" @click="closePanel">{{ t('common.close') }}</button>
        </div>
      </div>
    </div>
  </Teleport>
</template>
