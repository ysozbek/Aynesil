// Referans etiketi denetimi: tüm GET uçlarını (scripts/smoke-api/endpoints.json) çağırır ve yanıtlarda
//   - *Label / *Name alanında ref_value KODU (ör. statusLabel = "active") → HATA (backend etiketlemeli: RefLabelLoader)
//   - *Code alanında ref_value kodu → BİLGİ (ön yüz useRefLabels ile çevirmeli)
// Yalnızca okur; veri yazmaz. Kullanım: run.sh (bu klasörde).
import fs from 'node:fs'

const [, , epFile, codesFile, base, user, pass] = process.argv
const eps = JSON.parse(fs.readFileSync(epFile, 'utf8')).filter((e) => e.verb === 'get')
const codes = new Map() // kod → ref türleri
for (const line of fs.readFileSync(codesFile, 'utf8').trim().split('\n')) {
  const [t, c] = line.split('|')
  if (!codes.has(c)) codes.set(c, new Set())
  codes.get(c).add(t)
}

const login = await (await fetch(`${base}/auth/login`, {
  method: 'POST', headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify({ username: user, password: pass }),
})).json()
if (!login?.data?.accessToken) { console.error('Giriş başarısız:', login?.message); process.exit(2) }
const H = { Authorization: `Bearer ${login.data.accessToken}` }
const get = async (u) => { try { const r = await fetch(base + u, { headers: H }); return r.ok ? (await r.json()).data : null } catch { return null } }
const firstId = (d) => (Array.isArray(d) ? d : d?.items)?.[0]?.id ?? null

// Yol parametresi: önce aynı önekteki liste, sonra bilinen varlık listesi.
const KNOWN = {
  studentId: '/students', educatorId: '/educators', guardianId: '/guardians', leadId: '/leads', campusId: '/campuses',
  userId: '/users', campId: '/camps', meetingId: '/meetings', sessionId: '/sessions', programId: '/programs',
  roomId: '/rooms', cameraId: '/cameras', institutionId: '/consultancy/institutions', planId: '/education-plans',
  visitId: '/consultancy/visits', surveyId: '/surveys',
}
const cache = {}
async function resolve(path, name) {
  const prefix = path.slice(0, path.indexOf('{{')).replace(/[?&][^/?&]*=$/, '').replace(/\/$/, '')
  for (const cand of [prefix, KNOWN[name]].filter(Boolean)) {
    if (!(cand in cache)) cache[cand] = firstId(await get(`${cand}?pageSize=5`))
    if (cache[cand]) return cache[cand]
  }
  return null
}

const errors = [], codeFields = new Map()
let called = 0, skipped = 0
function walk(o, ep, path = '') {
  if (Array.isArray(o)) { o.slice(0, 20).forEach((x) => walk(x, ep, `${path}[]`)); return }
  if (!o || typeof o !== 'object') return
  for (const [k, v] of Object.entries(o)) {
    if (typeof v === 'string' && codes.has(v) && /^[a-z][a-z0-9_]*$/.test(v)) {
      const types = [...codes.get(v)].join(',')
      if (/(label|name)$/i.test(k)) errors.push(`${ep}  ${`${path}.${k}`.replace(/^\./, '')} = "${v}" [${types}]`)
      else if (/code$/i.test(k)) { const s = codeFields.get(k) ?? new Set(); codes.get(v).forEach((t) => s.add(t)); codeFields.set(k, s) }
    }
    if (v && typeof v === 'object') walk(v, ep, `${path}.${k}`)
  }
}

const today = new Date().toISOString().slice(0, 10)
for (const ep of eps) {
  let u = ep.path.replace('{{QS}}', ep.hasQs ? '?pageSize=20' : '').replace(/\{\{today(?:-\d+)?\}\}/g, today)
  let ok = true
  for (const m of [...u.matchAll(/\{\{(\w+)\}\}/g)]) {
    const id = await resolve(u, m[1])
    if (!id) { ok = false; break }
    u = u.replace(m[0], id)
  }
  if (!ok) { skipped++; continue }
  const d = await get(u); called++
  if (d) walk(d, ep.path.replace('{{QS}}', ''))
}

console.log(`Çağrılan uç: ${called} · atlanan (örnek kayıt yok): ${skipped}`)
console.log('\nBilgi — ref kodu taşıyan *Code alanları (ön yüzde useRefLabels ile çevrilmeli):')
for (const [k, s] of [...codeFields].sort()) console.log(`  ${k}: ${[...s].join(', ')}`)
if (errors.length) {
  console.log(`\nHATA — *Label/*Name alanında ref kodu (${errors.length}):`)
  for (const e of errors) console.log(`  ${e}`)
  process.exit(1)
}
console.log('\n✓ *Label/*Name alanlarında ref kodu yok.')
