<script setup lang="ts">
/**
 * Öğrenci detayı → Finans: kalan seans hakkı (kredi defteri özeti), paketler, faturalar, ödemeler, burslar.
 * Finans kayıtları değişmez; düzeltme ve işlemler kendi ekranlarında yapılır (satırlar oraya gider).
 */
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { financeService } from '@/services/finance.service'
import { usePermission } from '@/composables/usePermission'
import { Permissions } from '@/constants/permissions'
import StatusBadge from '@/components/shared/StatusBadge.vue'
import StudentSection from './StudentSection.vue'
import type {
  CreditSummaryDto, InvoiceListItemDto, PaymentListItemDto, ScholarshipListItemDto, StudentPackageListItemDto,
} from '@/types/finance.types'

const props = defineProps<{ studentId: string }>()
const { t } = useI18n()
const router = useRouter()
const { can } = usePermission()

const canCredits = can(Permissions.CreditLedger.Read)
const canPackages = can(Permissions.StudentPackages.Read)
const canInvoices = can(Permissions.Invoices.Read)
const canPayments = can(Permissions.FinancePayments.Read)
const canScholarships = can(Permissions.Scholarships.Read)

const credit = ref<CreditSummaryDto | null>(null)
const packages = ref<StudentPackageListItemDto[]>([])
const invoices = ref<InvoiceListItemDto[]>([])
const payments = ref<PaymentListItemDto[]>([])
const scholarships = ref<ScholarshipListItemDto[]>([])
const loading = ref(true)

onMounted(async () => {
  const q = { studentId: props.studentId, page: 1, pageSize: 50 }
  await Promise.all([
    canCredits && financeService.getCreditSummary(props.studentId).then((r) => { if (r.success) credit.value = r.data ?? null }),
    canPackages && financeService.listStudentPackages(q).then((r) => { if (r.success && r.data) packages.value = r.data.items }),
    canInvoices && financeService.listInvoices(q).then((r) => { if (r.success && r.data) invoices.value = r.data.items }),
    canPayments && financeService.listTransactions(q).then((r) => { if (r.success && r.data) payments.value = r.data.items }),
    canScholarships && financeService.listScholarships(q).then((r) => { if (r.success && r.data) scholarships.value = r.data.items }),
  ])
  loading.value = false
})

function fmt(d: string | null | undefined): string {
  return d ? new Date(d).toLocaleDateString('tr-TR') : '—'
}
function money(v: number | null | undefined, currency = 'TRY'): string {
  return v === null || v === undefined ? '—' : new Intl.NumberFormat('tr-TR', { style: 'currency', currency }).format(v)
}
</script>

