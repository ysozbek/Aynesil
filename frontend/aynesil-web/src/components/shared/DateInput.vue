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
 *
 * Klavye: yalnızca rakam yazılır, ayraçlar kendiliğinden eklenir (21122027 → 21.12.2027). Tarih (ve saat)
 * tamamlanınca değer işlenir. Tarih-saat alanında saat kendiliğinden konmaz: gün seçilir, değer saat de
 * seçilince oluşur; saat seçilmeden kapatılırsa alan önceki değerine döner.
 *
 * Saat ve dakika, yerleşik `<select>` yerine panelde tıklanır (açılır menü, gövdeye taşınmış panelde
 * tarayıcıya göre sorun çıkarabiliyor).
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
/** Maske: rakam sayısı ve her rakamdan önce gelecek ayraç. */
const MASK = {
  date: { digits: 8, sep: { 2: '.', 4: '.' } as Record<number, string> },
  'datetime-local': { digits: 12, sep: { 2: '.', 4: '.', 8: ' ', 10: ':' } as Record<number, string> },
  time: { digits: 4, sep: { 2: ':' } as Record<number, string> },
} as const
const PLACEHOLDER_KEY = {
  date: 'common.datePicker.placeholderDate',
  'datetime-local': 'common.datePicker.placeholderDateTime',
  time: 'common.datePicker.placeholderTime',
} as const

// Sağdaki simge (takvim / saat): sarmalayıcı eleman eklemeden, çağıranın yerleşimini bozmamak için arka plan.
const svg = (body: string) => `url("data:image/svg+xml,${encodeURIComponent(
  `<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='#9ca3af' stroke-width='1.8' stroke-linecap='round' stroke-linejoin='round'>${body}</svg>`)}")`
const CALENDAR_ICON = svg("<rect x='3' y='4.5' width='18' height='16' rx='2'/><path d='M3 9.5h18M8 2.5v4M16 2.5v4'/>")
const CLOCK_ICON = svg("<circle cx='12' cy='12' r='9'/><path d='M12 7v5l3 2'/>")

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
/** Tarih-saatte saati henüz seçilmemiş gün (değer yayılmaz). */
const pendingDate = ref<Date | null>(null)

function showSelected() {
  text.value = selected.value ? format(selected.value, DISPLAY_FORMAT[props.type]) : ''
}
watch([() => props.modelValue, () => props.type], () => {
  pendingDate.value = null
  showSelected()
}, { immediate: true })

