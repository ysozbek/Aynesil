<template>
  <div>
    <PageHeader :title="t('portal.dashboard.title')" :description="t('portal.dashboard.subtitle')" />

    <div v-if="store.loading && !store.myStudents.length" class="grid grid-cols-2 md:grid-cols-4 gap-4">
      <div v-for="i in 4" :key="i" class="h-24 rounded-xl bg-accent animate-pulse" />
    </div>

    <div v-else-if="!store.myStudents.length" class="rounded-xl border border-border bg-card shadow-sm py-12 text-center">
      <h2 class="text-base font-semibold text-foreground">{{ t('portal.dashboard.noChildren') }}</h2>
      <p class="text-sm text-muted-foreground mt-1">{{ t('portal.dashboard.noChildrenDesc') }}</p>
    </div>

    <template v-else>
      <div v-if="store.myStudents.length > 1" class="mb-6 flex flex-wrap gap-2">
        <button
          v-for="s in store.myStudents"
          :key="s.studentId"
          :class="['px-4 py-2 rounded-lg text-sm font-medium border transition-colors',
                   selectedStudentId === s.studentId
                     ? 'bg-primary text-primary-foreground border-primary'
                     : 'border-border hover:bg-accent']"
          @click="selectStudent(s.studentId)"
        >
          {{ s.fullName }}
        </button>
      </div>

      <template v-if="selectedStudentId && store.dashboard">
        <div class="grid grid-cols-2 md:grid-cols-4 gap-4 mb-6">
          <div class="rounded-xl border border-border bg-card shadow-sm p-5">
            <p class="text-2xl font-bold text-primary">{{ store.dashboard.upcomingSessions ?? 0 }}</p>
            <p class="text-xs text-muted-foreground mt-1">{{ t('portal.dashboard.upcomingSessions') }}</p>
          </div>
          <div class="rounded-xl border border-border bg-card shadow-sm p-5">
            <p class="text-2xl font-bold text-amber-600">{{ store.dashboard.unreadNotifications }}</p>
            <p class="text-xs text-muted-foreground mt-1">{{ t('portal.dashboard.unreadNotifications') }}</p>
          </div>
          <div class="rounded-xl border border-border bg-card shadow-sm p-5">
            <p class="text-2xl font-bold text-green-600">{{ store.dashboard.packageBalance ?? 0 }}</p>
            <p class="text-xs text-muted-foreground mt-1">{{ t('portal.dashboard.packageBalance') }}</p>
          </div>
          <div class="rounded-xl border border-border bg-card shadow-sm p-5">
            <p class="text-2xl font-bold text-blue-600">{{ store.dashboard.activeGoals ?? 0 }}</p>
            <p class="text-xs text-muted-foreground mt-1">{{ t('portal.dashboard.activeGoals') }}</p>
          </div>
        </div>

        <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4">
          <router-link
            v-for="link in quickLinks"
            :key="link.route"
            :to="link.params ? { name: link.route, params: link.params } : { name: link.route }"
            class="rounded-xl border border-border bg-card shadow-sm p-5 hover:border-primary/40 hover:shadow-md transition-all"
          >
            <h3 class="text-sm font-semibold text-foreground">{{ link.title }}</h3>
            <p class="text-xs text-muted-foreground mt-1">{{ link.desc }}</p>
          </router-link>
        </div>
      </template>
    </template>
  </div>
</template>

<script setup lang="ts">
import { computed, ref, onMounted } from 'vue'
import { useI18n } from 'vue-i18n'
import PageHeader from '@/components/shared/PageHeader.vue'
import { useParentPortalStore } from '@/stores/parentPortal.store'

const store = useParentPortalStore()
const { t } = useI18n()
const selectedStudentId = ref<string | null>(null)

/** Hızlı bağlantılar; veliye bu çocuk için kapalı olan bölümler gösterilmez. */
const quickLinks = computed(() => {
  const s = store.myStudents.find((x) => x.studentId === selectedStudentId.value)
  if (!s) return []
  const params = { studentId: s.studentId }
  return [
    { show: s.canViewSessions, route: 'portal-sessions', params, title: t('portal.nav.sessions'), desc: t('portal.dashboard.sessionDesc') },
    { show: s.canViewPlan, route: 'portal-goals', params, title: t('portal.nav.goals'), desc: t('portal.dashboard.goalsDesc') },
    { show: s.canViewFinance, route: 'portal-packages', params, title: t('portal.nav.packages'), desc: t('portal.dashboard.packagesDesc') },
    { show: s.canViewReports, route: 'portal-documents', params, title: t('portal.nav.documents'), desc: t('portal.dashboard.documentsDesc') },
    { show: true, route: 'portal-notifications', params: undefined, title: t('portal.nav.notifications'), desc: t('portal.dashboard.notificationsDesc') },
  ].filter((l) => l.show)
})

async function selectStudent(id: string) {
  selectedStudentId.value = id
  await store.fetchDashboard(id)
}

onMounted(async () => {
  await store.fetchMyStudents()
  if (store.myStudents.length > 0) {
    await selectStudent(store.myStudents[0].studentId)
  }
})
</script>
