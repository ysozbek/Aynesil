# Akış 5 — Paket satışı → fatura → ödeme → seans hakkı → iade ve iptal

## Bu akış ne anlatıyor?
Kurumun seans paketlerini tanımlamasını, öğrenciye satmasını, fatura kesip ödeme almasını ve öğrencinin "kaç seans hakkı kaldı" bilgisini (kredi) izlemesini anlatır. Para ve hak hareketleri hiç silinmez; hata olursa düzeltme kaydı atılır.

## Kim yapar?
Muhasebe ve Kurum Yöneticisi. Koordinatör Finans menüsünü görmez. Veli, izin verildiyse portalda çocuğunun paketlerini görür.

## Adımlar
1. **Paket tanımla:** `Finans → Paket Kataloğu → Paket Ekle`; ad, fiyat, seans sayısı ve **mutlaka bir program**. Program bağlı değilse seans yapılınca hak düşmez.
2. **Öğrenciye sat:** `Finans → Öğrenci Paketleri → Paket Ata`; öğrenciyi ve paketi seçin. Seans hakları öğrenciye yüklenir. Bu işlem ödeme almaz; ödeme ayrıca girilir.
3. **Fatura hazırla:** `Finans → Faturalar → Fatura Oluştur` (öğrenci, düzenleme ve vade tarihi; fatura taslak açılır); fatura sayfasında satırları ekleyin, gerekiyorsa **İndirim Uygula** ile yüzde ya da sabit tutar indirimi girin (gerekçe zorunlu; ekranda yeni genel toplam önceden görünür), sonra **Faturayı Kes**. Kesilince fatura numarası verilir ve değiştirilemez hale gelir.
4. **Ödemeyi gir:** `Finans → Tahsilatlar → Ödeme Ekle`; öğrenci, (varsa) fatura, yöntem ve tutar. Ödeme "Bekliyor" doğar; paranın geldiğini görünce **Onayla** deyin. Faturaya bağlıysa fatura otomatik "Kısmi Ödeme" ya da "Ödendi" olur.
5. **Seans hakkını izle:** `Finans → Kredi Defteri` her hareketi (Verildi, Tüketildi, İade, Düzeltme, Süresi Doldu) gösterir; kalan hak bu hareketlerin toplamıdır. Seans tamamlanınca hak kendiliğinden düşer (Akış 4). Elle işlem gerekirse **Kredi Ver** (bonus) ya da **Kredi Düzelt** kullanılır.
6. **Hata düzelt:**
   - Yanlış fatura: **İptal Et** (gerekçe yazılır) → "İptal Edildi".
   - Para iadesi: ödemenin sayfasında **İade Et**; tutar ve gerekçe girilir. Talep `Finans → İadeler`'de "Bekliyor" görünür; yetkili **İşleme al** ya da **Başarısız işaretle** der. İadeler silinmez.
   - Paketten vazgeçme: **Paketi İptal Et**.
   - Yanlış hak hareketi: silinmez, **Kredi Düzelt** ile ters kayıt girilir.
7. **İndirim tanımla:** `Burslar` (yüzde ya da sabit tutar) ve `Promosyonlar` (kod, tarih aralığı, aktif/pasif). Bursun satırına tıklayınca **ayrıntısı** açılır; **Düzenle** ile tür, yüzde ya da tutar (ikisinden yalnızca biri), tarihler ve not güncellenir. Başkası aynı bursu arada değiştirdiyse uyarı çıkar, yenileyip tekrar deneyin. Düzenleme **onaylayan kişiyi değiştirmez**; kimin düzenlediği işlem geçmişinde (`audit_log`) durur.

## Dikkat
- **İndirim yalnızca taslak faturaya uygulanır** ve toplam indirim (yüzde + sabit) fatura ara toplamını aşamaz. Fatura kesildikten sonra indirim eklenemez. Yanlış girilen indirim, fatura sayfasındaki **Uygulanan İndirimler** listesinde indirimin yanındaki **Kaldır** ile geri alınır (toplamlar yeniden hesaplanır); bu yalnızca taslakta yapılır, kesilmiş faturada sistem reddeder.
- Ödenmiş fatura doğrudan iptal edilemez: "Önce iade işlemi yapın." Fatura iptal edilirken gerekçe her zaman zorunludur.
- İade yalnızca onaylanmış ödeme için istenebilir ve kalan iade edilebilir tutarı aşamaz.
- **Paketi İptal Et** sadece paketi kapatır; kalan seans haklarını sıfırlamaz ya da para iadesi yapmaz. İadeyi ayrıca yapmalısınız.
- İşleme alınan iadeler ödeme tutarının tamamına ulaşırsa ödeme "İade Edildi" olur; başarısız işaretleme yalnızca iadenin durumunu değiştirir.
- Menüde **Finans → İadeler** açık (sayfa: İade Talepleri). "Finans Raporları" satırı kapalı; rapor bilgisi yalnızca ilgili sayfalarda görünür.
- Menü adları ile sayfa başlıkları bazen farklıdır: **Paket Kataloğu** (sayfa: Paket Tanımları), **Tahsilatlar** (sayfa: Ödemeler), **Kampanyalar** (sayfa: Promosyon Kodları).

## Kendin dene
`demo_a`'da 3 paket tanımı, 8 öğrenci paketi, 8 fatura (taslak, kısmi, ödenmiş, iptal, kesilmiş), 6 ödeme ve 31 hak hareketi var.
1. `muhasebe@demo-a.test` → `Faturalar`: taslakta **Faturayı Kes** (demo'daki bir taslakta "Kardeş indirimi (demo)" %10 indirimi hazırdır; yeni bir indirim eklemeyi, **Kaldır** ile geri almayı ve ara toplamdan büyük sabit indirimin reddedildiğini deneyin); ödenmiş faturada **İptal Et**'i deneyip engeli görün.
2. `Ödemeler`: bekleyen ödemede **Onayla**; bağlı faturanın durumunun değiştiğini izleyin. Onaylı ödemede fazla tutarla **İade Et** deneyin.
3. `Burslar`'da demo bursunun satırına tıklayıp ayrıntıyı görün, **Düzenle** ile yüzdeyi değiştirin. `Finans → Öğrenci Paketleri → Paket Ata`, sonra `Kredi Defteri`'nde yeni "Verildi" satırını görün.
4. `koordinator@demo-a.test` ile girip Finans menüsünün görünmediğini kontrol edin.

Teknik ayrıntılar: [teknik/akis_05_finans_paket_fatura_odeme_kredi.md](teknik/akis_05_finans_paket_fatura_odeme_kredi.md)
