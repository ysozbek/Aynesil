// StatusBadge iki kipte çalışır: varlık durumu (entity + status) ya da aktif/pasif (value).
// `value` boolean prop'tur; Vue verilmeyen boolean prop'u `false` yapar (undefined değil). Bu yüzden
// kip `value`'nun tipine göre değil, `entity` verilip verilmediğine göre seçilir. Aksi hâlde her durum
// rozeti "Pasif" görünür.
export type StatusBadgeMode = 'status' | 'boolean'

export function statusBadgeMode(props: { entity?: string | null; value?: boolean }): StatusBadgeMode {
  return props.entity ? 'status' : 'boolean'
}
