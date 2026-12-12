# AyNesil — Kullanım Kılavuzu

Bu doküman **son kullanıcı** (kurum yöneticisi, koordinatör, eğitimci, muhasebe, sekreter, veli) içindir. Teknik ayrıntılar en sondaki **Teknik Ek** bölümündedir. Kurumun ilk kurulumu için: `docs/musteri/KURULUM_KILAVUZU.md` (Bölüm B).

Menü adları ekrandaki gibi yazılmıştır (ör. **Seans Planlama → Seanslar**). Menü adı ile sayfa başlığı farklıysa parantez içinde sayfa başlığı da verilmiştir.

---

## 1. AyNesil Nedir?

AyNesil, özel eğitim kurumları için geliştirilmiş bir yönetim platformudur. Tek bir kurumdan birden fazla kampüse, aday öğrenciden faturaya, bireysel eğitim planından veli portalına kadar günlük işlerin tamamını tek yerde yönetmenizi sağlar.

**Temel yapı:**
- **Kurum** → şirketiniz
- **Kampüs** → kurumunuzun şubeleri
- **Kullanıcılar** → her kullanıcının bir veya birkaç rolü vardır; rol, neleri görüp yapabileceğini belirler
- **Modüller** → kurumunuzda açık olan bölümler

> **Not:** Hiçbir veri kurumlar arasında görünmez. Her kullanıcı yalnızca kendi kurumunun verisini görür.

### Ek modüller
Şu bölümler **ek modüldür** ve kurumunuz için ayrıca açılır: **Kamp**, **Okul Danışmanlığı**, **Kamera**, **Anketler**, **KPI & Performans** ve **Bakım Ekibi**. Yeni kurumda kapalı gelirler. Açıp kapatmayı yalnızca AyNesil teknik ekibi yapar; kurum yöneticisi `Platform Yönetimi → Kurumlar → kurum → Ayarlar` sayfasındaki **Modüller** listesinde hangisinin açık olduğunu görür ama değiştiremez. Kapalı bir modülün menüsü görünmez, rolünüzde izni olsa bile.

---

## 2. Giriş, Şifre ve Temel Arayüz

### Giriş yapma
1. Tarayıcıdan sisteme gidin (örn. `https://uygulama-adresiniz`).
2. Kullanıcı adınız (genellikle e-posta adresiniz) ve şifrenizle **Giriş Yap**'a basın.
3. Girişten sonra **Ana Sayfa** açılır.

### İlk girişte şifre değiştirme
Hesabınızı yöneticiniz açtıysa size bir **geçici şifre** verilir. Bu şifreyle ilk girişte sistem sizi doğrudan **şifre değiştirme** sayfasına götürür; başka sayfa açılmaz. Yeni şifrenizi belirleyin, sonra yeni şifrenizle yeniden giriş yapın.

### Şifre değiştirme
Sağ üstteki baş harfinizin olduğu yuvarlağa tıklayın → **Şifre Değiştir**. Değişiklikten sonra yeniden giriş yaparsınız.

### Şifremi unuttum
Giriş ekranında **Şifremi unuttum** bağlantısı vardır. **Şu an e-posta gönderilmediği için bu bağlantı size ulaşmaz** (ekranda da yazar). Şifrenizi unuttuysanız kurum yöneticinize başvurun: yönetici size yeni bir geçici şifre verir, ilk girişte kendi şifrenizi belirlersiniz.

Aynı hesaba 5 kez yanlış şifre girilirse hesap 15 dakika kilitlenir. Bekleyebilir ya da yöneticinizden şifre sıfırlamasını isteyebilirsiniz.

**Yöneticiler için:** `Platform Yönetimi → Kullanıcılar →` kullanıcı → **Şifreyi Sıfırla**. Yeni geçici şifre **bir kez** gösterilir; kişiye güvenli bir yoldan (yüz yüze, telefon) iletin. Kişinin açık oturumları kapanır ve ilk girişte şifresini değiştirmesi istenir.

### Arayüzün ana bölümleri
- **Sol menü:** Rolünüze göre oluşur. Yetkiniz olmayan bölümler görünmez.
- **Üst bar:** Bildirimler, profil (şifre değiştirme, çıkış).
- **İçerik alanı:** Seçtiğiniz bölümün ekranı.

### Yetkiler
- Neleri görüp yapabileceğinizi, rolünüze verilen izinler belirler. Rolün adı değil, içindeki izinler önemlidir.
- Yetkiniz olmayan bir ekrana girmeye çalışırsanız "yetkiniz yok" sayfası çıkar. Bu bir hata değil, izin eksikliğidir; yöneticinize başvurun.
- Rolünüz değişirse değişiklik en geç bir saat içinde görünür; hemen görmek için çıkış yapıp yeniden girin.

---

## 3. Rollere Göre Tipik Kullanım

### 3.1 Kurum Yöneticisi
En geniş yetki sahibi. Yönetim ekranları `Platform Yönetimi` menüsündedir.

1. **Kurum ayarları** → `Platform Yönetimi → Kurumlar → kurum → Ayarlar`: dil, para birimi, saat dilimi, vergi dairesi ve numarası. **Modüller** listesi burada salt okunur görünür.
2. **Kampüsler** → `Platform Yönetimi → Kampüsler`: şubelerin adres ve telefonu, yeni şube.
3. **Referans veriler** → `Platform Yönetimi → Referans Veriler`: seans tipleri, aday kaynakları, ödeme yöntemleri gibi listeler.
   - Sistemle gelen değerler **tüm kurumlarda ortaktır**: düzenleyemez ve silemezsiniz, yalnızca **kendi kurumunuz için pasifleştirebilirsiniz** (listelerde görünmez olur).
   - Çoğu listeye **kendi değerinizi ekleyebilirsiniz**; eklediğinizi düzenler ya da pasifleştirirsiniz. Cinsiyet, entegrasyon türü ve bildirim kanalı listeleri sabittir.
4. **Roller** → `Platform Yönetimi → Roller → Rol Ekle`, sonra **İzinler** sekmesinden izinleri seçin. Kurumunuzla birlikte **Yönetici** ve **Veli (portal)** rolleri hazır gelir.
5. **Kullanıcılar** → `Platform Yönetimi → Kullanıcılar → Kullanıcı Ekle`: kullanıcı adı (tüm sistemde benzersiz; e-posta önerilir), ad soyad, şifre, kampüs. Sonra kullanıcı sayfasında **Rol Ata**. Kişi ilk girişte şifresini değiştirir. Şifresini unutan için aynı sayfada **Şifreyi Sıfırla**. Ayrılan personel için silmek yerine **Askıya Al**.
6. **Eğitmen ve veli hesapları** → hesap, kişinin kendi kartından açılır ve bağlanır (bkz. 3.14). Bu iş kullanıcı yönetimi izni gerektirdiği için yöneticiye aittir.
7. **Menü Yönetimi** → `Platform Yönetimi → Menü Yönetimi`: sistemle gelen menü öğeleri **salt okunurdur** (düzenlenemez, gizlenemez, silinemez). Yalnızca kurumunuza özel öğe ekleyebilirsiniz. Normalde dokunmanız gerekmez.

8. **Eğitmen hiyerarşisi** → `Eğitimciler → eğitmen → Hiyerarşi`: **Denetçi Bağla**; ilişki bitince **Sonlandır** (bitiş tarihi seçilir, kayıt geçmişte "Sona erdi" olarak kalır), yanlış kurulanı **Kaldır** siler.
9. **Toplantı sonucu** → toplantı sayfasında **Sonuç Ekle**; yazılan sonucu kalem simgesiyle düzenlersiniz. Sonuç, tamamlanmış toplantıya da eklenir ve düzenlenir; yalnızca iptal edilmiş toplantıda kapalıdır.

**Yöneticinin yapamadıkları (AyNesil teknik ekibinin işi):** yeni kurum açmak, kurumu etkinleştirmek veya pasifleştirmek, ek modülleri açıp kapatmak, şifresini unutan bir kullanıcıya yeni geçici şifre vermek.

### 3.2 CRM / Satış ekibi (Aday takibi)
`CRM` menüsü altında çalışır.

