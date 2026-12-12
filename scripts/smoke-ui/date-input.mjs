// DateInput (components/shared/DateInput.vue) gerçek Chrome'da: Chrome DevTools Protocol, ek paket yok.
// Senaryolar: yer tutucu · Bugün → saat → dakika (saat kendiliğinden konmaz) · alanı silince takvim sıfırlanır ·
// rakam maskesi · saatsiz tarih kabul edilmez · modal içinde panel modalın üstünde.
// Çalıştırma: scripts/smoke-ui/run.sh (ortam değişkenlerini o verir).
import { spawn } from 'node:child_process'
import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join, dirname } from 'node:path'
import { fileURLToPath } from 'node:url'

const OUT = join(dirname(fileURLToPath(import.meta.url)), 'out')
const BASE = process.env.SMOKE_WEB ?? 'http://localhost:5173'
const USER = process.env.SMOKE_USER ?? 'admin@demo-a.test'
const PASSWORD = process.env.SMOKE_PASSWORD ?? 'DemoSifre!2026'
const CHROME = process.env.CHROME_BIN ?? '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome'
const PORT = 9300 + Math.floor(Math.random() * 500)

mkdirSync(OUT, { recursive: true })
const profile = mkdtempSync(join(tmpdir(), 'aynesil-smoke-ui-'))
// --lang=en-US bilerek: tarayıcı İngilizce olsa da alan Türkiye biçiminde kalmalı.
const chrome = spawn(CHROME, [
  '--headless=new', `--remote-debugging-port=${PORT}`, `--user-data-dir=${profile}`,
  '--window-size=1280,900', '--no-first-run', '--lang=en-US', 'about:blank',
], { stdio: 'ignore' })

const sleep = (ms) => new Promise((r) => setTimeout(r, ms))
const results = []
function check(name, ok, detail = '') {
  results.push({ name, ok })
  console.log(`${ok ? '✓' : '✗'} ${name}${detail ? `  (${detail})` : ''}`)
}

let ws, seq = 0
const pending = new Map()
function send(method, params = {}, sessionId) {
  const msg = { id: ++seq, method, params, ...(sessionId ? { sessionId } : {}) }
  ws.send(JSON.stringify(msg))
  return new Promise((res, rej) => pending.set(msg.id, { res, rej }))
}

