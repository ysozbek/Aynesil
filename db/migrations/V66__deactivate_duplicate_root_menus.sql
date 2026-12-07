-- =============================================================================
-- AyNesil Platform :: Flyway V66 — Mükerrer kök menü öğeleri kapatıldı
-- =============================================================================
-- Sorun: V8'in ilk menü tohumundaki dört kök öğe, sonradan aynı rota için açılan
--   asıl modül gruplarıyla yan yana kenar çubuğunda görünüyordu:
--     bep               (/bep,     "BEP")             ↔ education-plans ("BEP / IEP", 3 alt öğe)
--     leave-management  (/leave,   "İzin Yönetimi")   ↔ leave            (4 alt öğe)
--     camera-management (/cameras, "Kamera Yönetimi") ↔ cameras          (3 alt öğe)
--     camp-management   (/camps,   "Kamp Yönetimi")   ↔ camps            (2 alt öğe)
--   Eski öğelerin alt öğesi yok; tıklanınca grubun ana sayfasını açıyorlardı.
--   İzinsiz olanlar (leave/camera/camp-management) her kullanıcıya görünüyordu.
--
-- Çözüm: V31'deki gibi devre dışı bırakılır (silinmez). Modül bayrakları (V53)
--   satırlarda kalır; zararsız.
-- Idempotent: yalnızca hâlâ aktif olan platform satırlarını günceller.
-- =============================================================================

update iam.menu_item
   set is_active  = false,
       updated_at = now()
 where corporation_id is null
   and parent_id is null
   and code in ('bep', 'leave-management', 'camera-management', 'camp-management')
   and is_active;

do $$
declare
  v_dup text;
begin
  -- Kökte aynı rotaya giden iki aktif platform öğesi kalmamalı.
  select string_agg(route, ', ')
    into v_dup
    from (select route
            from iam.menu_item
           where corporation_id is null and parent_id is null and is_active and route is not null
           group by route
          having count(*) > 1) d;
  if v_dup is not null then
    raise exception 'V66: aynı rotaya giden birden fazla aktif kök menü öğesi var: %', v_dup;
  end if;
end $$;
