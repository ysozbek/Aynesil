import { reactive } from 'vue'
import { useRefDataStore } from '@/stores/refdata.store'

/**
 * Referans kodlarını (ör. typeCode: 'developmental') kullanıcı diline çevirir.
 * Pasif değerler de yüklenir: geçmiş kayıtlar pasifleştirilmiş bir koda bağlı olabilir.
 * Etiket henüz yüklenmediyse ya da bulunamazsa kodun kendisi döner.
 *
 *   const { refLabel } = useRefLabels(['ASSESSMENT_TYPE'])
 *   refLabel('ASSESSMENT_TYPE', tpl.typeCode)   // → "Gelişimsel"
 */
export function useRefLabels(typeCodes: string[]) {
  const store = useRefDataStore()
  const maps = reactive<Record<string, Record<string, string>>>({})

  for (const type of typeCodes) {
    store.getValues(type, false).then((values) => {
      maps[type] = Object.fromEntries(values.map((v) => [v.code, v.label]))
    })
  }

  function refLabel(type: string, code: string | null | undefined): string {
    if (!code) return '—'
    return maps[type]?.[code] ?? code
  }

  return { refLabel }
}
