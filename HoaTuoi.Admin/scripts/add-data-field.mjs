// Gắn data-field cho ô nhập có v-model để khi API báo lỗi một trường, trang tô đỏ đúng ô (utils/fieldErrors.ts).
// v-model="m.price" -> data-field="price";  v-model="vals[s.key]" -> :data-field="s.key".
// Chạy lại an toàn (bỏ qua ô đã có data-field):  node scripts/add-data-field.mjs
import { readFileSync, writeFileSync, readdirSync, statSync } from 'node:fs'
import { join } from 'node:path'

const files = []
const walk = (d) => readdirSync(d).forEach((f) => { const p = join(d, f); statSync(p).isDirectory() ? walk(p) : p.endsWith('.vue') && files.push(p) })
walk('src')
let total = 0
for (const f of files) {
  const src = readFileSync(f, 'utf8')
  const out = src.replace(/<(input|select|textarea|ImagePicker|RichEditor|Toggle)\b([^>]*?)\bv-model(?:\.\w+)*="([^"]+)"/g, (m, tag, before, expr) => {
    if (/data-field/.test(m)) return m
    const dyn = expr.match(/^\w+\[(.+)\]$/)
    const name = expr.split('.').pop()
    const attr = dyn ? `:data-field="${dyn[1]}"` : /^\w+$/.test(name) ? `data-field="${name}"` : ''
    if (!attr) return m
    total++
    return `<${tag}${before}${attr} v-model${m.slice(m.indexOf('v-model') + 7)}`
  })
  if (out !== src) writeFileSync(f, out)
}
console.log('Đã gắn data-field cho', total, 'ô')