1. `CRM → Adaylar → Aday Ekle` ile gelen başvuruyu kaydedin (iletişim kişisi, çocuk bilgisi, kaynak, başvuru nedeni).
2. `CRM → Pipeline` ekranında adaylar aşama aşama ilerler. Aşama adları referans verilerden gelir.
3. Aday detayındaki `Aktiviteler` ve `Görüşmeler` sekmelerinde her telefon, e-posta ve görüşme kaydedilir. Planlı bir görüşme **Tamamla**, **İptal**, **Ertele** ya da **Gelmedi** ile kapatılır.
4. Aday kayıt olmaya karar verdiğinde aday detayından **Öğrenciye Dönüştür**'e basın:
   - **Yeni öğrenci oluştur:** Öğrencinin adı, soyadı ve doğum tarihi adaydan gelir; kampüs ve başvuru nedeni aktarılır. "İletişim kişisini veli olarak ekle" işaretliyse veli de açılır ve öğrencinin birincil velisi olarak bağlanır. **Öğrenciyi Oluştur ve Dönüştür** ile hepsi tek seferde yapılır.
   - **Var olan öğrenciye bağla:** Öğrenci kaydı daha önce açıldıysa öğrenciyi adıyla arayıp seçin.
5. `CRM → CRM Raporları`: aday sayısı, dönüşüm oranı, kaynağa göre dönüşüm.

### 3.3 Değerlendirme Ekibi
`Değerlendirme` menüsünden:
1. `Şablonlar` → kullanacağınız değerlendirme formlarını oluşturun (bir kere yapılır).
2. `Değerlendirme → Oturumlar → Oturum Oluştur` → aday veya öğrenci için değerlendirme planlayın.
3. Oturum detayında **Başlat**, `Puanlama` sekmesinden formu doldurup **Tamamla**; `Rapor` sekmesinden raporu hazırlayıp **Raporu Sonuçlandır**; `Öneriler` sekmesinden program önerisi ekleyin; önerinin yoğunluğunu ve gerekçesini kalem simgesiyle sonradan düzenleyebilirsiniz. Sonuçlandırılan rapor değiştirilemez.

### 3.4 Eğitimciler / Terapistler
Seans notu yazabilmeniz için kullanıcı hesabınızın **eğitmen kaydınıza bağlı** olması gerekir. Bağlı değilse not yazarken "bir yönetici bu kullanıcıyı eğitmen kaydına bağlamalıdır" uyarısı çıkar; yöneticinize söyleyin.

1. `Seans Planlama → Takvim` → günlük, haftalık veya aylık seanslarınızı görün. Ay görünümünde bir güne tıklayınca o günün ayrıntısı açılır.
2. Seansa tıklayın → öğrenci bilgisi, hedefler, önceki notlar açılır.
3. Seans sonunda sırasıyla:
   - **Devam** sekmesi (yoklama): her öğrenci için Katıldı / Gelmedi / Geç Geldi. Kalabalık grupta **Tümünü Geldi İşaretle** ile hepsini işaretleyip gelmeyenleri tek tek düzeltin (kayıtlı yoklaması olan öğrenci varsa sistem önce sorar).
   - **Hedefler** sekmesi: çalışılan hedefleri işaretleyin, ilerleme girin. Hedef listede yoksa **Hedef Ekle** ile öğrencinin aktif hedeflerinden ekleyin; yanlış eklenen hedefi kartındaki **✕** ile seanstan çıkarın (öğrencinin hedefi silinmez).
   - **Notlar** sekmesi → **Not Ekle**. Veli görsün istiyorsanız **Veliye Görünür**'ü işaretleyin (bkz. "Seans notları" aşağıda).
   - **Tamamla** (önce yoklama, sonra Tamamla; bkz. 8.5).
4. Gelmeyen öğrenci için → `Seans Planlama → Telafi Seansları` (sayfa: Telafi Talepleri) → talep oluşturun.
5. `İzin Yönetimi → İzin Talepleri` → kendi izin taleplerinizi girin.

**Seans notları:**
- Notunuzu sonradan **kalem simgesiyle düzenleyebilirsiniz**. Yalnızca notu yazan eğitmen düzenler; başkasının notunu yalnızca yönetici düzeltebilir.
- Metni düzenlenen notta **Düzenlendi** yazar. Yalnızca "Veliye Görünür" işaretini değiştirmek düzenleme sayılmaz.
- **Veliye Görünür** not, velinin portalında çocuğun **Seanslar** sekmesinde o seansın altında görünür; düzenlenmişse velide de "düzenlendi" yazar. İşareti kaldırırsanız not portaldan kalkar.
- **Her veliye görünür not bir öğrenciye bağlanır** ve yalnızca o öğrencinin velilerine gösterilir. Tek öğrencili seansta öğrenci kendiliğinden seçilir. **Grup seansında** "Veliye Görünür"ü işaretleyince **öğrenciyi seçmeniz zorunludur**; seçmezseniz sistem uyarır. Öğrenci seçilmemiş not yalnızca iç nottur, hiçbir veli görmez.

### 3.5 BEP (Bireysel Eğitim Planı) Sorumluları
1. **Akademik dönem** → `BEP / IEP → Akademik Dönemler`: **Dönem Ekle**, **Düzenle**, **Güncel dönem yap**, **Sil**. Tek bir güncel dönem olur. BEP bağlı dönem ve güncel dönem silinemez; önce başka dönemi güncel yapın.
2. `Hedefler → Hedef Kütüphanesi` ve `Hedef Şablonları` → sık kullanılan hedefleri önceden hazırlayın. `Hedefler → Öğrenci Hedefleri` → öğrenciye hedef açın.
3. `BEP / IEP → Yeni Plan` → öğrenci, akademik dönem, başlık ve tarihler. Plan "Taslak" başlar. Plan sayfasında **Hedefler** sekmesinden hedefleri ekleyin.
4. **İncelemeye Gönder** → onaylayacak kişi **Onayla** ya da **Reddet** → onaylı planı **Aktifleştir**.
   - **Onaylayan kişiyi sistem kendisi belirler: o an giriş yapmış olan kişidir.** Formda onaylayan seçilmez.
   - Bu yüzden BEP onaylayacak ya da reddedecek herkesin (koordinatör dahil) bir **eğitmen kaydı olmalı ve kullanıcı hesabı bu kayda bağlı olmalıdır**. Bağlı değilse sistem uyarır; yöneticinize söyleyin.
5. **Veliye göstermek** için plandaki **Veli Görüntülüyor** anahtarını açın. Yalnızca onaylı ya da aktif plan veliye açılabilir.
6. Dönem içinde **İnceleme Ekle**; plan değişecekse **Revize Et**; iş bitince **Kapat**.

### 3.6 Sekreter / Resepsiyon (Planlama)
1. `Seans Planlama` ana sayfası → bugünkü seanslar ve bekleyen telafi talepleri. `Seans Planlama → Takvim` → haftalık tablo. Üstteki seçeneklerle **Okul, Kampüs, Oda, Eğitimci, Öğrenci** takvimine geçilir; **Oda** görünümü bir odanın doluluğunu gösterir (oda görme izni gerekir). Resmi tatil ve kapalı günler tüm görünümlerde mor satırdır.
2. **Öğrenciyi programa ekleme:** `Öğrenciler → öğrenci kartı → Programlar → Kayıtlara Git → Kayıt Oluştur` → öğrenciyi ve programı seçin. Öğrencinin kurumda açık bir kaydı yoksa kayıt açılır ve program eklenir. Kaydı zaten varsa yeni kayıt açılmaz; program mevcut kayda eklenir. Ayrıntı: 8.3.
3. `Seans Planlama → Seanslar → Seans Oluştur` → tek seferlik seans. Kampüs, oda, öğrenci ve sorumlu eğitimci formda adıyla seçilir. Öğrenciyi seçince aldığı program ve o programın **hizmeti** seçilir. Hizmetli seansta bitiş saati girilmez: **seans sayısını** seçersiniz (varsayılan 1), bitiş = başlangıç + seans sayısı × hizmetin seans süresi. Hizmetsiz seans (değerlendirme, görüşme) için bitiş saati elle girilir; böyle seans paketten hak düşürmez. Grup seansı için ek öğrenci ve eğitimciler seans detayındaki `Katılımcılar` sekmesinden eklenir.
4. `Seans Planlama → Tekrarlayan Programlar` (sayfa: Tekrar Eden Planlar) → **Plan Oluştur** ile haftalık tekrar eden seans düzeni. Öğrenciyi, aldığı programı, hizmeti, sorumlu eğitimciyi, kampüsü, odayı, günleri, saati ve seans sayısını seçersiniz (hizmetli planda süre girilmez, hizmetin seans süresinden hesaplanır); örneğin "Her Pazartesi 10:00, Ayşe, Dil ve Konuşma, Pınar Öğretmen, 2 Nolu Oda". Ardından listede **Seansları Oluştur** ile bir tarih aralığı verirsiniz. Sistem seansları öğrenci, eğitimci ve hizmetle birlikte üretir. Eğitimcinin veya odanın o saatte dolu olduğu tarihleri ve **tatil / kapalı gün / dönem arası** kaydına denk gelen tarihleri atlar, her nedenle kaç tarihin atlandığını ayrı ayrı söyler. Plan satırındaki simgelerle: **Toplu İptal** (tarih aralığı ve zorunlu gerekçeyle henüz yapılmamış seansları iptal eder), **Toplu Oda Değişikliği** (seçilen tarihten itibaren odayı değiştirir; oda dolu olan tarihler atlanır, plan yeni odayla devam eder) ve **Tek Tarih İstisnası** (tek bir tarihi atla / iptal et / başka saate taşı; o tarih için seans üretilmişse ona da uygulanır).
   - **Tatil ve kapalı günler:** `Seans Planlama → Takvim → Tatil ve Kapalı Günler` → **Kayıt Ekle** (başlık, tür: resmi tatil / kapalı gün / dönem arası / etkinlik, kampüs ya da tüm kampüsler, tarih aralığı). *Etkinlik* yalnızca takvimde görünür, seans üretimini engellemez. Kayıt eklerken o tarihlere denk gelen planlı seans sayısı gösterilir ve **Bu seansları iptal et** seçeneği sunulur (gerekçe: kaydın adı); seçmezseniz seanslar kalır, sonradan Toplu İptal ile kapatabilirsiniz. Kaydı silmek iptal edilmiş seansları geri getirmez.
