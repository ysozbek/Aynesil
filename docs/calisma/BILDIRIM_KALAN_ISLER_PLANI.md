# Bildirimler — kalan işler planı

Durum: ertelendi (2026-12-14). Şimdilik gerek görülmedi; bir kurum isterse ele alınır.
Not: süresi geçen paketten kredi zaten düşülmüyor (`SessionCreditConsumer`, `ExpiresOn >= sessionDate`);
`package_expired` eksikliği yalnızca durum etiketinin "aktif" kalmasıdır.

Bağlı olanlar (V68–V73): `session_reminder`, `meeting_reminder`, `session_cancelled`,
`package_expiring`, `assessment_reminder`. Ortak altyapı: `ReminderJobBase` (zamanlanmış),
`TriggeredNotifications` + `INotificationHandler` (olay anında), `dedupe_key` + V68 tekil indeksi,
alıcılar dar SECURITY DEFINER fonksiyonlardan. Yeni kurumda varsayılanlar `devops/new_tenant.py` içinde.

Bağlanmamış dört tür (`ref` `notification_type`, V17): `session_completed`, `educator_reassigned`,
`goal_milestone`, `package_expired`. Ayrıca demo verisinde değerlendirme hatırlatmasının alıcısı yok.

---

## 0. Önce karar verilecekler

| # | Soru | Önerim |
|---|------|--------|
| K1 | `session_completed` kime gitsin? Her tamamlanan seans veliye bildirim üretir; gürültülü olabilir. | Yalnızca portal erişimli veliler; yeni kurumda **kapalı** (pasif) varsayılan tetikleyici. |
| K2 | Paketler süre dolunca otomatik `expired` olsun mu? Şu an yalnızca elle: `ExpireStudentPackageCommand` (kalan krediyi `expire` ledger kaydıyla sıfırlıyor). | Evet, günlük iş. Finansal kayıt üretir (ledger) → onay şart. |
| K3 | `educator_reassigned` neyi kapsasın: tek seansın eğitmeni mi, tekrarlayan planın eğitmeni mi? | İlk adımda yalnızca tekil seans (`AssignSessionEducatorCommand`); plan değişikliği sonraki adım. |
| K4 | `goal_milestone` = yalnızca hedef `achieved` olduğunda mı? (İlerleme yüzdesi eşikleri de olabilir.) | Yalnızca `achieved`. Eşik mantığı şemada yok, uydurmayalım. |
| K5 | Demo seed'de değerlendirme hatırlatmasının alıcısı olsun mu? | Evet: demo değerlendirmeyi kullanıcı hesabı bağlı bir eğitmene ve portal velisi olan öğrenciye ver. |

---

## 1. `package_expired` (en çok değer, en çok risk)

Mevcut durum:
- `StudentPackage.MarkExpired()` var; tek çağıran `ExpireStudentPackageCommand` (elle).
- `finance.student_package.expires_on` geçen paket `active` kalıyor; seans kredisi tüketimi bunu kontrol ediyor mu → **kontrol edilecek** (`SessionCreditConsumer`).

Adımlar:
1. **V74** `finance.due_package_expirations(p_now)` SECURITY DEFINER: `status = 'active'` ve
   `(expires_on + 1)::timestamp at time zone corp.timezone <= p_now` olan paketler (kurum, paket id).
   V72'deki bitiş anı hesabıyla aynı olmalı.
2. `PackageExpiryJob` (Hangfire, günlük ya da 15 dk): her kurum için `ISystemTenantScope.Enter` +
   `ExpireStudentPackageCommand` mantığını çağır. Komut `_currentUser.UserId` kullanıyor; sistem
   işinde null → `expired_by` null kabul ediliyor mu kontrol et.
   - Ortak mantık komuttan bir servise (`PackageExpiry.ExpireAsync`) çıkarılabilir.
3. `StudentPackage.MarkExpired()` bir domain olayı yaysın: `StudentPackageExpiredEvent`
   (şu an olay yok). Hem elle hem otomatik yol aynı olayı üretir.