function commit(d: Date | null) {
  pendingDate.value = null
  const value = d ? format(d, MODEL_FORMAT[props.type]) : ''
  text.value = d ? format(d, DISPLAY_FORMAT[props.type]) : ''
  if (value === (props.modelValue ?? '')) return
  emit('update:modelValue', value)
  emit('change', value)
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

// ── Klavye: maske ────────────────────────────────────────────────────────────
function maskDigits(digits: string) {
  const { sep } = MASK[props.type]
  let out = ''
  for (let i = 0; i < digits.length; i++) out += (sep[i] ?? '') + digits[i]
  return out
}

function onInput(e: Event) {
  const el = e.target as HTMLInputElement
  const digits = el.value.replace(/\D/g, '').slice(0, MASK[props.type].digits)
  text.value = maskDigits(digits)
  el.value = text.value
  pendingDate.value = null
  if (!open.value) openPanel()
  readText(false)
}

/**
 * Yazılan metni okur. Tamamsa değeri işler; tarih-saatte yalnızca tarih yazıldıysa günü bekletir.
 * `final` (alan terk edildi / Enter): eksik ya da geçersiz giriş önceki değere döner.
 */
function readText(final: boolean) {
  const digits = text.value.replace(/\D/g, '')
  if (!digits) { resetEmpty(); return }
  const ref0 = selected.value ?? new Date()
  if (props.type === 'datetime-local' && digits.length === 8) {
    const d = parse(digits, 'ddMMyyyy', ref0)
    if (isValid(d) && dayAllowed(d)) {
      pendingDate.value = d
      viewMonth.value = startOfMonth(d)
      if (!final) return
    }
  }
  if (digits.length === MASK[props.type].digits) {
    const f = props.type === 'date' ? 'ddMMyyyy' : props.type === 'time' ? 'HHmm' : 'ddMMyyyyHHmm'
    const d = parse(digits, f, ref0)
    if (isValid(d) && withinRange(d)) {
      if (hasDate.value) viewMonth.value = startOfMonth(d)
      commit(d)
      if (props.type === 'date') closePanel()
      return
    }
  }
  if (final) { pendingDate.value = null; showSelected() }
}

/** Alan boşaltıldı: değer silinir, takvim ilk açıldığı hale döner (bugünün ayı, saat sütunları başta). */
function resetEmpty() {
  commit(null)
  viewMonth.value = initialMonth()
  for (const el of [hoursEl.value, minutesEl.value]) if (el) el.scrollTop = 0
}

// ── Açılır takvim ────────────────────────────────────────────────────────────
const open = ref(false)
const inputEl = ref<HTMLInputElement | null>(null)
const panelEl = ref<HTMLElement | null>(null)
const hoursEl = ref<HTMLElement | null>(null)
const minutesEl = ref<HTMLElement | null>(null)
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
const selectedKey = computed(() => {
  const d = pendingDate.value ?? selected.value
  return d && hasDate.value ? format(d, 'yyyy-MM-dd') : null
})

/** Saat seçilebilir mi: tarih-saatte önce gün seçilmeli. */
const timeEnabled = computed(() => props.type === 'time' || !!selected.value || !!pendingDate.value)
const hours = Array.from({ length: 24 }, (_, i) => i)
const minutes = computed(() => {
  const base = Array.from({ length: 12 }, (_, i) => i * 5)
  const m = selected.value?.getMinutes()
  return m !== undefined && !base.includes(m) ? [...base, m].sort((a, b) => a - b) : base
})
const selHour = computed(() => selected.value?.getHours() ?? null)
const selMinute = computed(() => selected.value?.getMinutes() ?? null)
const pad = (n: number) => String(n).padStart(2, '0')

function scrollTimeIntoView() {
  for (const el of [hoursEl.value, minutesEl.value]) {
    const active = el?.querySelector<HTMLElement>('[data-active="true"]')
    if (el && active) el.scrollTop = active.offsetTop - el.clientHeight / 2 + active.offsetHeight / 2
  }
}

/** Sayfa kaydırılınca paneli alana yeniden hizala; panelin kendi içindeki (saat/dakika sütunu) kaydırma hariç. */
function onScroll(e: Event) {
  if (panelEl.value && e.target instanceof Node && panelEl.value.contains(e.target)) return
  position()
}

function initialMonth() {
  return startOfMonth(minDay.value ? parse(minDay.value, 'yyyy-MM-dd', new Date()) : new Date())
}

function position() {
  const el = inputEl.value
  if (!el) return
  const r = el.getBoundingClientRect()
  const panelHeight = panelEl.value?.offsetHeight ?? 340
  const panelWidth = panelEl.value?.offsetWidth ?? 280
  const below = window.innerHeight - r.bottom
  const top = below < panelHeight + 8 && r.top > panelHeight + 8 ? r.top - panelHeight - 4 : r.bottom + 4
  const left = Math.min(r.left, window.innerWidth - panelWidth - 8)
  panelStyle.value = { top: `${top}px`, left: `${Math.max(8, left)}px` }
}

async function openPanel() {
  if (props.disabled || open.value) return
  viewMonth.value = selected.value ? startOfMonth(selected.value) : initialMonth()
  open.value = true
  await nextTick()
  position()
  scrollTimeIntoView()
}
function closePanel() {
  open.value = false
  // Saati seçilmemiş gün değer değildir: alan önceki değerine döner.
  if (pendingDate.value) { pendingDate.value = null; showSelected() }
}

/** Gün seçimi. Tarih-saatte mevcut saat korunur; değer yoksa saat seçilene kadar gün bekler. */
function chooseDay(d: Date) {
  if (!hasTime.value) { commit(d); closePanel(); return }
  if (selected.value) {
    const next = new Date(d)
    next.setHours(selected.value.getHours(), selected.value.getMinutes(), 0, 0)
    commit(next)
    return
  }
  pendingDate.value = d
  text.value = format(d, DISPLAY_FORMAT.date)
}

function pickDay(d: Date) {
  if (!dayAllowed(d)) return
  chooseDay(new Date(d))
}

function pickHour(h: number) {
  if (!timeEnabled.value) return
  const source = selected.value ?? pendingDate.value
  const base = source ? new Date(source) : new Date()
  base.setHours(h, selected.value ? selected.value.getMinutes() : 0, 0, 0)   // ilk saat seçimi: :00
  if (withinRange(base)) commit(base)
}

function pickMinute(m: number) {
  if (!selected.value) return
  const base = new Date(selected.value)
  base.setMinutes(m, 0, 0)
  commit(base)
  closePanel()
}

function pickToday() {
  const today = new Date()
  if (!dayAllowed(today)) return
  viewMonth.value = startOfMonth(today)
  chooseDay(today)
}

function clear() {
  resetEmpty()
  closePanel()
}

function onDocumentPointer(e: Event) {
  const target = e.target as Node
  if (inputEl.value?.contains(target) || panelEl.value?.contains(target)) return
  readText(true)
  closePanel()
}
function onKeydown(e: KeyboardEvent) {
  if (e.key === 'Enter') { e.preventDefault(); readText(true); closePanel() }
  else if (e.key === 'Tab') { readText(true); closePanel() }
  else if (e.key === 'Escape') closePanel()
  else if (e.key === 'ArrowDown' && !open.value) openPanel()
}

watch(open, (isOpen) => {
  if (isOpen) {
    document.addEventListener('mousedown', onDocumentPointer, true)
    window.addEventListener('resize', position)
    window.addEventListener('scroll', onScroll, true)
  } else {
    document.removeEventListener('mousedown', onDocumentPointer, true)
    window.removeEventListener('resize', position)
    window.removeEventListener('scroll', onScroll, true)
  }
})
// Değer klavyeden ya da başka yoldan değişince seçili saat/dakika sütunda görünsün.
watch(selected, async () => { if (open.value) { await nextTick(); scrollTimeIntoView() } })
onBeforeUnmount(() => { open.value = false })
</script>

<template>
  <input
    ref="inputEl"
    v-bind="$attrs"
    :value="text"
    type="text"
    inputmode="numeric"
    autocomplete="off"
    :maxlength="type === 'datetime-local' ? 16 : type === 'date' ? 10 : 5"
    :placeholder="placeholder ?? t(PLACEHOLDER_KEY[type])"
    :style="{
      backgroundImage: type === 'time' ? CLOCK_ICON : CALENDAR_ICON,
      backgroundRepeat: 'no-repeat',
      backgroundPosition: 'right 0.75rem center',
      backgroundSize: '1rem',
      paddingRight: '2.25rem',
    }"
    :disabled="disabled"
    :required="required"
    @input="onInput"
    @focus="openPanel"
    @click="openPanel"
    @keydown="onKeydown"
  />
  <!-- Modallar (FormModal, ConfirmModal) z-[9999]: takvim onların üstünde açılmalı. -->
  <Teleport to="body">
    <div
      v-if="open"
      ref="panelEl"
      class="fixed z-[10000] rounded-xl border border-border bg-card shadow-lg p-3 text-sm select-none"
      :style="panelStyle"
      @mousedown.prevent
    >
      <div class="flex gap-3">
        <!-- Takvim -->
        <div v-if="hasDate" class="w-[15.5rem]">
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
        </div>

        <!-- Saat : dakika -->
        <div v-if="hasTime" class="flex flex-col" :class="hasDate ? 'pl-3 border-l border-border' : ''">
          <div class="flex gap-1 text-xs text-muted-foreground mb-2">
            <span class="w-11 text-center">{{ t('common.datePicker.hour') }}</span>
            <span class="w-11 text-center">{{ t('common.datePicker.minute') }}</span>
          </div>
          <div class="flex gap-1 h-[15.5rem]">
            <div
              ref="hoursEl"
              data-part="hours"
              class="w-11 overflow-y-auto rounded-md"
              :class="pendingDate ? 'ring-1 ring-primary/60' : ''"
            >
              <button
                v-for="h in hours"
                :key="h"
                type="button"
                :disabled="!timeEnabled"
                :data-active="h === selHour"
                class="w-full h-7 rounded-md text-sm tabular-nums transition-colors disabled:opacity-30 disabled:cursor-not-allowed"
                :class="h === selHour ? 'bg-primary text-primary-foreground' : 'hover:bg-accent'"
                @click="pickHour(h)"
              >{{ pad(h) }}</button>
            </div>
            <div ref="minutesEl" data-part="minutes" class="w-11 overflow-y-auto rounded-md">
              <button
                v-for="m in minutes"
                :key="m"
                type="button"
                :disabled="!selected"
                :data-active="m === selMinute"
                class="w-full h-7 rounded-md text-sm tabular-nums transition-colors disabled:opacity-30 disabled:cursor-not-allowed"
                :class="m === selMinute ? 'bg-primary text-primary-foreground' : 'hover:bg-accent'"
                @click="pickMinute(m)"
              >{{ pad(m) }}</button>
            </div>
          </div>
        </div>
      </div>

      <!-- Yer hep ayrılır: panel yüksekliği değişip açıkken kaymasın. -->
      <p v-if="hasTime && hasDate" class="mt-2 h-4 text-xs text-primary" :class="pendingDate ? 'visible' : 'invisible'">{{ t('common.datePicker.chooseTime') }}</p>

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
