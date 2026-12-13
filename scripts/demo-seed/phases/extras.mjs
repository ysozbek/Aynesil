// Bildirim şablonları/tetikleyiciler (API) + örnek bildirim kutusu (SQL) + anketler ve yanıtlar (API, veli portalı kullanıcısıyla).
import { step, info, idOf, count, sqlStep, q, Client, fx, dayStr, at } from '../lib.mjs'

export async function setupExtras(ctx) {
  const { c, code, t, ids } = ctx
  const pk = code.slice(-1).toLowerCase()
  // ── bildirim şablonları + tetikleyiciler ──
  // new_tenant.py her kuruma varsayılan 'seans_hatirlatma' şablonunu açar; demo şablonları kendi kodlarıyla kontrol edilir.
  const templates = await c.get('/notification-templates?page=1&pageSize=100')
  const templateCodes = (Array.isArray(templates) ? templates : templates?.items ?? []).map(x => x.code)
  if (!templateCodes.includes(`seans_hatirlatma_${pk}`)) {
    const mk = (tc, typeCode, cat, subject, body) => step(`bildirim şablonu ${tc}`, async () => c.post('/notification-templates', { code: `${tc}_${pk}`, categoryId: await ctx.ref('notification_category', cat), typeId: await ctx.ref('notification_type', typeCode), translations: [{ locale: 'tr', subject, body }] }))
    const a = await mk('seans_hatirlatma', 'session_reminder', 'sessions', 'Yarınki seansınızı hatırlatırız', '{{studentName}} için seans {{startsAt}} tarihinde. (Demo)')
    await mk('paket_bitiyor', 'package_expiring', 'finance', 'Paketinizin süresi doluyor', '{{studentName}} paketi {{expiresOn}} tarihinde sona eriyor. (Demo)')
    await mk('toplanti_hatirlatma', 'meeting_reminder', 'meetings', 'Toplantı hatırlatması', '{{title}} toplantısı yaklaşıyor. (Demo)')
    if (a?.id) await step('bildirim tetikleyici', async () => c.put('/notification-triggers', { triggerCode: 'session_reminder', templateId: a.id, offsetMinutes: -1440, isActive: true, channelIds: [await ctx.ref('notification_channel', 'in_app'), await ctx.ref('notification_channel', 'email')] }))
  } else info('bildirim şablonları zaten var — atlandı')
  // ── örnek bildirim kutusu: API yalnızca dahili olarak üretir → SQL ──
  if (sql0(`select count(*) from core.notification n join core.corporation c on c.id=n.corporation_id where c.code=${q(code)}`) === '0') {
    const rows = [[ids.users.coordinator, 'Yeni aday kaydı', 'Web sitesinden yeni bir ön başvuru geldi.', 'sent'], [ids.users.coordinator, 'Gecikmiş takip görevi', '"Dil terapisi seans planını güncelle" görevi gecikti.', 'sent'],
      [ids.users.admin, 'Paket süresi doluyor', 'Bir öğrenci paketi 30 gün içinde sona erecek.', 'sent'], [ids.users.educator, 'Seans hatırlatması', 'Yarın 3 seansınız var.', 'sent'],
      [ids.users.guardian1, 'Seans notu eklendi', 'Çocuğunuzun son seansına bir not eklendi.', 'sent'], [ids.users.guardian1, 'Yeni BEP yayınlandı', 'Bireysel eğitim planı paylaşıldı.', 'read'],
      [ids.users.guardian2, 'Seans hatırlatması', 'Yarınki seansınızı hatırlatırız.', 'sent']]
    for (const [uid, subj, body, status] of rows) if (uid) sqlStep('core.notification (örnek bildirim kutusu; API bildirimi yalnızca sistem olayıyla üretir)',
      `insert into core.notification(corporation_id, recipient_user_id, subject, body, status, read_at) select id, ${q(uid)}, ${q(subj)}, ${q(body)}, ${q(status)}, ${status === 'read' ? 'now()' : 'null'} from core.corporation where code=${q(code)}`)
  }
  // ── anketler ──
  if ((await count(c, '/surveys')) === 0) {
    const sv = await step('anket', async () => c.post('/surveys', { title: 'Veli Memnuniyet Anketi (Demo)', target: 'guardian', typeId: await ctx.ref('survey_type', 'satisfaction_survey'), description: 'Dönem sonu memnuniyet ölçümü.',
      questions: [{ questionText: 'Genel memnuniyetiniz nedir?', questionType: 'rating', isRequired: true, sortOrder: 1, answerOptions: [] },
                  { questionText: 'Eğitmenle iletişimden memnun musunuz?', questionType: 'multiple_choice', isRequired: true, sortOrder: 2, answerOptions: [{ optionText: 'Evet', optionValue: 'yes', sortOrder: 1 }, { optionText: 'Kısmen', optionValue: 'partial', sortOrder: 2 }, { optionText: 'Hayır', optionValue: 'no', sortOrder: 3 }] },
                  { questionText: 'Önerileriniz', questionType: 'text', isRequired: false, sortOrder: 3, answerOptions: [] }] }))
    await step('anket 2', async () => c.post('/surveys', { title: 'Seans Geri Bildirimi (Demo)', target: 'guardian', typeId: await ctx.ref('survey_type', 'session_feedback'), description: null, questions: [{ questionText: 'Seans süresi yeterli miydi?', questionType: 'multiple_choice', isRequired: true, sortOrder: 1, answerOptions: [{ optionText: 'Evet', optionValue: 'yes', sortOrder: 1 }, { optionText: 'Hayır', optionValue: 'no', sortOrder: 2 }] }] }))
    // yanıtlar: veli portalı kullanıcılarıyla. Bekleyen anketleri velinin kendi ucundan (/surveys/pending) alır;
    // veli1 iki çocuğu için, veli2 tek çocuğu için yanıtlar. "Seans Geri Bildirimi" anketi bilerek bekleyen kalır
    // (portalda "Anketler" sayfası dolu açılır). Sonuçlar sayfası için puanlar/seçimler farklı.
    const answerAs = async (key, gk, ratings) => {
      const g = ids.portal?.[gk]
      if (!sv?.id || !g) return
      const gc = new Client(key); await gc.login(`${fx.users[gk].local}@${t.domain}`, fx.password)
      const pending = (await gc.get('/surveys/pending')).find((p) => p.surveyId === sv.id)
      if (!pending) return
      for (const [i, studentId] of g.studentIds.entries()) await step(`anket yanıtı ${gk} #${i + 1}`, async () => gc.post('/surveys/responses', { surveyId: sv.id, guardianId: null, studentId, sessionId: null,
        answers: pending.questions.map((q) => q.questionType === 'rating' ? { questionId: q.id, answerText: null, answerOptionId: null, numericValue: ratings[i] ?? 4 }
          : q.questionType === 'multiple_choice' ? { questionId: q.id, answerText: null, answerOptionId: q.answerOptions[(i + (gk === 'guardian2' ? 1 : 0)) % q.answerOptions.length].id, numericValue: null }
          : { questionId: q.id, answerText: gk === 'guardian1' && i === 0 ? 'Çok memnunuz, teşekkürler. (demo)' : null, answerOptionId: null, numericValue: null }) }))
    }
    await answerAs('veli1', 'guardian1', [5, 4])
    await answerAs('veli2', 'guardian2', [3])
    // veli geri bildirimi: çocuğunun tamamlanmış seansı varsa o seansı puanlar (puan seansın eğitmenine yazılır → KPI veli memnuniyeti);
    // yoksa genel yorum. Çocuğuyla ilgisiz eğitmen/seans için geri bildirim reddedilir (Rule.GuardianNoActiveAccess).
    const feedbackAs = async (key, gk, rating, comment) => {
      const g = ids.portal?.[gk]
      if (!g) return
      const gc = new Client(key); await gc.login(`${fx.users[gk].local}@${t.domain}`, fx.password)
      let sessionId = null
      for (const studentId of g.studentIds) {
        const list = await gc.get(`/portal/students/${studentId}/sessions?page=1&pageSize=50`).catch(() => [])
        sessionId = (list ?? []).find((x) => x.status === 'completed')?.id ?? null
        if (sessionId) break
      }
      await step(`veli geri bildirimi ${gk}`, async () => gc.post('/surveys/parent-feedback', { guardianId: null, educatorId: null, sessionId, rating, comment }))
    }
    await feedbackAs('veli1', 'guardian1', 5, 'Eğitmenimiz çok ilgili, teşekkür ederiz. (demo)')
    await feedbackAs('veli2', 'guardian2', 4, 'Seanslar verimli geçiyor. (demo)')
  } else info('anketler zaten var — atlandı')
  info('bildirim şablonu/tetikleyici, 7 örnek bildirim, 2 anket (biri velide bekliyor), 3 yanıt ve 2 veli geri bildirimi')
  await newFlowExamples(ctx)
}