5. `Seans Planlama → Odalar` → çakışma kontrolü için oda listesini güncel tutun.
6. **Telafi** → `Seans Planlama → Telafi Seansları` (sayfa: Telafi Talepleri):
   - Bekleyen talebi **Onayla** ya da **Reddet** (gerekçeyle).
   - Onaylanan talepte **Seans ata**: öğrencinin önümüzdeki 90 gündeki, kaçırılan seansla **aynı hizmet ve aynı seans sayısındaki** planlı seansları listelenir; telafi seansını seçin. Talep "Planlandı" olur. Uygun seans yoksa aynı pencerede **Telafi seansı oluştur**'a basın: hizmet, seans sayısı, öğrenci ve eğitimci kaçırılan seanstan gelir, yalnızca başlangıç saatini ve odayı seçersiniz.
   - Telafi yapılınca **Tamamla** ile "Tamamlandı" yapın.
   - Seçilen seansta talebin öğrencisi katılımcı değilse sistem atamayı reddeder.

### 3.7 Finans / Muhasebe
1. `Finans → Paket Kataloğu` (sayfa: Paket Tanımları) → sattığınız seans paketlerini tanımlayın (ör. "20 Seanslık Bireysel Terapi Paketi"). **Paketi mutlaka bir programa bağlayın**; seans hakkı otomatik düşerken bu bağlantıya bakılır. Programda fiyatı farklı birden çok hizmet varsa paketi ilgili **hizmete** de bağlayın; yoksa paketin hakkı programın her hizmetinde kullanılır.
2. Öğrenciye paket satışı: `Finans → Öğrenci Paketleri → Paket Ata`. Öğrenciyi ve paketi seçersiniz; seans hakkı sayısı, fiyat ve son kullanım tarihi paketten gelir. Kaydedince paketteki haklar öğrenciye yüklenir. Paket atamak ödeme almaz; ödemeyi ayrıca kaydedin.
3. `Finans → Kredi Defteri` → öğrencinin kalan seans hakkı. Seans tamamlanınca otomatik düşer (bkz. 8.5); gerekirse buradan bonus verilir ya da düzeltme yapılır.
4. `Finans → Faturalar → Fatura Oluştur` → fatura taslak açılır; satırları ekleyip gerekirse **İndirim Uygula** (yüzde ya da sabit tutar, gerekçe zorunlu; toplam indirim ara toplamı aşamaz; yanlış girileni listedeki **Kaldır** ile geri alırsınız), sonra **Faturayı Kes**. Kesilen fatura değiştirilemez ve artık indirim alamaz.
   - **Fatura iptalinde gerekçe yazmak zorunludur.** Ödenmiş fatura doğrudan iptal edilemez; önce iade yapılır.
5. `Finans → Tahsilatlar` (sayfa: Ödemeler) → **Ödeme Ekle** ile tahsilat kaydı; para gelince **Onayla**. **Finansal kayıtlar silinmez**; yanlış kayıt için düzeltme (ters kayıt) yapılır.
6. **İade:** ödemenin sayfasında **İade Et** (tutar ve gerekçe). Talep `Finans → İadeler` (sayfa: İade Talepleri) ekranında "Bekliyor" görünür; yetkili **İşleme al** ya da **Başarısız işaretle** der. İadeler silinmez.
7. `Finans → Burslar` ve `Finans → Kampanyalar` → indirim tanımları. Bursun satırına tıklayınca ayrıntı açılır, **Düzenle** ile tür, yüzde ya da tutar (yalnızca biri), tarihler ve not güncellenir (onaylayan kişi değişmez).

### 3.8 Sözleşme, Rıza ve Raporlar
Menü: `Sözleşme ve Rıza Yönetimi`.
1. `Sözleşme Şablonları` → **Yeni şablon** (kod, tür, başlık, metin). Metin değişince **Yeni sürüm**; eski sözleşmeler eski sürümde kalır. Şablonlar silinmez.
2. `Rıza Şablonları` → KVKK, kamera izleme, foto-video gibi onam metinleri; aynı şekilde **Düzenle** ve **Yeni sürüm**.
3. `Sözleşme ve Rıza Yönetimi → Öğrenci Sözleşmeleri → Yeni Sözleşme` → öğrenci, güncel şablon, imzalayan veli ve tarihler. Sözleşme **Taslak** açılır.
   - **Taslakken** sayfada **Düzenle** ve **Sil** düğmeleri görünür. Gönderilmiş, imzalanmış ya da aktif sözleşme düzenlenemez ve silinemez.
   - Akış: **Gönder** → **İmzala** (imza yöntemi ve imzalayan) → **Etkinleştir**. Süresi dolunca **Süresini bitir**, bozulunca **Feshet**.
4. **Rızalar:** öğrenci kartı → **Sözleşme ve Rızalar** sekmesi → **Rıza ver** (tür ya da onam şablonu, **veli**, geçerlilik). Verilmiş rıza **Rızayı geri al** ile geri çekilir; yeniden rıza için yeni kayıt açılır. `Rıza Beyanları` tüm öğrencilerin rızalarını listeler.
5. **İmzalanmış sözleşmeler ve verilmiş rızalar değiştirilemez**; geçmiş kaybolmaz.
6. **Gelişim raporu:** öğrenci kartı → **Vaka Yönetimi** → **Gelişim Raporları** → **Rapor Ekle**; hazır olunca **Kesinleştir**. **Veli yalnızca kesinleşmiş raporları görür.** Kesinleşen rapor bir daha düzenlenemez; kesinleştirmeden önce kontrol edin.

