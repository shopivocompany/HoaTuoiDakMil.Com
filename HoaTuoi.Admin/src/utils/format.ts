export const fmtDate = (v?: string | null, time = true) => {
  if (!v) return ''
  const d = new Date(v)
  if (isNaN(d.getTime())) return ''
  const p = (n: number) => String(n).padStart(2, '0')
  const s = `${p(d.getDate())}/${p(d.getMonth() + 1)}/${d.getFullYear()}`
  return time ? `${s} ${p(d.getHours())}:${p(d.getMinutes())}` : s
}
export const fmtMoney = (v?: number | null) => (v == null ? '' : v.toLocaleString('vi-VN') + 'đ')
export const fmtNum = (v?: number | null) => (v == null ? '0' : v.toLocaleString('vi-VN'))

/** Tạo đường dẫn thân thiện từ tiếng Việt (giống phía máy chủ) */
export function slugify(s: string): string {
  return s
    .toLowerCase()
    .replace(/đ/g, 'd')
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-+|-+$/g, '')
}

/** Ghép đường dẫn ảnh để xem: ảnh đã tải lên nằm ở /upload/... */
export const img = (p?: string | null) => (p ? (p.startsWith('http') || p.startsWith('/') ? p : '/' + p) : '/img/no-image.svg')