4. `PackageExpiredNotificationHandler` ← olay. Alıcı: `can_view_finance` veliler (V72 kuralıyla aynı;
   tek seferlik kullanım için V72 fonksiyonunun mantığını paket id ile çalışan yeni bir definer
   fonksiyona ayır ya da V74'e ekle). `dedupe_key = package_expired:{packageId}`.
   Değişkenler: `studentName`, `packageName`, `expiredOn`, `forfeitedCredits`.
5. `new_tenant.py`: `paket_bitti` şablonu, `finance` kategorisi, `package_expired`, offset 0, aktif.
6. Testler: süresi geçen paket `expired` olur + ledger kaydı + bildirim; tekrar koşunca ikinci ledger/bildirim yok;
   `exhausted`/`cancelled` paketlere dokunulmaz; elle expire de bildirim üretir.
7. Belgeler: CLAUDE.md "Zamanlanmış işler" paragrafı, `docs/ekransiz-endpointler.md`.

Riskler: finansal kayıt değişmez kuralı — `expire` ledger kaydı ters kayıt değil, yeni kayıt; sorun yok.
Ama yanlış saat dilimiyle bir gün erken sona erdirme geri alınamaz → saat dilimi testi şart.

## 2. `session_completed` (kolay)

- Olay zaten var: `SessionStatusChangedEvent` (`Session.cs` `Complete` → `NewStatus == "completed"`).
- `SessionCancelledNotificationHandler` kalıbını kopyala; alıcılar V71
  `scheduling.session_notification_recipients` — ama **yalnızca veliler** (fonksiyon eğitmenleri de
  döndürüyor; rol sütunu var mı bak, yoksa C# tarafında filtrele).
- `dedupe_key = session_completed:{sessionId}`. Değişkenler: `studentName`, `startsAt`.
  Seans notu/içerik bildirime **girmez**.
- `new_tenant.py`: `seans_tamamlandi`, `sessions`, offset 0, **pasif** (K1).
- Test: tamamlanınca veliye gider, eğitmene gitmez; tetikleyici pasifken gitmez.

## 3. `goal_milestone` (kolay)

- Olay var: `StudentGoalStatusChangedEvent` (`StudentGoal.ChangeStatus`).
- Handler: `NewStatus == "achieved"` ve `Previous != "achieved"`.
- Alıcılar: öğrencinin portal velileri — hangi veli izni? (`can_view_sessions` mı, BEP/eğitim izni mi;
  `students.guardian` / portal izin sütunlarına bak). Yeni definer fonksiyon gerekir:
  **V75** `education.goal_notification_recipients(p_goal_id)` (kurumla sınırlı, V71 gibi).
- Değişkenler: `studentName`, `goalTitle` (hedef adı çeviri tablosundan, V73'teki dil sırası), `achievedOn`.
- Kategori: `NOTIFICATION_CATEGORY` içinde uygun kod var mı (ör. `education`/`goals`)? Yoksa →
  **şema kararı, sor.**
- `dedupe_key = goal_milestone:{goalId}` — hedef tekrar `active` → `achieved` olursa ikinci bildirim
  gitmez; istenirse anahtara tarih eklenir.

## 4. `educator_reassigned` (en belirsiz)

- Domain olayı yok. `AssignSessionEducatorCommand` (`SessionCommands.cs` ~358) eğitmen ekliyor;
  kaldırma/değiştirme yolu var mı **bakılacak**. Ayrıca `RecurringSchedule.AssignEducator`.
- Seçenek A (önerilen): `SessionEducatorAssignedEvent` (ve varsa kaldırma olayı) ekle; handler yalnızca
  `lead` rolü değiştiğinde, gelecekteki seanslar için veliye + yeni eğitmene bildirir.
- Toplu değişiklikte (plan eğitmeni değişince N seans) bildirim yağmuru → seans başına değil,
  öğrenci başına tek bildirim (dedupe anahtarına gün eklenir) düşünülmeli.
- K3 netleşmeden başlama.

## 5. Demo verisi (K5)

- `scripts/demo-seed/phases/` içinde planlı değerlendirmeyi oluşturan adım: assessor'ı kullanıcı hesabı
  bağlı bir demo eğitmen yap, öğrenciyi portal velisi olan biri (ör. veli1'in çocuğu) seç.
- Doğrulama: `--reset` sonrası `assessment.due_assessment_reminders(now()+interval '25 hours', ...)`
  en az bir satır döndürmeli.

---

## Önerilen sıra

1. K5 demo düzeltmesi (küçük, bağımsız)
2. `session_completed` (K1 sonrası)
3. `goal_milestone` (kategori kontrolü sonrası)
4. `package_expired` (K2 onayı sonrası; en çok test)
5. `educator_reassigned` (K3 sonrası)

Her adım sonunda: `dotnet build`, `dotnet test` (entegrasyon dahil), `npm run type-check` + `build`,
şema değiştiyse `db/validation/smoke_test.sh`, `scripts/demo-seed/run.sh --reset`,
`scripts/smoke-api/run.sh`; `new_tenant.py --check`. Migration numaraları o anki son numaraya göre
kaydırılır (şu an son V73).