### 3.9 Kamp Yönetimi (modül açıksa)
1. `Kamp Yönetimi → Kamp Tanımları → Yeni Kamp` → kod, ad, tür, konum, kapasite.
2. **Dönem:** kamp sayfasında **Dönem Ekle**; dönem satırından **Düzenle** (ad, tarih, kontenjan) ve **Sil**. Kontenjanı kayıtlı öğrenci sayısının altına indiremezsiniz; kayıtlı, bekleyen ya da etkinliği olan dönem silinemez (sebep ekranda yazar).
3. **Kayıt:** dönemin **Kayıtlar** ekranında **Kayıt Yap** (öğrenciyi listeden seçin; yer yoksa "Bekleme listesinde" olarak yazın). Satırdan: **Listeye Al** (bekleyeni kayıtlı yapar), **Bekleme Listesine Al** (kayıtlıyı bekletir), **Tamamla**, **Kaydı İptal Et**.
4. **Dönem sonu:** dönem bitince **Dönemi Tamamla** tüm kayıtlı öğrencileri tek seferde "Tamamlandı" yapar (bekleme listesindekiler etkilenmez). Henüz başlamamış dönemde kullanılamaz.
5. **Eğitmen:** kamp sayfasında **Görevli Eğitmenler → Eğitmen Ata**; rolü (sorumlu, yardımcı, gözlemci, süpervizör) satırdaki listeden değiştirir, **Atamayı Kaldır** ile çıkarırsınız.
6. **Kampı pasifleştirme / silme:** kamp listesinde ya da kamp sayfasında **Pasifleştir** / **Etkinleştir** / **Sil**. Devam eden veya başlamamış dönemlerinde kayıtlı ya da bekleyen öğrencisi olan kamp pasifleştirilemez; kayıtlı/bekleyen öğrencisi olan kamp silinemez. Pasif kampa yeni kayıt alınamaz. Engel varsa sebep kırmızı uyarıda gösterilir; önce ilgili kayıtları tamamlayın veya iptal edin.
7. **Etkinlik:** dönem satırındaki **Etkinlik ve Yoklama** → **Etkinlikler** → **Etkinlik Ekle** (ad, tarih-saat, yer, kontenjan); satırdan **Düzenle** / **Sil**.
8. **Katılım:** etkinlik satırında **Katılım**. Her öğrencinin durumunu (kayıtlı, katıldı, katılmadı, mazeretli) seçip satırdaki **Kaydet** ile tek tek ya da **Değişiklikleri Kaydet** ile toplu kaydedin; **Kaydı olmayanları "Katıldı" yap** hepsini doldurur. Kaydı olan öğrencinin durumunu değiştirip kaydetmek düzeltmedir. Etkinlik kontenjanı dolunca yeni katılım alınmaz.
9. **Günlük yoklama:** aynı sayfada **Günlük Yoklama** sekmesinden günü seçin; her öğrenci için geldi / gelmedi / geç geldi / mazeretli seçip **Yoklamayı Kaydet**. "Gelmedi" ya da "mazeretli" seçtiğinizde yanında **devamsızlık nedeni** listesi açılır (seans yoklamasındakiyle aynı liste; boş bırakabilirsiniz). O gün daha önce girilmiş yoklamayı değiştirirseniz düzeltme olarak kaydedilir. **Devam Özeti** sekmesi öğrenci başına gün sayısını ve devam yüzdesini gösterir.
10. **Kamp sonu raporu:** dönemin **Kayıtlar** ekranında, **tamamlanmış** öğrencinin satırındaki **Rapor** düğmesiyle önceki raporlar okunur, yenisi yazılır (özet metni). Yazılan rapor sonradan değiştirilemez.
11. **Performans:** menüde **Kamp Raporları** (ya da `Kamp Yönetimi` ana sayfasındaki **Performans Raporu**): her kamp için dönem, kayıt, tamamlanan, ayrılan sayıları ile tamamlama ve devam yüzdesi. Kayıt sayısına yalnızca kayıtlı ve tamamlanmış öğrenciler girer; bekleme listesindekiler ve iptal edenler sayılmaz.

**Dikkat — sıra önemlidir:** yoklama ve katılım yalnızca dönemin **kayıtlı** öğrencileri için girilebilir; öğrenci tamamlandıktan, kaydı iptal edildikten ya da bekleme listesindeyken girilemez ve düzeltilemez. Bu yüzden yoklama ve katılımı dönemi tamamlamadan önce girin. Kamp sonu raporu ise tersine yalnızca **tamamlanmış** öğrenci için yazılır. Kural ihlalinde sebep ekranda kırmızı uyarıyla yazar.

### 3.10 Okul Danışmanlığı (modül açıksa)
Kurumunuzun dışarıdaki okullara verdiği danışmanlık hizmetini yönetir.
1. `Danışmanlık → Kurumlar` → danışmanlık verdiğiniz okul.
2. `Danışmanlık Planları`, `Okul Ziyaretleri`, `Gözlemler`, `Danışmanlık Raporları`, `Takip Aktiviteleri`, `Danışmanlık Sözleşmeleri`, `Raporlar ve Özetler`.
3. **Ziyaret:** `Okul Ziyaretleri`'nden okulu (ve varsa aktif planı) seçerek ziyaret açın; ziyarete tıklayınca ayrıntı sayfası açılır. Ziyaret "Planlandı" iken **Düzenle** (tarih, plan, ziyareti yapan eğitmen, amaç), **Ziyareti Tamamla**, **Ziyareti İptal Et** ya da **Ziyareti Sil** yapabilirsiniz; tamamlanmış/iptal edilmiş ziyaret değiştirilemez.
4. **Gözlem:** ziyaret sayfasındaki **Gözlem Ekle** ile tür, konu, gözlem ve önerileri yazın; her gözlemin yanında **Düzenle**, **Sil** ve **Takip Ekle** vardır. İptal edilmiş ziyaretlere gözlem eklenemez. Ziyaret tamamlandıktan sonra gözlem **düzenlenebilir ama silinemez**; ziyarete rapor yazıldıktan sonra gözlemler hiç değiştirilemez, bu yüzden raporu son adım olarak yazın.
5. **Rapor / takip:** ziyaret sayfasından **Rapor Yaz** ve **Takip Ekle**. Bir ziyareti ya da planı silmek için bağlı gözlem, rapor, takip (ve plan için sözleşme) kalmamış olmalıdır; kalmışsa ekran hangisinin engel olduğunu yazar. Plan yalnızca "Taslak" iken silinir. Kurum, planı/ziyareti/sözleşmesi olduğu sürece silinemez.
6. **Raporlar ve Özetler** (`Danışmanlık → Raporlar ve Özetler`): *Sözleşme Özeti* (plan başına taslak/gönderilmiş/imzalı sayıları), *Okul Raporu* (kurum başına plan, ziyaret, gözlem, rapor sayıları), *Sonuçlar* (plan başına ziyaret/gözlem/rapor) ve *Ziyaret Geçmişi* (tarih aralığıyla). Her sekme yalnızca ilgili okuma izniniz varsa görünür.

### 3.11 Kamera Yönetimi (modül açıksa)
1. `Kamera Yönetimi → Kameralar` → kamerayı tanımlayın, **Oda Ata** ile dersliğe bağlayın.
2. `İzleme Yetkileri` → hangi velinin hangi öğrenciyi hangi tarihler arasında izleyebileceği. Bitiş tarihi zorunludur.
   - **Yetki vermeden önce öğrencinin, o veli adına verilmiş ve süresi geçmemiş "Kamera İzleme" rızası olmalıdır**; yoksa yetki verilemez. Velinin portal erişiminde **Kamera** kutusu da açık olmalıdır.
   - Veli rızasını geri alırsa o velinin açık izleme yetkileri kendiliğinden iptal edilir.
3. `İzleme Kayıtları` → her izleme kayıt altına alınır.
Not: Canlı izleme ekranı henüz yoktur.

### 3.12 KPI / Performans (modül açıksa)
1. `KPI & Performans → KPI Tanımları` → takip edilen ölçütler. Sistemle gelen ölçütler değiştirilemez; **Yeni KPI tanımı** ile kurumunuza özel ölçüt ekleyip **Düzenle** ile değiştirebilirsiniz.
2. `KPI & Performans → Performans Anlık Görüntüleri → Dönem Hesapla` → içinde bulunulan ayın değerlerini hesaplar. **Değerler kendiliğinden hesaplanmaz**; panoda sayı yoksa önce bunu yapın. Aynı ay tekrar hesaplanırsa eski sonucun üzerine yazılır.
3. `KPI & Performans` → Yönetici, Üst Yönetim ve Sıralama sekmeleri; dönem seçiciyle önceki aylar.

### 3.12b Bakım Ekibi (modül açıksa)
Bakım ekibi, bir öğrenciye bakan eğitmenleri belirler. Kurum öğrenci bazlı erişim kısıtını açtırdıysa (teknik ekip yapar), yalnızca ekipteki eğitmenler (ve özel geçiş izni olanlar) öğrencinin hedef, vaka notu, rapor ve BEP gibi **klinik kayıtlarını** görür.
- **Yönetici/koordinatör:** Öğrenciler → öğrenci → **Bakım Ekibi** sekmesi. **Eğitmen ekle** ile eğitmeni, ekip rolünü ve başlangıç tarihini seçin; öğrenci başına tek **birincil** üye olabilir. Satırdaki **Düzenle** ile rol/tarih değiştirilir; **Ekipten çıkar** atamayı bugün itibarıyla bitirir (kayıt silinmez; "Sona erenleri de göster" ile geçmiş görünür).
- **Eğitmen:** menüde **Benim Öğrencilerim** ekibinde olduğunuz öğrencileri listeler. Hesabınız bir eğitmen kaydına bağlı değilse liste boştur (bkz. 3.14).
- **Öğrenci panosu:** "Atanmış eğitmenler" ekibi gösterir. Ekip boşsa seanslarda görev almış eğitmenler **"seanslardan"** etiketiyle çıkar ve **Ekibe ekle** düğmesi ekibe tek tıkla eklemenizi sağlar.
- **Tekrar eden plan:** sorumlu eğitimci öğrencinin ekibinde değilse plan formu "Ekibe ekle" önerir; kabul etmek zorunlu değildir.
- **Dikkat:** kısıt açılmadan önce her eğitmen hesabının eğitmen kaydına bağlı olduğundan ve her öğrencinin ekibinin kurulduğundan emin olun; aksi halde eğitmenler kayıtları aniden göremez.