async function main() {
  let version
  for (let i = 0; i < 60 && !version; i++) {
    try { version = await (await fetch(`http://127.0.0.1:${PORT}/json/version`)).json() } catch { await sleep(200) }
  }
  if (!version) throw new Error(`Chrome başlamadı (${CHROME})`)
  ws = new WebSocket(version.webSocketDebuggerUrl)
  await new Promise((r) => ws.addEventListener('open', r))
  ws.addEventListener('message', (e) => {
    const m = JSON.parse(e.data)
    if (!m.id || !pending.has(m.id)) return
    const p = pending.get(m.id); pending.delete(m.id)
    m.error ? p.rej(new Error(JSON.stringify(m.error))) : p.res(m.result)
  })
  const { targetId } = await send('Target.createTarget', { url: 'about:blank' })
  const { sessionId: s } = await send('Target.attachToTarget', { targetId, flatten: true })

  const ev = async (expr) => {
    const r = await send('Runtime.evaluate', { expression: expr, awaitPromise: true, returnByValue: true }, s)
    if (r.exceptionDetails) throw new Error(`${r.exceptionDetails.text}: ${expr.slice(0, 120)}`)
    return r.result.value
  }
  const waitFor = async (expr, ms = 8000) => {
    for (let t = 0; t < ms; t += 150) { if (await ev(`!!(${expr})`)) return true; await sleep(150) }
    throw new Error(`beklenen görünmedi: ${expr.slice(0, 120)}`)
  }
  const nav = async (path) => { await send('Page.navigate', { url: BASE + path }, s); await sleep(800) }
  const click = async (sel) => {
    const p = await ev(`(() => { const el = ${sel}; if (!el) return null; el.scrollIntoView({ block: 'center' });
      const r = el.getBoundingClientRect(); return { x: r.x + r.width / 2, y: r.y + r.height / 2 } })()`)
    if (!p) throw new Error(`öğe yok: ${sel.slice(0, 120)}`)
    for (const type of ['mouseMoved', 'mousePressed', 'mouseReleased'])
      await send('Input.dispatchMouseEvent', { type, x: p.x, y: p.y, button: 'left', clickCount: 1 }, s)
    await sleep(250)
  }
  const key = async (k, code, vk) => {
    for (const type of ['keyDown', 'keyUp'])
      await send('Input.dispatchKeyEvent', { type, key: k, code, windowsVirtualKeyCode: vk }, s)
    await sleep(150)
  }
  const type = async (text) => { for (const ch of text) await send('Input.insertText', { text: ch }, s); await sleep(200) }
  const shot = async (name) => {
    const { data } = await send('Page.captureScreenshot', { format: 'png' }, s)
    writeFileSync(join(OUT, `${name}.png`), Buffer.from(data, 'base64'))
  }

  // Panel ve parçaları (DateInput şablonu: data-part="hours|minutes", panel z-[10000]).
  const PANEL = `document.querySelector('.z-\\\\[10000\\\\]')`
  const button = (text, scope = 'document') => `[...${scope}.querySelectorAll('button')].find(b => b.textContent.trim() === ${JSON.stringify(text)})`
  const hourBtn = (h) => `[...document.querySelectorAll('[data-part=hours] button')].find(b => b.textContent.trim() === '${h}')`
  const minuteBtn = (m) => `[...document.querySelectorAll('[data-part=minutes] button')].find(b => b.textContent.trim() === '${m}')`
  const selectedDays = `(${PANEL} ? [...${PANEL}.querySelectorAll('.grid-cols-7 button.bg-primary')].map(b => b.textContent.trim()) : [])`
  const activeTimes = `[...document.querySelectorAll('[data-part] button[data-active=true]')].map(b => b.textContent.trim())`
  const monthLabel = `(${PANEL}?.querySelector('span.capitalize')?.textContent.trim() ?? '')`

  await send('Page.enable', {}, s)

  // ── Giriş ──
  await nav('/login')
  await waitFor(`document.querySelector('input[type=password]')`)
  await ev(`(() => { const set = (el, v) => { el.value = v; el.dispatchEvent(new Event('input', { bubbles: true })) }
    const inputs = [...document.querySelectorAll('input')]
    set(inputs.find(i => i.type !== 'password'), ${JSON.stringify(USER)})
    set(inputs.find(i => i.type === 'password'), ${JSON.stringify(PASSWORD)})
    document.querySelector('button[type=submit]').click(); return true })()`)
  await waitFor(`location.pathname !== '/login'`)
  check('giriş', true, USER)

  // ── Seans formu: tarih-saat alanı ──
  await nav('/scheduling/sessions/new')
  const FIELD = `[...document.querySelectorAll('input')].find(i => i.placeholder === 'Tarih ve saat seçin')`
  await waitFor(FIELD)
  check('yer tutucu "Tarih ve saat seçin"', true)
  const value = () => ev(`${FIELD}.value`)
  const today = await ev(`(() => { const d = new Date(), p = n => String(n).padStart(2, '0'); return p(d.getDate()) + '.' + p(d.getMonth() + 1) + '.' + d.getFullYear() })()`)
  const currentMonth = await ev(`new Date().toLocaleDateString('tr-TR', { month: 'long', year: 'numeric' })`)

  await click(FIELD)
  await waitFor(PANEL)
  check('alana tıklayınca takvim açılır', true)

  await click(button('Bugün'))
  check('Bugün: yalnızca gün, saat kendiliğinden konmaz', (await value()) === today, await value())
  check('Bugün: "Şimdi saati seçin" uyarısı', await ev(`!!${button('Bugün')} && [...document.querySelectorAll('p')].some(p => p.textContent.includes('Şimdi saati seçin') && getComputedStyle(p).visibility === 'visible')`))
  await shot('1-bugun')

  await click(hourBtn('14'))
  check('saat 14 → :00', (await value()) === `${today} 14:00`, await value())
  await click(minuteBtn('30'))
  check('dakika 30', (await value()) === `${today} 14:30`, await value())
  check('dakika seçilince panel kapanır', !(await ev(`!!${PANEL}`)))

  // ── Silince sıfırlanır ──
  await click(FIELD)
  await ev(`(() => { const el = ${FIELD}; el.focus(); el.select(); return true })()`)
  await key('Backspace', 'Backspace', 8)
  check('silince alan boş', (await value()) === '', JSON.stringify(await value()))
  check('silince takvimde seçili gün kalmaz', (await ev(selectedDays)).length === 0, JSON.stringify(await ev(selectedDays)))
  check('silince seçili saat/dakika kalmaz', (await ev(activeTimes)).length === 0, JSON.stringify(await ev(activeTimes)))
  check('silince takvim bu aya döner', (await ev(monthLabel)).toLocaleLowerCase('tr') === currentMonth.toLocaleLowerCase('tr'), await ev(monthLabel))
  await shot('2-silindi')

  // ── Rakam maskesi ──
  await type('21x12/2027 1015')
  check('maske: "21x12/2027 1015" → 21.12.2027 10:15', (await value()) === '21.12.2027 10:15', await value())
  check('yazınca takvimde 21 seçili', JSON.stringify(await ev(selectedDays)) === '["21"]', JSON.stringify(await ev(selectedDays)))
  check('yazınca saat 10 ve dakika 15 seçili', JSON.stringify(await ev(activeTimes)) === '["10","15"]', JSON.stringify(await ev(activeTimes)))
  await shot('3-yazildi')
  await key('Escape', 'Escape', 27)
  check('Escape sonrası değer korunur', (await value()) === '21.12.2027 10:15', await value())

  // ── Saatsiz tarih kabul edilmez ──
  await click(FIELD)
  await ev(`(() => { const el = ${FIELD}; el.focus(); el.select(); return true })()`)
  await key('Backspace', 'Backspace', 8)
  await type('05012028')
  check('yalnızca tarih yazınca gün bekler', (await value()) === '05.01.2028', await value())
  await key('Escape', 'Escape', 27)
  check('saat seçilmeden kapatınca alan boş kalır (silinmişti)', (await value()) === '', JSON.stringify(await value()))

  // ── Modal içinde: panel modalın üstünde ──
  await nav('/crm/leads')
  await waitFor(`document.querySelector('tbody tr')`)
  await ev(`document.querySelector('tbody tr').click()`)
  await waitFor(button('Görüşme Planla'))
  await click(button('Görüşme Planla'))
  const MODAL_FIELD = `[...document.querySelectorAll('.z-\\\\[9999\\\\] input')].find(i => i.placeholder === 'Tarih ve saat seçin')`
  await waitFor(MODAL_FIELD)
  await click(MODAL_FIELD)
  await waitFor(PANEL)
  const onTop = await ev(`(() => { const r = ${PANEL}.getBoundingClientRect(); const el = document.elementFromPoint(r.x + r.width / 2, r.y + 40); return ${PANEL}.contains(el) })()`)
  check('modal içinde takvim modalın üstünde', onTop)
  await shot('4-modal')
}

main()
  .catch((e) => { check(`beklenmeyen hata: ${e.message}`, false) })
  .finally(() => {
    try { ws?.close() } catch { /* kapanırken */ }
    chrome.kill()
    try { rmSync(profile, { recursive: true, force: true }) } catch { /* geçici profil */ }
    const failed = results.filter((r) => !r.ok).length
    console.log(`\n${results.length - failed}/${results.length} başarılı · ekran görüntüleri: ${OUT}`)
    process.exitCode = failed ? 1 : 0
  })
