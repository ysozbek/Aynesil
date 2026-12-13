<template>
  <div>
    <PageHeader :title="t('portal.children.title')" :description="t('portal.children.subtitle')" />

    <div v-if="store.loading" class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
      <div v-for="i in 3" :key="i" class="h-36 rounded-xl bg-accent animate-pulse" />
    </div>

    <div v-else-if="!store.myStudents.length" class="rounded-xl border border-border bg-card shadow-sm py-12 text-center">
      <h2 class="text-base font-semibold text-foreground">{{ t('portal.children.noChildren') }}</h2>
      <p class="text-sm text-muted-foreground mt-1">{{ t('portal.children.noChildrenDesc') }}</p>
    </div>

    <div v-else class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
      <div
        v-for="student in store.myStudents"
        :key="student.studentId"
        class="rounded-xl border border-border bg-card shadow-sm p-5 cursor-pointer hover:border-primary/40 hover:shadow-md transition-all"
        @click="router.push({ name: 'portal-child-detail', params: { studentId: student.studentId } })"
      >
        <div class="flex items-center gap-4">
          <div class="w-12 h-12 rounded-full bg-primary/10 text-primary flex items-center justify-center text-base font-bold shrink-0">
            {{ initials(student.fullName) }}
          </div>
          <div class="min-w-0">
            <h3 class="text-sm font-semibold text-foreground truncate">{{ student.fullName }}</h3>
            <p v-if="student.birthDate" class="text-xs text-muted-foreground">{{ formatDate(student.birthDate) }}</p>
            <p v-if="student.primaryCampusName" class="text-xs text-muted-foreground">{{ student.primaryCampusName }}</p>
          </div>
        </div>

        <div class="flex flex-wrap gap-1.5 mt-4">
          <span v-if="student.canViewSessions" :class="chip">{{ t('portal.nav.sessions') }}</span>
          <span v-if="student.canViewPlan" :class="chip">{{ t('portal.nav.goals') }}</span>
          <span v-if="student.canViewFinance" :class="chip">{{ t('portal.nav.packages') }}</span>
          <span v-if="student.canViewReports" :class="chip">{{ t('portal.nav.documents') }}</span>
          <span v-if="student.canViewReports" :class="chip">{{ t('portal.nav.reports') }}</span>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import PageHeader from '@/components/shared/PageHeader.vue'
import { useParentPortalStore } from '@/stores/parentPortal.store'

const store = useParentPortalStore()
const { t } = useI18n()
const router = useRouter()
const chip = 'px-2 py-0.5 rounded-full text-xs font-medium bg-accent text-muted-foreground'

function initials(name: string): string {
  return name.split(' ').map(w => w[0]).join('').toUpperCase().slice(0, 2)
}

function formatDate(d: string): string {
  return new Date(d).toLocaleDateString('tr-TR')
}

onMounted(() => store.fetchMyStudents())
</script>