// ── Ekransız uç noktaları kapatan akışlardan birer örnek (her biri kendi idempotency kontrolüyle) ──
async function newFlowExamples(ctx) {
  const { c, code, t, ids } = ctx
  const pk = code.slice(-1).toLowerCase()

  // Şablon yeni sürümü: KVKK şablonu v1 → v2 (v1 arşivlenir)
  await step('şablon yeni sürüm', async () => {
    const tpl = (await c.list('/legal/contract-templates?isCurrent=true')).find((x) => x.code === `kvkk_${pk}`)
    if (!tpl) return
    const versions = await c.get(`/legal/contract-templates/${tpl.code}/versions`)
    if (versions.length > 1) return
    await c.post(`/legal/contract-templates/${tpl.id}/new-version`, { effectiveFrom: '2026-09-01',
      translations: [{ locale: 'tr', title: 'KVKK Aydınlatma Metni (Demo) — güncel', body: 'Kişisel verileriniz yalnızca hizmet sunumu amacıyla işlenir; saklama süresi güncellendi. (Demo metin, v2)' }] })
  })

  // Telafi: onaylı talebe seans ata → tamamla (öğrencinin ileri tarihli planlı seansı)
  await step('telafi seans atama/tamamlama', async () => {
    const done = await c.get('/scheduling/makeup-requests?status=completed&page=1&pageSize=1')
    if ((done.totalCount ?? done.items?.length ?? 0) > 0) return
    const approved = (await c.get('/scheduling/makeup-requests?status=approved&page=1&pageSize=20')).items ?? []
    for (const req of approved) {
      const cal = await c.get(`/scheduling/calendar/student/${req.studentId}?from=${encodeURIComponent(new Date().toISOString())}&to=${encodeURIComponent(new Date(Date.now() + 60 * 864e5).toISOString())}`)
      // Demo günü seansları (sessions.mjs) senaryoda canlı kullanılır; telafiye bağlanmaz.
      const target = cal.find((s) => s.status === 'scheduled' && s.id !== req.missedSessionId && !(s.title ?? '').startsWith('Demo günü seansı'))
      if (!target) continue
      const full = await c.get(`/scheduling/makeup-requests/${req.id}`)
      const assigned = await c.post(`/scheduling/makeup-requests/${req.id}/assign-session`, { makeupSessionId: target.id, rowVersion: full.rowVersion })
      await c.post(`/scheduling/makeup-requests/${req.id}/complete`, { rowVersion: assigned.rowVersion })
      return
    }
  })

  // İade: ikinci bir talep başarısız işaretlenir (ilki finance fazında işleme alınır)
  await step('iade başarısız işaretleme', async () => {
    const refunds = (await c.get('/payments/refunds?page=1&pageSize=50')).items ?? []
    if (refunds.some((r) => r.status === 'failed')) return
    const pays = (await c.get('/payments/transactions?status=captured&page=1&pageSize=5')).items ?? []
    const pay = pays.find((p) => !refunds.some((r) => r.paymentId === p.id)) ?? pays[0]
    if (!pay) return
    const r = await c.post('/payments/refunds', { paymentId: pay.id, amount: 100, reason: 'Demo: banka iadeyi reddetti' })
    await c.post(`/payments/refunds/${r.id}/fail`, {})
  })

  // KPI: kuruma özel tanım
  await step('KPI tanımı', async () => {
    const code2 = 'demo.veli_geri_bildirim_orani'
    const defs = await c.list('/performance-kpi/definitions')
    if (defs.some((d) => d.code === code2)) return
    await c.post('/performance-kpi/definitions', { code: code2, name: 'Veli geri bildirim oranı (demo)', unit: '%', spec: '{"source":"parent_feedback"}' })
  })

  // Takvim kayıtları: resmi tatil (kurum geneli) + etkinlik. Tatil, tekrar eden plandan seans üretiminde atlanır.
  await step('takvim kaydı (resmi tatil / etkinlik)', async () => {
    const from = new Date(Date.now() - 30 * 864e5).toISOString()
    const to = new Date(Date.now() + 400 * 864e5).toISOString()
    const existing = await c.get(`/scheduling/calendar-entries?from=${encodeURIComponent(from)}&to=${encodeURIComponent(to)}`)
    if (!existing.some((e) => e.title === 'Yılbaşı (resmi tatil)'))
      await c.post('/scheduling/calendar-entries', { title: 'Yılbaşı (resmi tatil)', entryType: 'holiday', startsAt: '2026-12-31T21:00:00Z', endsAt: '2027-01-01T21:00:00Z', isAllDay: true })
    // Demo tekrar eden planı Çarşamba günleri çalışır (16 Kas 2026 – 14 Oca 2027); 30 Aralık Çarşamba → seans üretiminde atlanır.
    if (!existing.some((e) => e.title === 'Yıl sonu bakım günü (kurum kapalı)'))
      await c.post('/scheduling/calendar-entries', { title: 'Yıl sonu bakım günü (kurum kapalı)', entryType: 'closure', startsAt: '2026-12-29T21:00:00Z', endsAt: '2026-12-30T21:00:00Z', isAllDay: true })
    if (!existing.some((e) => e.title === 'Veli buluşması (demo)'))
      await c.post('/scheduling/calendar-entries', { title: 'Veli buluşması (demo)', entryType: 'event', startsAt: at(9, 18), endsAt: at(9, 20), isAllDay: false })
  })

  // Veli portalı BEP özeti: veli1'in ilk çocuğu için onaylı ve veliye açık bir plan (diğer demo planları başka öğrencilerde)
  await step('portal BEP örneği (onaylı + veliye açık)', async () => {
    const p1 = ids.portal?.guardian1
    const studentId = p1?.studentIds?.[0]
    if (!studentId) return
    const plans = (await c.get(`/education-plans?studentId=${studentId}&page=1&pageSize=50`)).items ?? []
    if (plans.some((p) => p.guardianVisible && ['approved', 'active'].includes(p.status))) return
    const stu = ids.students.find((x) => x.id === studentId)
    const plan = await c.post('/education-plans', { studentId, title: `${stu?.name ?? 'Öğrenci'} — Güz BEP (veliye açık)`, academicPeriodId: null, campusId: stu?.campusId ?? null,
      preparedBy: ids.educators[0].id, effectiveFrom: '2026-09-14', effectiveTo: '2027-01-22' })
    await c.post(`/education-plans/${plan.id}/submit`, {})
    const cc = new Client(`${code}-koordinator`)
    await cc.login(`${fx.users.coordinator.local}@${t.domain}`, fx.password)
    await cc.post(`/education-plans/${plan.id}/approve`, { approverId: ids.staffEducators?.coordinator ?? null, comment: 'Demo: veliye açık plan.' })
    await c.patch(`/education-plans/${plan.id}/guardian-visibility`, { visible: true })
  })

  // Eğitmen hiyerarşisi: biri sürüyor, biri sona ermiş (geçmiş görünür kalır)
  await step('eğitmen hiyerarşisi', async () => {
    const es = ids.educators ?? []
    if (es.length < 3) return
    const d = await c.get(`/educators/${es[1].id}`)
    if ((d.supervisors ?? []).length > 0) return
    const rel = await ctx.ref('educator_relationship', 'supervises')
    await c.post(`/educators/${es[1].id}/hierarchy`, { supervisorId: es[0].id, relationshipId: rel, campusId: null, activeFrom: dayStr(-90) })
    const old = await c.post(`/educators/${es[2].id}/hierarchy`, { supervisorId: es[0].id, relationshipId: rel, campusId: null, activeFrom: dayStr(-120) })
    await c.patch(`/educators/${es[2].id}/hierarchy/${old.id}/end`, { endDate: dayStr(-30) })
  })

  // Bakım ekibi: ilk 3 öğrencide ekip kurulu (egitmen@… birincil terapist → "Benim öğrencilerim" dolu); diğerlerinde boş
  // (öğrenci panosu "seanslardan" türetilen eğitmenleri + "Ekibe ekle" kısayolunu gösterir). Erişim kısıtı (ABAC) demoda KAPALI.
  await step('bakım ekibi', async () => {
    const es = ids.educators ?? []
    const stu = ids.students ?? []
    if (es.length < 4 || stu.length < 3) return
    const plan = [[0, 0, 'primary_therapist', true], [1, 0, 'primary_therapist', true], [2, 0, 'primary_therapist', true],
      [0, 1, 'secondary_therapist', false], [0, 3, 'psychologist', false]]
    for (const [si, ei, role, isPrimary] of plan) {
      const existing = await c.get(`/students/${stu[si].id}/care-team?activeOnly=true`)
      if (existing.some((m) => m.educatorId === es[ei].id)) continue
      await c.post(`/students/${stu[si].id}/care-team`, { educatorId: es[ei].id, roleId: await ctx.ref('care_team_role', role), isPrimary, activeFrom: dayStr(-30) })
    }
  })

  // Taslak faturaya indirim (kalemi olan bir taslak; ikinci çalıştırmada zaten indirimli olduğu için atlanır)
  await step('taslak faturaya indirim', async () => {
    const drafts = (await c.get('/payments/invoices?status=draft&page=1&pageSize=20')).items ?? []
    for (const d of drafts) {
      const inv = await c.get(`/payments/invoices/${d.id}`)
      if ((inv.discounts ?? []).length > 0) return // zaten var
    }
    for (const d of drafts) {
      const inv = await c.get(`/payments/invoices/${d.id}`)
      if ((inv.lines ?? []).length === 0 || inv.subtotal <= 0) continue
      await c.post('/payments/discounts', { invoiceId: inv.id, isPercentage: true, value: 10, reason: 'Kardeş indirimi (demo)' })
      return
    }
  })

  // Tekrar eden plan: tek tarih istisnası (henüz seansı üretilmemiş tarih → sonraki üretimde atlanır)
  await step('tekrar eden plan istisnası', async () => {
    const plans = (await c.get('/scheduling/recurring-schedules?isActive=true&page=1&pageSize=5')).items ?? []
    if (!plans.length) return
    try {
      await c.post(`/scheduling/recurring-schedules/${plans[0].id}/exceptions`, { exceptionDate: dayStr(21), action: 'skip', newStartAt: null, reason: 'Demo: eğitmen yıllık izinde' })
    } catch (e) { if (e.status !== 422 && e.status !== 409 && e.status !== 400) throw e } // aynı tarih için zaten var
  })

  // İlk giriş örneği: ilkgiris@… kullanıcısı must_change_password=true ile açık bırakılır (seed.mjs temizlemez).
  info(`ilk giriş örneği: ${fx.users.firstLogin.local}@${t.domain} (must_change_password açık; diğer demo kullanıcılarında kapalı)`)
}
function sql0(q) { return sqlRun(q) }
import { sql as sqlRun } from '../lib.mjs'
