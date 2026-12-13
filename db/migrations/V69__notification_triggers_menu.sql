-- =============================================================================
-- AyNesil :: V69 — Bildirimler → Tetikleyiciler menüsü yeniden açılır
-- =============================================================================
-- V17 menü kaydını açtı, V31 ekranı olmadığı için kapattı. Artık /notifications/triggers ekranı var:
-- kurum kendi tetikleyicilerini (ör. new_tenant.py'nin açtığı varsayılan seans hatırlatması) durdurup
-- yeniden başlatır (PATCH notification-triggers/{id}/active, izin notification_trigger:manage).
-- Yalnızca platform menü verisi; idempotent.
-- =============================================================================

update iam.menu_item set is_active = true, updated_at = now()
 where code = 'notifications-triggers' and corporation_id is null and not is_active;