### 3.12c Anketler ve Veli Geri Bildirimi (modül açıksa)
Velilere anket gönderir, yanıtları soru bazında görürsünüz; velilerin eğitmen/seans puanlarını izlersiniz. Menü: **Öğrenciler → Anketler** ve **Öğrenciler → Veli Geri Bildirimi**.
- **Anket hazırlama:** **Yeni Anket** → başlık, tür, kime yönelik (şimdilik yalnızca **Veli**; personel anketi ileride eklenecek), sorular. Soru türleri: puan (1–5), evet/hayır, çoktan seçmeli (en az iki seçenek), ölçek, serbest metin; **Zorunlu** işaretlenen soru boş bırakılamaz; ↑/↓ ile sıra değişir. Anket **Aktif** olduğu sürece velilere görünür.
- **Düzenleme ve silme:** listede **Düzenle** / **Sil**. **Yanıt gelen anketin soruları değiştirilemez** (başlık, açıklama, aktif/pasif düzenlenir); soruları değiştirmek için yeni anket açın. Yanıtlı anketi silmek onu **pasife alır** (yanıtlar korunur), yanıtsız anket silinir.
- **Sonuçlar:** satıra tıklayın. Yanıt sayısı, her soru için ortalama ve dağılım (kaç kişi hangi puanı/seçeneği işaretledi), yazılı öneriler ve yanıtlayan veli/öğrenci listesi.
- **Veli geri bildirimi:** velilerin bıraktığı yıldız puanı ve yorumlar (veli, eğitmen, tarih). Bir seans seçilerek verilen puan o seansın eğitmenine yazılır ve eğitmenin **KPI veli memnuniyeti** değerini besler; anket yanıtlarındaki puanlar KPI'a girmez.
- **Veli tarafı:** `Veli Portalı → Anketler`'de bekleyen anketleri doldurur (her çocuk için ayrı; aynı anket aynı çocuk için bir kez), `Veli Portalı → Geri Bildirim`'de seans/eğitmen için puan ve yorum bırakır. Veli yalnızca kendi çocuğuyla ilgili anketi yanıtlar ve yalnızca kendi çocuğunun seansını puanlar.

### 3.13 İzin Yönetimi
1. `İzin Yönetimi → İzin Talepleri → Yeni İzin Talebi` → izin alacak eğitmen, izin türü, tarihler, neden.
2. Yönetici ya da koordinatör talep sayfasında etkilenen seansları görür, **Onayla** ya da **Reddet** (red için neden yazılır). **Onaylayan kişi o an giriş yapmış olan kişidir**; formda seçilmez.
3. `İzin Bakiyeleri` → **Bakiye Tanımla** ile eğitmen + izin türü + yıl için yıllık hak girilir; **Hak Güncelle** ile değiştirilir; yıl sonunda **Devir İşlemi**. Bakiye tanımlanmamış eğitmende bakiye kontrolü yapılmaz.
4. `İzin Takvimi` ve `İzin Raporları`.

### 3.14 Eğitmen ve veli hesaplarını bağlama (yönetici)
Eğitmenin ve velinin sisteme kendi adıyla girebilmesi için kartlarına bir **kullanıcı hesabı bağlanır**. Bu iş kullanıcı yönetimi izni gerektirir; kurum yöneticisi yapar.

1. Eğitmen ya da veli kartını açın → **Genel Bakış** → **Kullanıcı hesabı** bölümü.
2. Seçenekler:
   - **Yeni kullanıcı oluştur:** kullanıcı adı (e-posta önerilir), ad soyad ve **rol**. Veli için **Veli (portal)** rolü önceden seçilidir. Hesap açılır ve karta bağlanır.
   - **Mevcut kullanıcıyı bağla:** kişinin hesabı zaten açıldıysa onu seçin.
   - **Bağlantıyı kaldır:** yalnızca bağ kalkar; hesap silinmez.
3. Yeni hesapta **geçici şifre bir kez gösterilir** (**Kopyala** düğmesi var). Pencereyi kapatınca bir daha görünmez. Şifreyi kişiye güvenli bir yoldan iletin: yüz yüze, telefonla ya da SMS ile; kullanıcı adıyla aynı mesajda göndermeyin. Kişi ilk girişte şifresini değiştirmek zorundadır.

Kurallar:
- Bir hesap en fazla bir eğitmen ve en fazla bir veli kaydına bağlanır.
- Hesabı bağlanmamış eğitmen **seans notu yazamaz** ve **BEP onaylayamaz**.
- Veli için ikinci adım: veli kartı → **Portal Erişimi** → çocuk için **Erişim Aç** (bkz. 3.15). "Erişim Aç" tek başına hesap açmaz; hesap yoksa sarı uyarı çıkar.
- Veli hesabına verilen rol portal iznini içermiyorsa sistem hesabı açmaz.

### 3.15 Veli Portalı
Veliler ayrı bir arayüz görür: `Veli Portalı` menüsü (Özet, Çocuklarım, Bildirimler; anket modülü açıksa Anketler ve Geri Bildirim).
1. `Özet` → yaklaşan seans, okunmamış bildirimler, paket bakiyesi, aktif hedef sayısı.
2. `Çocuklarım` → çocuğa tıklayın → **Seanslar, BEP Özeti, Hedefler, Paketler, Belgeler, Toplantılar** sekmeleri. **BEP Özeti** yalnızca kurumun onayladığı ve veliye açtığı planı gösterir (sürüm, onay tarihi, geçerlilik).
3. `Bildirimler` → veliye iletilenler.
   `Anketler` → kurumun gönderdiği, henüz yanıtlanmamış anketler (çocuk seçilerek doldurulur); `Geri Bildirim` → bir seans/eğitmen için puan ve yorum, gönderilenlerin listesi (bkz. 3.12c).
4. Veli yalnızca kendi çocuklarının verisini ve yalnızca kurumun açtığı bölümleri görür. Kurum her çocuk için ayrı ayrı şu kutuları açar: **Oturumlar** (seanslar ve veliye görünür notlar), **Devam**, **Raporlar** (yalnızca kesinleşmiş gelişim raporları), **BEP/IEP** (yalnızca onaylı ve veliye açılmış plan), **Finans** (paketler), **Kamera**.
5. Grup seansında veli yalnızca kendi çocuğuna bağlanmış notları görür; diğer çocuklar için yazılanlar ve iç notlar görünmez.

---

## 4. Ortak Kavramlar

### Referans Veriler
"Seans tipi", "aday durumu", "ödeme yöntemi" gibi listeler sabit değildir; `Platform Yönetimi → Referans Veriler` ekranından yönetilir.

> ⚠️ Sistemle gelen değerler tüm kurumlarda ortaktır: düzenlenemez, yalnızca kurumunuz için **pasifleştirilir**. Kendi eklediğiniz değerler de kullanıldıysa **silinmez**, pasifleştirilir. Böylece geçmiş veri bozulmaz.

### Silinen kayıtlar
Çoğu kayıt "sil" dediğinizde kalıcı olarak silinmez, yalnızca listelerden kalkar. Ödeme, fatura, kredi hareketi, iade, imzalı sözleşme ve verilmiş rıza ise hiç silinmez.

### Dil
Arayüz şu an Türkçedir. Altyapı başka dilleri destekleyecek şekilde kurulmuştur, ancak İngilizce arayüz çevirisi henüz eklenmemiştir.

### Bildirimler
- `Bildirimler → Gelen Kutusu` → size gelen bildirimler.
- `Bildirimler → Şablonlar` → yöneticinin bildirim şablonları tanımladığı yer.
- `Bildirimler → Bildirim Tercihleri` → kendi bildirim kanallarınız.
- **Şu an e-posta ve SMS gönderilmiyor**, sistem olaylarından (ör. "seans yarın") otomatik bildirim de üretilmiyor. Şablonlar ileride kullanılmak üzere hazırlanabilir.

