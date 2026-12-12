-- =====================================================================
-- V67 — Seans birimi ve hizmete bağlı paket
--
-- Karar (2026-12-12):
--   • Hizmetin standart seans süresi education.program_service.default_duration_minutes'tır.
--     Hizmete bağlı seansın süresi elle girilmez: bitiş = başlangıç + unit_count × standart süre.
--     Standart dışı süre gerekiyorsa ayrı hizmet tanımlanır (istisna yok).
--   • scheduling.session.unit_count: seansın kaç "seans" sayıldığı. Oluşturulurken saklanır; hizmetin
--     standardı sonradan değişse de geçmiş/planlanmış seans etkilenmez. Kredi bu kadar düşer.
--     Mevcut seanslar 1 sayılır (bugünkü kredi davranışı).
--   • scheduling.recurring_schedule.unit_count: plandan üretilen her seansa kopyalanır.
--   • finance.package_definition.program_service_id (nullable): paket belirli bir hizmete bağlanabilir.
--     Bağlıysa hizmet, paketin programına ait olmalıdır (composite FK); boşsa paket program genelidir.
-- Idempotent.
-- =====================================================================

alter table scheduling.session
  add column if not exists unit_count integer not null default 1 check (unit_count > 0);
comment on column scheduling.session.unit_count is
  'Seansın kaç seans birimi sayıldığı (hizmetin standart süresi × unit_count = süre). Kredi bu kadar düşer.';

alter table scheduling.recurring_schedule
  add column if not exists unit_count integer not null default 1 check (unit_count > 0);
comment on column scheduling.recurring_schedule.unit_count is
  'Plandan üretilen her seansın seans birimi sayısı; session.unit_count''a kopyalanır.';

comment on column education.program_service.default_duration_minutes is
  'Hizmetin standart seans süresi (dk). Hizmete bağlı seansın süresi buradan hesaplanır; uygulamada zorunlu.';

-- Paket → hizmet. Hizmet paketin programına ait olmalı: (corporation_id, program_id, program_service_id).
create unique index if not exists uq_program_service_corp_program_id
  on education.program_service (corporation_id, program_id, id);

alter table finance.package_definition add column if not exists program_service_id uuid;
comment on column finance.package_definition.program_service_id is
  'Paket yalnızca bu hizmetin seanslarında kullanılır. NULL = programın tüm hizmetleri.';

do $$
begin
  if not exists (select 1 from pg_constraint where conname = 'fk_package_definition_program_service_tnt'
                    and conrelid = 'finance.package_definition'::regclass) then
    alter table finance.package_definition
      add constraint fk_package_definition_program_service_tnt
      foreign key (corporation_id, program_id, program_service_id)
      references education.program_service (corporation_id, program_id, id) on delete no action;
  end if;
  if not exists (select 1 from pg_constraint where conname = 'chk_package_definition_service_needs_program'
                    and conrelid = 'finance.package_definition'::regclass) then
    alter table finance.package_definition
      add constraint chk_package_definition_service_needs_program
      check (program_service_id is null or program_id is not null);
  end if;
end $$;
