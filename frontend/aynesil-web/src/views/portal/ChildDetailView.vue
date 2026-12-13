<template>
  <div>
    <PageHeader :title="t('portal.children.title')">
      <button class="px-4 py-2 text-sm rounded-lg border border-border hover:bg-accent" @click="router.back()">
        {{ t('common.back') }}
      </button>
    </PageHeader>

    <div v-if="store.loading && !store.currentStudent" class="h-28 rounded-xl bg-accent animate-pulse" />

    <div v-else-if="accessDenied" class="rounded-xl border border-border bg-card shadow-sm py-12 text-center">
      <h2 class="text-base font-semibold text-foreground">{{ t('errors.forbidden') }}</h2>
      <p class="text-sm text-muted-foreground mt-1">{{ t('portal.errors.noAccess') }}</p>
    </div>

    <template v-else-if="store.currentStudent">
      <div class="rounded-xl border border-border bg-card shadow-sm p-5 mb-6 flex flex-wrap items-center gap-5">
        <div class="w-16 h-16 rounded-full bg-primary/10 text-primary flex items-center justify-center text-xl font-bold shrink-0">
          {{ initials(store.currentStudent.fullName) }}
        </div>
        <div class="min-w-0">
          <p class="text-lg font-semibold text-foreground">{{ store.currentStudent.fullName }}</p>
          <p v-if="store.currentStudent.birthDate" class="text-sm text-muted-foreground">
            {{ t('student.birthDate') }}: {{ formatDate(store.currentStudent.birthDate) }}
          </p>
          <p v-if="store.currentStudent.primaryCampusName" class="text-sm text-muted-foreground">
            {{ store.currentStudent.primaryCampusName }}
          </p>
        </div>

        <div v-if="store.dashboard" class="ml-auto hidden md:flex gap-8 text-center">
          <div>
            <p class="text-2xl font-bold text-primary">{{ store.dashboard.upcomingSessions ?? 0 }}</p>
            <p class="text-xs text-muted-foreground">{{ t('portal.dashboard.upcomingSessions') }}</p>
          </div>
          <div>
            <p class="text-2xl font-bold text-green-600">{{ store.dashboard.packageBalance ?? 0 }}</p>
            <p class="text-xs text-muted-foreground">{{ t('portal.dashboard.packageBalance') }}</p>
          </div>
          <div>
            <p class="text-2xl font-bold text-blue-600">{{ store.dashboard.activeGoals ?? 0 }}</p>
            <p class="text-xs text-muted-foreground">{{ t('portal.dashboard.activeGoals') }}</p>
          </div>
        </div>
      </div>

      <div class="mb-4 border-b border-border">
        <nav class="-mb-px flex gap-6 overflow-x-auto">
          <button
            v-for="tab in availableTabs"
            :key="tab.key"
            :class="['pb-3 text-sm font-medium border-b-2 whitespace-nowrap transition-colors',
                     activeTab === tab.key ? 'border-primary text-primary' : 'border-transparent text-muted-foreground hover:text-foreground']"
            @click="activeTab = tab.key"
          >
            {{ tab.label }}
          </button>
        </nav>
      </div>

      <ChildSessionsTab v-if="activeTab === 'sessions'" :key="studentId" :student-id="studentId" />
      <ChildGoalsTab v-else-if="activeTab === 'goals'" :key="studentId" :student-id="studentId" />
      <ChildBepTab v-else-if="activeTab === 'bep'" :key="studentId" :student-id="studentId" />
      <ChildPackagesTab v-else-if="activeTab === 'packages'" :key="studentId" :student-id="studentId" />
      <ChildDocumentsTab v-else-if="activeTab === 'documents'" :key="studentId" :student-id="studentId" />
      <ChildMeetingsTab v-else-if="activeTab === 'meetings'" :key="studentId" :student-id="studentId" />
    </template>
  </div>
</template>

<script setup lang="ts">
import { ref, computed, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import PageHeader from '@/components/shared/PageHeader.vue'
import { useParentPortalStore } from '@/stores/parentPortal.store'
import { useI18n } from 'vue-i18n'
import ChildSessionsTab from './tabs/ChildSessionsTab.vue'
import ChildGoalsTab from './tabs/ChildGoalsTab.vue'
import ChildBepTab from './tabs/ChildBepTab.vue'
import ChildPackagesTab from './tabs/ChildPackagesTab.vue'
import ChildDocumentsTab from './tabs/ChildDocumentsTab.vue'
import ChildMeetingsTab from './tabs/ChildMeetingsTab.vue'

const route = useRoute()
const router = useRouter()
const { t } = useI18n()
const store = useParentPortalStore()

const studentId = computed(() => route.params.studentId as string)
const activeTab = ref('sessions')
const accessDenied = ref(false)
const ROUTE_TABS: Record<string, string> = {
  'portal-sessions': 'sessions',
  'portal-goals': 'goals',
  'portal-packages': 'packages',
  'portal-documents': 'documents',
}

const availableTabs = computed(() => {
  const student = store.currentStudent
  if (!student) return []
  const tabs = []
  if (student.canViewSessions) tabs.push({ key: 'sessions', label: t('portal.nav.sessions') })
  if (student.canViewPlan) tabs.push({ key: 'bep', label: t('portal.nav.bep') })
  if (student.canViewPlan) tabs.push({ key: 'goals', label: t('portal.nav.goals') })
  if (student.canViewFinance) tabs.push({ key: 'packages', label: t('portal.nav.packages') })
  if (student.canViewReports) tabs.push({ key: 'documents', label: t('portal.nav.documents') })
  tabs.push({ key: 'meetings', label: t('portal.nav.meetings') })
  return tabs
})

/** portal-goals / portal-packages … rotaları ilgili sekmeyi açar (bileşen rotalar arasında yeniden kullanılır). */
function selectTabForRoute() {
  const wanted = ROUTE_TABS[String(route.name)]
  const keys = availableTabs.value.map((x) => x.key)
  if (wanted && keys.includes(wanted)) activeTab.value = wanted
  else if (!keys.includes(activeTab.value) && keys.length) activeTab.value = keys[0]
}
watch(() => route.name, selectTabForRoute)

function initials(name: string): string {
  return name.split(' ').map(w => w[0]).join('').toUpperCase().slice(0, 2)
}

function formatDate(d: string): string {
  return new Date(d).toLocaleDateString('tr-TR')
}

/** Çocuk değişince (aynı bileşen yeniden kullanılır) başlık ve sekmeler yeniden yüklenir; sekmeler :key ile yeniden kurulur. */
async function load(id: string) {
  accessDenied.value = false
  try {
    await store.fetchStudent(id)
    await store.fetchDashboard(id)
    if (id !== studentId.value) return
    selectTabForRoute()
  } catch (e: unknown) {
    if (id !== studentId.value) return
    const err = e as { response?: { status: number } }
    if (err?.response?.status === 403 || err?.response?.status === 404) {
      accessDenied.value = true
    }
  }
}
watch(studentId, (id) => { if (id) load(id) }, { immediate: true })
</script>