### İşlem geçmişi
Önemli işlemler (öğrenci oluşturma, sözleşme imzalama, ödeme, izin onayı, not düzenleme vb.) otomatik olarak kayıt altına alınır. Kimin ne zaman ne yaptığı geriye dönük sorgulanabilir.

---

## 5. Tipik İş Akışı — "Aday → Aktif Öğrenci" Örneği

1. **Sekreter:** `CRM → Adaylar → Aday Ekle` ile aday kaydı açar.
2. **CRM ekibi:** Aktivite kaydeder, görüşme yapar, pipeline'da ilerletir.
3. **Değerlendirme ekibi:** `Değerlendirme → Oturumlar → Oturum Oluştur` ile değerlendirme planlar, formu doldurur.
4. **CRM ekibi:** Aday detayında **Öğrenciye Dönüştür** ile öğrenci ve veli kaydını aday bilgilerinden açar.
5. **Sekreter:** `Öğrenciler → öğrenci kartı → Programlar → Kayıtlara Git → Kayıt Oluştur` ile öğrenciyi aldığı programa ekler.
6. **Koordinatör:** Sözleşmeyi hazırlatıp imzalatır, rızaları alır (öğrenci kartı → Rızalar).
7. **Muhasebe:** Paket satışı ve ilk tahsilat.
8. **Planlamacı:** Haftalık seansları planlar (Tekrarlayan Programlar veya tek tek Seans Oluştur).
9. **BEP sorumlusu:** BEP oluşturur, hedefler ekler; onaylayan kişi kendi hesabıyla onaylar.
10. **Yönetici:** Veliye portal hesabı açar ve çocuk için portal erişimini verir.
11. **Eğitimci:** Seansı yapar, yoklama alır, hedef ilerlemesini girer, veliye görünür not yazar, seansı tamamlar.
12. **Veli:** Portaldan seansları, notları, onaylı BEP'i ve kesinleşmiş raporları izler.

---

## 6. Sıkça Karşılaşılan Durumlar

| Durum | Yapılacak |
|---|---|
| Menü görünmüyor | Rolünüzde ilgili izin olmayabilir; yöneticinize sorun. Kamp, Danışmanlık, Kamera, KPI menüleri ayrıca modül kapalıysa görünmez. |
| "Eğitimciler" menüsü görünmüyor | Bu menü bugün kullanıcı listesini görme iznini de istiyor; yöneticiniz rolünüze ekleyebilir. |
| "Yetkiniz yok" sayfası çıkıyor | İzin eksik. |
| İlk girişte başka sayfa açılmıyor | Geçici şifreyle girdiniz; önce şifrenizi değiştirin. |
| Şifremi unuttum, e-posta gelmedi | E-posta şu an gönderilmiyor. Kurum yöneticinize başvurun; yönetici Kullanıcılar → kullanıcı → **Şifreyi Sıfırla** ile yeni geçici şifre verir. |
| Seans notu yazarken "eğitmen kaydına bağlı değil" uyarısı | Yönetici, eğitmen kartı → Kullanıcı hesabı bölümünden hesabınızı bağlamalı. |
| BEP'i onaylarken aynı uyarı | Onaylayan kişinin de eğitmen kaydı olmalı ve hesabına bağlı olmalı. |
| Grup seansında veliye görünür not kaydedilmiyor | Notun hangi öğrenci için olduğunu seçin. |
| Veli seans notunu göremiyor | Not "Veliye Görünür" mü, doğru öğrenciye mi bağlı, velinin "Oturumlar" kutusu açık mı? |
| Veli gelişim raporunu göremiyor | Rapor **Kesinleştir** ile kesinleştirildi mi, velinin "Raporlar" kutusu açık mı? |
| Bir referans değeri düzenlenemiyor | Sistemle gelen ortak bir değer; yalnızca pasifleştirilebilir. Kendi değerinizi ekleyin. |
| Bir referans değeri silinmiyor | Zaten kullanımda. "Pasifleştir" seçeneğini kullanın. |
| Fatura iptal edilemiyor | Gerekçe yazın. Fatura ödenmişse önce iade yapın. |
| Yanlış ödeme girildi | Silmeyin; iade ya da düzeltme kaydı oluşturun. |
| İmzalı sözleşmede değişiklik gerekiyor | Feshedip yeni sözleşme açın. Yalnızca taslak sözleşme düzenlenir. |
| Akademik dönem silinmiyor | Güncel dönemse önce başka dönemi güncel yapın; BEP bağlıysa silinemez. |
| Veli portalda göremiyor | Veli öğrenciye bağlı mı, kullanıcı hesabı açık mı, portal erişimi açık mı, kontrol edin. |
| Tekrar eden plan tatil gününe seans üretti | Tatil kaydı plan üretilmeden **önce** girilmeliydi. Kaydı eklerken **Bu seansları iptal et**'i işaretleyin; işaretlemediyseniz o günün seansını Toplu İptal / **İptal Et** ile kapatın. |
| Bir tarih "tatil/kapalı gün" diye atlandı ama seans gerekiyor | `Seans Planlama → Takvim → Tatil ve Kapalı Günler`'den kaydı silin (ya da türünü *Etkinlik* olarak yeniden girin), sonra planı yeniden **Seansları Oluştur** ile çalıştırın. |
| Faturaya indirim eklenemiyor | Fatura taslak olmalı ve toplam indirim ara toplamı aşmamalı. Kesilmiş faturaya indirim eklenmez ve kaldırılmaz. Taslakta yanlış indirimi **Kaldır** ile geri alın. |
| Toplantıya sonuç eklenemiyor / düzenlenemiyor | Toplantı iptal edilmişse kapalıdır (tamamlanmış toplantıda serbesttir). `Toplantı sonucu` iznini de kontrol edin. |
| Velinin BEP Özeti boş | Plan **Onaylandı/Aktif** ve "Veli Görüntülüyor" açık mı, velinin **BEP/IEP** kutusu açık mı? Revize edilen plan yeniden onaylanana kadar gizlenir. |
| Seans hakkı düşmedi | Yoklamada "Geldi" seçili mi, öğrencinin seansın programına bağlı ve hakkı kalan paketi var mı, kontrol edin (8.5). |
| KPI panosu boş | `KPI & Performans → Performans Anlık Görüntüleri → Dönem Hesapla`. |
| "Bu kullanıcı adı alınmış" uyarısı | Kullanıcı adı başka bir kurumda da kullanılıyor olabilir. E-posta adresi kullanın. |

---

## 7. Yöneticiler İçin — Yeni Kurum Devreye Alma

Adım adım kurulum planı, önerilen roller, hesap bağlama ve müşteriden istenecek bilgiler tablosu: `docs/musteri/KURULUM_KILAVUZU.md` (Bölüm B).

Kısa sıra: kurum ayarları ve kampüsler → referans verileri gözden geçir → roller → odalar, programlar, hizmetler, paketler → akademik dönem → eğitmen kayıtları ve hesapları (BEP onaylayacak koordinatör dahil) → diğer personel → sözleşme ve rıza şablonları → izin bakiyeleri → öğrenciler, veliler, kayıtlar, paketler → tekrarlayan programlar → veli portal hesapları → bir öğrenciyle uçtan uca deneme.

---

## 8. Kavramsal Model — Program, Hizmet, Seans İlişkisi

Bu bölüm en çok karıştırılan konuyu netleştirir: "Program" sözcüğü sistemde **üç ayrı şeyi** anlatır.

### 8.1 Üç farklı "Program"

| Kavram | Ne demek? | Örnek |
|---|---|---|
| **Program** | Kurumun sunduğu hizmetlerden biri. Öğrenciye özel değildir; bir kere tanımlanır. | "Erken Çocukluk Terapi Programı", "Hareket ve Spor" |
| **Hizmet** | Programın içindeki seans türleri. Varsayılan süre ve haftalık sıklık burada tanımlanır. | "Erken Çocukluk Programı" içinde: Dil ve Konuşma Terapisi (haftada 2, 45 dk), Duyu Bütünleme (haftada 1, 60 dk) |
| **Öğrencinin programı** | Bir öğrencinin bir programa eklenmesi. | "Ayşe → Erken Çocukluk, 01.09.2026'dan beri, aktif" |

> **Benzetme:** Program = reçete şablonu, Hizmet = reçetedeki ilaçlar, Öğrencinin programı = reçetenin Ayşe'ye yazılmış kopyası.

### 8.2 Tam hiyerarşi

