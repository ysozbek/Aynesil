// Çalıştır: npm test
// Hata: StatusBadge'in `value` prop'u boolean; Vue verilmeyen boolean prop'u false yapar. Bileşen kipi
// `typeof value === 'boolean'` ile seçtiği için entity/status ile kullanılan her rozet "Pasif" görünüyordu
// (ör. Öğrenci Sözleşmeleri listesinde tüm sözleşmeler).
import { test } from 'node:test'
import assert from 'node:assert/strict'
import { statusBadgeMode } from '../src/components/shared/statusBadgeMode.ts'

test('entity verilince durum kipi; Vue value=false yapsa bile', () => {
  assert.equal(statusBadgeMode({ entity: 'contract', value: false }), 'status')
  assert.equal(statusBadgeMode({ entity: 'contract' }), 'status')
})

test('entity yoksa aktif/pasif kipi', () => {
  assert.equal(statusBadgeMode({ value: true }), 'boolean')
  assert.equal(statusBadgeMode({ value: false }), 'boolean')
})