<template>
  <div class="space-y-5">
    <div v-if="canCredits && credit" class="grid grid-cols-2 md:grid-cols-4 gap-3">
      <div class="rounded-xl border border-border bg-card p-4">
        <p class="text-xs text-muted-foreground">{{ t('student.finance.remaining') }}</p>
        <p class="text-2xl font-bold text-foreground">{{ credit.totalRemaining }}</p>
      </div>
      <div class="rounded-xl border border-border bg-card p-4">
        <p class="text-xs text-muted-foreground">{{ t('student.finance.consumed') }}</p>
        <p class="text-xl font-semibold text-foreground">{{ credit.totalConsumed }} / {{ credit.totalGranted }}</p>
      </div>
      <div class="rounded-xl border border-border bg-card p-4">
        <p class="text-xs text-muted-foreground">{{ t('student.finance.activePackages') }}</p>
        <p class="text-xl font-semibold text-foreground">{{ credit.activePackages }}</p>
      </div>
      <div class="rounded-xl border border-border bg-card p-4">
        <p class="text-xs text-muted-foreground">{{ t('student.finance.expiringSoon') }}</p>
        <p :class="['text-xl font-semibold', credit.expiringWithin30Days > 0 ? 'text-amber-600' : 'text-foreground']">{{ credit.expiringWithin30Days }}</p>
      </div>
    </div>

    <StudentSection v-if="canPackages" :title="t('student.finance.packages')" :count="packages.length" :loading="loading"
      :empty="packages.length === 0" :empty-text="t('student.finance.noPackages')">
      <template #actions>
        <button v-if="can(Permissions.StudentPackages.Purchase)" type="button" class="text-xs text-primary hover:underline"
          @click="router.push({ name: 'student-package-new', query: { studentId } })">+ {{ t('student.finance.assignPackage') }}</button>
      </template>
      <ul class="divide-y divide-border">
        <li v-for="p in packages" :key="p.id" class="px-5 py-3 flex items-center gap-3 hover:bg-accent/30 cursor-pointer"
          @click="router.push({ name: 'student-package-detail', params: { id: p.id } })">
          <div class="flex-1 min-w-0">
            <p class="text-sm font-medium text-foreground">{{ p.packageDefinitionName ?? '—' }}</p>
            <p class="text-xs text-muted-foreground">{{ fmt(p.purchasedOn) }}<span v-if="p.expiresOn"> – {{ fmt(p.expiresOn) }}</span></p>
          </div>
          <span class="text-sm font-mono text-foreground" :title="t('student.finance.remaining')">{{ p.remainingCredits }} / {{ p.totalCredits }}</span>
          <StatusBadge entity="studentPackage" :status="p.status" />
        </li>
      </ul>
    </StudentSection>

    <StudentSection v-if="canInvoices" :title="t('student.finance.invoices')" :count="invoices.length" :loading="loading"
      :empty="invoices.length === 0" :empty-text="t('student.finance.noInvoices')">
      <ul class="divide-y divide-border">
        <li v-for="i in invoices" :key="i.id" class="px-5 py-3 flex items-center gap-3 hover:bg-accent/30 cursor-pointer"
          @click="router.push({ name: 'invoice-detail', params: { id: i.id } })">
          <div class="flex-1 min-w-0">
            <p class="text-sm font-medium text-foreground">{{ i.invoiceNo ?? '—' }}</p>
            <p class="text-xs text-muted-foreground">{{ fmt(i.issueDate) }} · {{ t('student.finance.due') }}: {{ fmt(i.dueDate) }}</p>
          </div>
          <div class="text-right">
            <p class="text-sm font-mono text-foreground">{{ money(i.grandTotal, i.currency) }}</p>
            <p v-if="i.balance > 0" class="text-xs text-red-600">{{ t('student.finance.balance') }}: {{ money(i.balance, i.currency) }}</p>
          </div>
          <StatusBadge entity="invoice" :status="i.status" />
        </li>
      </ul>
    </StudentSection>

    <StudentSection v-if="canPayments" :title="t('student.finance.payments')" :count="payments.length" :loading="loading"
      :empty="payments.length === 0" :empty-text="t('student.finance.noPayments')">
      <ul class="divide-y divide-border">
        <li v-for="p in payments" :key="p.id" class="px-5 py-3 flex items-center gap-3 hover:bg-accent/30 cursor-pointer"
          @click="router.push({ name: 'payment-detail', params: { id: p.id } })">
          <div class="flex-1 min-w-0">
            <p class="text-sm text-foreground">{{ fmt(p.paidAt) }}<span v-if="p.paymentMethodName"> · {{ p.paymentMethodName }}</span></p>
            <p v-if="p.invoiceNo" class="text-xs text-muted-foreground">{{ p.invoiceNo }}</p>
          </div>
          <span class="text-sm font-mono text-foreground">{{ money(p.amount, p.currency) }}</span>
          <StatusBadge entity="payment" :status="p.status" />
        </li>
      </ul>
    </StudentSection>

    <StudentSection v-if="canScholarships" :title="t('student.finance.scholarships')" :count="scholarships.length" :loading="loading"
      :empty="scholarships.length === 0" :empty-text="t('student.finance.noScholarships')">
      <ul class="divide-y divide-border">
        <li v-for="s in scholarships" :key="s.id" class="px-5 py-3 flex items-center gap-3">
          <div class="flex-1 min-w-0">
            <p class="text-sm font-medium text-foreground">{{ s.scholarshipTypeName ?? '—' }}</p>
            <p class="text-xs text-muted-foreground">{{ fmt(s.validFrom) }} – {{ fmt(s.validTo) }}</p>
          </div>
          <span class="text-sm font-mono text-foreground">{{ s.percentage !== null && s.percentage !== undefined ? `%${s.percentage}` : money(s.amount) }}</span>
        </li>
      </ul>
    </StudentSection>
  </div>
</template>