```
Kurum
   │
   ├── Program  ("Erken Çocukluk Terapi Programı")
   │     ├── Hizmet  ("Dil ve Konuşma Terapisi — haftada 2, 45 dk")
   │     ├── Hizmet  ("Duyu Bütünleme — haftada 1, 60 dk")
   │     └── Hizmet  ("Oyun Terapisi — haftada 1, 45 dk")
   │
   └── Öğrenci (Ayşe)
         │
         └── Kayıt  — Ayşe'nin kurumdaki dosyası (01.09.2026'dan beri aktif)
               │
               └── Öğrencinin programı  ("Ayşe → Erken Çocukluk Programı")
                     │
                     └── Tekrar Eden Plan
                           "Her Salı 10:00, 45 dk, Oda 3, Pınar Öğretmen,
                            Dil ve Konuşma Terapisi"
                                 │
                                 └── Seans — takvimdeki somut satır
                                       07.11.2026 Salı 10:00
                                       ├── Katılımcı     → Ayşe
                                       ├── Eğitimci      → Pınar Öğretmen
                                       ├── Seans Hedefi  → BEP hedefi
                                       ├── Yoklama       → Geldi / Gelmedi
                                       └── Seans Notu    → "Bugün 18 sözcük..."
```

### 8.3 Her katmanın tek cümlelik özeti

- **Kayıt** — Öğrencinin kurumdaki **dosyası**. "Bu çocuk kurumumuzda aktif mi, ne zaman geldi, ne zaman ayrıldı?" sorusunu cevaplar. Bir öğrencinin normalde **tek açık kaydı** olur; aldığı bütün programlar bu kaydın içinde durur.
  - Öğrenciyi programa eklemek için `Öğrenciler → öğrenci kartı → Programlar → Kayıtlara Git → Kayıt Oluştur` kullanılır. Öğrencinin açık kaydı yoksa kayıt açılır ve program eklenir; varsa yeni kayıt açılmaz, program mevcut kayda eklenir. Kayıt detayındaki **Program Ata** da aynı işi yapar.
  - Öğrenci kurumdan ayrılınca kayıt **Kaydı Sonlandır** ile kapatılır.
- **Program** — Kurumun sunduğu hizmetlerden biri. Tüm öğrenciler için ortaktır, bir kere tanımlanır.
- **Hizmet** — Programın parçaları. Varsayılan süre ve haftalık sıklık burada tanımlanır.
- **Öğrencinin programı** — Öğrencinin hangi programlarda olduğu. **Bir öğrencinin birden fazla programı olabilir** (ör. hem Terapi hem Hareket ve Spor). Her birinin kendi başlangıç ve bitiş tarihi ve durumu (Aktif, Duraklatıldı, Tamamlandı, İptal) vardır.
- **Tekrar Eden Plan** — "Her Salı 10:00" gibi bir **tekrarlama kuralı**. Tek başına seans değildir; sistem bu kuraldan somut seansları **üretir**. Planda hangi hizmetin verileceği ve hangi eğitimcinin gireceği de tutulur ve üretilen her seansa aktarılır.
- **Seans** — Takvimdeki somut satır: belirli gün, saat, oda ve hizmet. Bireysel veya grup olabilir.
- **Katılımcı** — Seansa giren öğrenci(ler). Grup seansında birden fazla.
- **Seans eğitimcisi** — Seansı yürüten eğitimci(ler). Sorumlu eğitimcinin yanında yardımcı, gözlemci veya süpervizör de eklenebilir.
- **Yoklama** — Öğrenci geldi mi? Her öğrenci ve seans için bir kayıt.
- **Seans Hedefi** — "Bu seansta hangi BEP hedefleri üzerinde çalışıldı?" Seans ile öğrencinin hedefi arasındaki köprü.
- **Seans Notu** — Eğitimcinin notu. **Veliye Görünür** işaretliyse veli portalında, çocuğun **Seanslar** sekmesinde ilgili seansın altında görünür (Seanslar bölümü kurum tarafından o veliye açıksa). Her veliye görünür not bir öğrenciye bağlanır ve yalnızca o öğrencinin velilerine gösterilir (grup seansında öğrenciyi seçmeniz gerekir; öğrencisiz not iç nottur). Not sonradan düzenlenirse velide **düzenlendi** yazar; görünürlük kapatılırsa not portaldan kalkar.
- **Telafi Talebi** — Kaçırılan seansın telafisi.

### 8.4 Program ≠ BEP (çok karıştırılır)

| Program / Öğrencinin programı | BEP (Bireysel Eğitim Planı) |
|---|---|
| Kurumun verdiği hizmetin **ticari ve operasyonel** tanımı. "Hangi hizmet?" | Öğrencinin **eğitsel** hedef belgesi. "Hangi beceriler?" |
| Finans ve planlama tarafı | Eğitim tarafı |
| Hizmet → Dil ve Konuşma Terapisi (**hizmet türü**) | Öğrenci Hedefi → "15 dk grup ortamında oturabilme" (**beceri**) |
| Onay akışı yok | Onay akışı var: Taslak → İnceleme Bekliyor → Onaylandı → Aktif → Revize Edildi → Kapatıldı |

**Köprü:** Seans sırasında hangi BEP hedefleri üzerinde çalışıldığı işaretlenir ve ilerleme kaydedilir. Yani **program seansı yapılırken BEP hedefi işlenir**; iki dünya burada buluşur.

### 8.5 Finansla bağlantı

- **Seans süresi hizmetten gelir.** Her hizmetin bir **seans süresi** vardır (ör. Masa tenisi 60 dk, Bireysel eğitim 45 dk); hizmet tanımlarken zorunludur. Hizmetli seansta süre elle girilmez: "kaç seans" seçilir, süre = seans sayısı × hizmetin seans süresi. Farklı süreli bir ders gerekiyorsa (ör. 30 dk uyum seansı) ayrı bir hizmet tanımlayın. Hizmetin süresi sonradan değişirse önceden planlanmış seanslar eski süreleriyle kalır.
- Öğrenciye bir **paket** satılır (ör. "20 seanslık Dil ve Konuşma paketi"). Paket bir programa bağlıdır; isterseniz programın tek bir **hizmetine** de bağlanır (ör. Spor programında yalnızca "Masa tenisi").
- Seans **tamamlanınca**, yoklamada "Geldi", "Geç geldi" veya "Erken ayrıldı" olan her öğrencinin paketinden **seans sayısı kadar** hak otomatik düşer (2 seanslık bir ders 2 hak düşürür).
  - **Hangi paket:** öğrencinin, seansın hizmetinin programındaki aktif paketleri. Önce **o hizmete bağlı** paket, sonra programın tüm hizmetlerine geçen paket kullanılır; aynı türde birden fazla varsa süresi en önce dolan. Bir pakette yeterli hak yoksa kalanı sıradaki paketten düşer.
  - **Düşmeyen durumlar:** seans bir hizmete bağlı değil, yoklama alınmamış, öğrenci gelmemiş veya mazeretli, seans "Gelmedi" olarak işaretlenmiş ya da öğrencinin bu hizmete uygun, hakkı kalan paketi yok. Seans detayında her öğrencinin yanında "N seans hakkı düşüldü", hak yetmediyse "N / M seans hakkı düşüldü" ya da "Seans hakkı düşülmedi" yazar.
  - **Planlama paketi kontrol etmez:** 8 haklık pakete 9 seans planlanabilir; 9. seans tamamlanınca hak düşmez ve seans detayında bu görünür.
  - **Sıra önemli:** önce yoklama, sonra **Tamamla**. Tamamladıktan sonra alınan yoklama hak düşürmez; bu durumda Kredi Defteri'nden elle düşün.
- Özetle: **Program = ne sattığımız, Seans = ne verdiğimiz, Kredi Defteri = sayaç**.

### 8.6 Somut örnek — "Ayşe"

1. **CRM:** Aday kaydı, **Öğrenciye Dönüştür** ile Ayşe'nin öğrenci kaydına dönüştürüldü.
2. **Programa ekleme:** `Öğrenciler → öğrenci kartı → Programlar → Kayıtlara Git → Kayıt Oluştur` ile Ayşe "Erken Çocukluk Programı"na eklendi. Ayşe'nin kurumda dosyası olmadığı için kayıt da açıldı (01.09.2026).
3. **Finans:** Ayşe'ye "40 Seanslık Erken Çocukluk Paketi" satıldı (paket bu programa bağlı).
4. **Planlama:** Sekreter haftalık düzeni tanımladı:
   - Her Salı 10:00, 45 dk, Oda 3, Pınar Öğretmen → Dil ve Konuşma Terapisi
   - Her Perşembe 11:00, 60 dk, Oda 1, Ali Öğretmen → Duyu Bütünleme
