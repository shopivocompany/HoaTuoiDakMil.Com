// Chép bộ soạn thảo TinyMCE (bản tự host, giấy phép GPL) vào public/tinymce để web tự phục vụ, không gọi CDN ngoài.
// Chỉ lấy bản nén (.min) cho nhẹ. Kèm gói tiếng Việt (tinymce-i18n, MIT).
import { cpSync, existsSync, rmSync, statSync } from 'node:fs'
const from = 'node_modules/tinymce'
const to = 'public/tinymce'
if (!existsSync(from)) { console.error('Chưa có node_modules/tinymce. Chạy: npm install'); process.exit(1) }
rmSync(to, { recursive: true, force: true })
cpSync(from, to, {
  recursive: true,
  filter: (p) => {
    if (statSync(p).isDirectory()) return true
    const f = p.replace(/\\/g, '/')
    if (/\.(md|txt|json|ts)$/i.test(f)) return /license/i.test(f)
    if (/\.(js|css)$/i.test(f)) return f.includes('.min.')
    return true
  },
})
const vi = 'node_modules/tinymce-i18n/langs8/vi.js'
if (existsSync(vi)) cpSync(vi, to + '/langs/vi.js')
console.log('Đã chép TinyMCE vào public/tinymce')
