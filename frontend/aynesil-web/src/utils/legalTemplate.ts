// Sözleşme/onam şablonlarının görünen adı: kod teknik bir anahtardır, kullanıcıya başlık gösterilir.

interface TemplateLike {
  code: string
  version: number
  /** Liste uçları başlığı hazır verir. */
  title?: string | null
  /** Tekil uçlar çevirileri verir. */
  translations?: { locale: string; title: string }[]
}

/** Şablon başlığı: hazır başlık → istenen dil → tr → ilk çeviri → kod. */
export function templateTitle(tpl: TemplateLike, locale = 'tr'): string {
  if (tpl.title?.trim()) return tpl.title.trim()
  const list = tpl.translations ?? []
  const hit = list.find((x) => x.locale === locale) ?? list.find((x) => x.locale === 'tr') ?? list[0]
  return hit?.title?.trim() || tpl.code
}

/** Açılır liste etiketi: "Kayıt Sözleşmesi (v2)". */
export function templateOptionLabel(tpl: TemplateLike, locale = 'tr'): string {
  return `${templateTitle(tpl, locale)} (v${tpl.version})`
}

/** Sözleşme/rıza kaydının bağlı olduğu şablon: "Başlık v2", başlık yoksa kod; şablon yoksa null. */
export function templateRefLabel(rec: { templateCode?: string | null; templateTitle?: string | null; templateVersion?: number | null }): string | null {
  const name = rec.templateTitle?.trim() || rec.templateCode
  if (!name) return null
  return rec.templateVersion ? `${name} v${rec.templateVersion}` : name
}