5. Sistem bu planlardan somut **seanslar** üretti.
   > Not: `Tekrarlayan Programlar` (sayfa: Tekrar Eden Planlar) formunda öğrenci, program, hizmet, eğitimci ve oda seçilir. Plandan üretilen her seans bu bilgileri taşır. Hizmet, öğrencinin aldığı programın hizmetlerinden biri olmak zorundadır.
6. **BEP:** Koordinatör Ayşe için BEP açtı, hedefleri ekledi ve kendi hesabıyla onayladı (koordinatörün eğitmen kaydı hesabına bağlı olduğu için onaylayan olarak o kaydedildi).
7. **Seans günü (07.11.2026 Salı 10:00):** Eğitimci yoklama alır, hangi hedeflere çalıştığını işaretler, not yazar, hedef ilerlemesini girer ve **Tamamla**'ya basar.
8. **Arka planda:** Seans tamamlanınca Ayşe'nin paketinden 1 seans hakkı düşer (seans detayında "1 seans hakkı düşüldü").
9. **Veli portalı:** Not **Veliye Görünür** işaretliyse veli görür. BEP onaylı ve veliye açıksa hedef ilerlemesini de görür.
10. **Sonra:** Ayşe "Hareket ve Spor" programına da başlarsa yine `Kayıt Oluştur` kullanılır; yeni kayıt açılmaz, program Ayşe'nin mevcut kaydına eklenir.

### 8.7 Aynı öğrenci birden fazla programda olabilir mi?

**Evet.** Bir öğrenci aynı anda:
- Erken Çocukluk Programı (aktif)
- Aile Danışmanlığı Programı (aktif)
- Yaz Kampı Programı (tamamlanmış)

şeklinde birden çok programda olabilir. Hepsi öğrencinin tek kaydının içindedir. Her birinin kendi seans düzeni, kendi paketi, kendi geçmişi vardır. **BEP tektir** (öğrenci bazlıdır) ve tüm programlardaki hedefleri kapsar.

---

## 9. Nereden Devam Etmeli?

- **Kurulum (sunucu ve kurum):** `docs/musteri/KURULUM_KILAVUZU.md`
- **Ekranı henüz olmayan işlemler:** `docs/ekransiz-endpointler.md`
- **Tüm dokümanların listesi:** `docs/README.md`
- **Modül bazlı ayrıntı:** sol menüdeki her ana modülün ilk ekranı o modülün panelidir; genel bakış oradan başlar.

---

## 10. Teknik Ek

Bu bölüm kurulum yapan, destek veren veya geliştirici ekip içindir. Son kullanıcının bilmesi gerekmez.

### 10.1 Ekrandaki adlar ve sistemdeki karşılıkları

| Ekranda | Sistemde (tablo / alan) |
|---|---|
| Kurum | `core.corporation` (her iş kaydında `corporation_id`) |
| Kampüs | `core.campus` |
| Program | `education.program` (türü: `program_type` referans verisi) |
| Hizmet | `education.program_service` (`default_duration_minutes`, `default_sessions_per_week`) |
| Kayıt | `education.enrollment` (açık kayıt: `ended_on` boş; durum: `enrollment_status`) |
| Öğrencinin programı | `education.student_program` (`active / paused / completed / cancelled`) |
| Tekrar Eden Plan | `scheduling.recurring_schedule` (`program_service_id`, eğitimciler V35 ile eklendi) |
| Seans | `scheduling.session` (`status`: `scheduled / completed / cancelled / no_show / rescheduled`; hizmet: `program_service_id`) |
| Katılımcı | `scheduling.session_participant` (`student_program_id`) |
| Seans eğitimcisi | `scheduling.session_educator` (`role`: `lead / assistant / observer / supervisor`) |
| Yoklama | `scheduling.attendance` (`present / absent / late / excused / left_early`) |
| Seans Notu, Veliye Görünür | `scheduling.session_note.parent_visible`; bağlı öğrenci `student_id` (V56; grup seansında veliye görünür not için zorunlu, boşsa hiçbir veliye gösterilmez); düzenlendi bilgisi `edited_at`/`edited_by` (V55, yalnızca metin değişince) |
| Notu yazan / düzenleyen | `authored_by` = oturumdaki kullanıcıya bağlı eğitmen (`educators.educator.user_id`, `ActingEducator`); başkasının notunu `session_note:delete` sahibi düzenler |
| BEP onay/red | `education.education_plan_approval`; onaylayan = oturumdaki kullanıcıya bağlı eğitmen (formdan alınmaz) |
| Gelişim raporu | `is_finalized`, `finalized_at` (V47); portal yalnızca kesinleşmişleri döner |
| Fatura iptal gerekçesi | `void_reason` (V46), boş olamaz |
| Eğitmen/veli ↔ kullanıcı | `educators.educator.user_id`, `students.guardian.user_id` (V48, her kullanıcı en fazla bir kayıt) |
| İlk girişte şifre değiştirme | `iam.user_account.must_change_password` (V50), JWT `mcp` |
| Modül görünürlüğü | `core.corporation.settings.modules` (V53), yalnızca `devops/set_modules.py` / `new_tenant.py` yazar |
| Seans Hedefi | `scheduling.session_goal` |
| BEP | `education.education_plan` (`draft → in_review → approved → active → revised → closed`) |
| Paket Tanımı | `finance.package_definition` (`program_id`) |
| Öğrenci Paketi | `finance.student_package` (`active / exhausted / expired / cancelled`) |
| Kredi Defteri | `finance.credit_ledger` (yalnızca ekleme yapılır; bakiye = `delta` toplamı) |

### 10.2 Yetki modeli
- İzin tabanlı rol yönetimi (RBAC): ekranlar ve işlemler `student:create` gibi izin kodlarına bağlıdır, rol adına bakılmaz.
- Yetkisiz istek API'de **403** döner; arayüz bunu "yetkiniz yok" sayfası olarak gösterir.
- Menü öğeleri veritabanından gelir (`iam.menu_item`, `required_permission_id`, `feature_flag` = modül kodu). Sayfası olmayan bir adrese giden menü öğesi arayüzde gizlenir. Platform menü öğeleri (`corporation_id` boş) kurum tarafından değiştirilemez.
- Platform referans değerleri (`ref.ref_value.corporation_id` boş) kurumca düzenlenemez; kurum yalnızca `ref_value_tenant_override` ile kendisi için pasifleştirir. Kurum değeri eklenebilen türler `ref_type.allows_tenant_values = true` olanlardır.
- Platform izinleri (`corporation:create`, `corporation:delete`) hiçbir kurum rolüne atanamaz.

### 10.3 Kurum ayrımı
- Tüm kurumlar aynı veritabanını paylaşır; kurum ayrımı satır düzeyi güvenlikle (RLS) yapılır. Kurum bilgisi olmayan sorgu hiç satır döndürmez.
- Kullanıcı adı **tüm sistemde** benzersizdir (`uq_user_account_username`, V36), çünkü giriş yalnızca kullanıcı adıyla yapılır.

### 10.4 Silme ve işlem geçmişi
- "Silinen" kayıtlar fiziksel olarak silinmez; `deleted_at` doldurulur ve listelerden gizlenir.
- Finansal kayıtlar, imzalı sözleşmeler ve onamlar hiç silinmez; düzeltme ters kayıt veya yeni versiyonla yapılır.
- Önemli değişiklikler veritabanı tetikleyicileriyle `core.audit_log` tablosuna yazılır.

### 10.5 Seans hakkı düşme kuralı (teknik)
- Seans `completed` olduğunda, yoklaması `present / late / left_early` olan her katılımcı için 1 kredi düşülür (`entry_type = consume`, `session_id` dolu).
- Program, katılımcının `student_program_id`'sinden, yoksa seansın `program_service_id`'sinden bulunur. Paket: `package_definition.program_id` bu programa eşit, `active`, süresi dolmamış, bakiyesi ≥ 1; birden fazlaysa `expires_on` en yakın olan.
- Aynı seans için aynı öğrenciye ikinci kez düşülmez.
- Kod: `src/Aynesil.Application/Features/Scheduling/SessionCreditConsumer.cs`.

### 10.6 Daha fazlası
- Mimari: `ARCHITECTURE.md` ve `docs/01…08`
- Veritabanı şeması: `db/`
