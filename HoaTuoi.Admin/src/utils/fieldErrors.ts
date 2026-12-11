// =====================================================================
// ĐÁNH DẤU Ô NHẬP BỊ LỖI (dùng chung, gọi tự động trong axios interceptor)
// API trả 400 kèm { errors: { "values.ADMIN_IDLE_TIMEOUT_MIN": ["..."], "FullName": ["..."] } }.
// Hàm tìm ô có data-field (hoặc name) trùng phần cuối của khóa (không phân biệt hoa thường),
// viền đỏ + dòng lỗi ngay dưới ô, cuộn tới ô lỗi đầu tiên. Gõ / chọn lại thì dấu lỗi của ô đó tự mất.
// Ô nhập có v-model được gắn data-field theo tên trường (scripts/add-data-field.mjs); ô đặc biệt gắn tay.
// Tên ô trong câu thông báo: data-label, aria-label, hoặc nhãn <label> gần nhất.
// =====================================================================

const STYLE_ID = 'ht-field-error-style'
const ERR = 'data-ht-error'   // thuộc tính (không dùng class: thư viện giao diện như Vuestic tự vẽ lại class khi ô nhận focus)
const MSG = 'ht-field-error-msg'

function ensureStyle() {
  if (document.getElementById(STYLE_ID)) return
  const st = document.createElement('style')
  st.id = STYLE_ID
  st.textContent = `[${ERR}]{outline:2px solid #ef4444!important;outline-offset:1px;border-color:#ef4444!important;border-radius:6px}
.${MSG}{color:#ef4444;font-size:12px;line-height:1.3;margin-top:4px;flex-basis:100%}`
  document.head.appendChild(st)
}

/** "$.values.ADMIN_IDLE_TIMEOUT_MIN" -> "admin_idle_timeout_min"; "Items[0].Price" -> "price" */
const lastPart = (key: string) => (key.split(/[.[\]$]/).filter(Boolean).pop() || '').toLowerCase()

const isVisible = (el: HTMLElement) => el.getClientRects().length > 0

function findField(key: string): HTMLElement | null {
  const want = lastPart(key)
  if (!want) return null
  const els = document.querySelectorAll<HTMLElement>('[data-field],[name]')
  for (const el of Array.from(els)) {
    const f = (el.dataset.field || el.getAttribute('name') || '').toLowerCase()
    if ((f === want || lastPart(f) === want) && isVisible(el)) return el
  }
  return null
}

function labelOf(el: HTMLElement): string {
  const own = el.dataset.label || el.getAttribute('aria-label') || el.getAttribute('placeholder') || ''
  if (el.dataset.label || el.getAttribute('aria-label')) return own.trim()
  if (el.id) {
    const l = document.querySelector(`label[for="${CSS.escape(el.id)}"]`)
    if (l?.textContent) return clean(l.textContent)
  }
  // Nhãn trong khối bao quanh gần nhất (đi lên tối đa 4 cấp)
  let p: HTMLElement | null = el.parentElement
  for (let i = 0; i < 4 && p; i++, p = p.parentElement) {
    const l = p.querySelector('label, [data-label-for]')
    if (l && !l.contains(el) && l.textContent?.trim()) return clean(l.textContent)
    if (l && l.contains(el)) {
      const t = Array.from(l.childNodes).filter((n) => n.nodeType === 3).map((n) => n.textContent).join(' ')
      if (t.trim()) return clean(t)
    }
  }
  return own.trim()
}
const clean = (t: string) => t.replace(/\*/g, '').replace(/\s+/g, ' ').trim().slice(0, 60)

/** Xóa mọi dấu lỗi đang hiện. */
export function clearFieldErrors() {
  document.querySelectorAll('[' + ERR + ']').forEach((e) => e.removeAttribute(ERR))
  document.querySelectorAll('.' + MSG).forEach((e) => e.remove())
}

/**
 * Đánh dấu các ô lỗi. Trả câu thông báo "Vui lòng kiểm tra lại: A, B." nếu tìm thấy ít nhất 1 ô, không thì null.
 */
export function applyFieldErrors(errors?: Record<string, string[] | string> | null): string | null {
  clearFieldErrors()
  if (!errors || typeof errors !== 'object' || typeof document === 'undefined') return null
  ensureStyle()
  const labels: string[] = []
  let first: HTMLElement | null = null
  for (const [key, raw] of Object.entries(errors)) {
    const el = findField(key)
    if (!el) continue
    const msgs = Array.isArray(raw) ? raw : [String(raw)]
    const input = el.matches('input,select,textarea') ? el : (el.querySelector<HTMLElement>('input,select,textarea') ?? el)
    el.setAttribute(ERR, '')
    const p = document.createElement('p')
    p.className = MSG
    p.textContent = msgs[0] || 'Vui lòng kiểm tra ô này.'
    // Ô nằm trong 1 hàng (ô + đơn vị) thì đặt dòng lỗi dưới cả hàng
    const parent = el.parentElement
    const anchor = parent && getComputedStyle(parent).display.includes('flex') && getComputedStyle(parent).flexDirection.startsWith('row')
      && parent.children.length <= 3 ? parent : el
    anchor.insertAdjacentElement('afterend', p)
    const off = () => { el.removeAttribute(ERR); p.remove() }
    input.addEventListener('input', off, { once: true })
    input.addEventListener('change', off, { once: true })
    const label = labelOf(el)
    if (label && !labels.includes(label)) labels.push(label)
    first ??= input
  }
  if (!first) return null
  const target = first as HTMLElement
  target.scrollIntoView({ behavior: 'smooth', block: 'center' })
  try { target.focus({ preventScroll: true }) } catch { /* ô không nhận focus */ }
  return labels.length ? `Vui lòng kiểm tra lại: ${labels.join(', ')}.` : 'Vui lòng kiểm tra lại các ô được đánh dấu đỏ.'
}

/**
 * Gọi trong interceptor lỗi của axios: tô đỏ ô lỗi; nếu thông báo của API chỉ là câu chung chung
 * thì thay bằng câu nêu đúng tên ô (mọi trang đang hiện error.response.data.message sẽ hiện câu mới).
 */
export function handleValidationError(error: any) {
  const data = error?.response?.data
  if (!data?.errors || ![400, 409].includes(error?.response?.status)) return
  const msg = applyFieldErrors(data.errors)
  if (msg && (!data.message || /^(Vui lòng kiểm tra lại|Thiếu thông tin|Dữ liệu gửi lên|Dữ liệu không)/.test(data.message))) data.message = msg
}

/**
 * KIỂM TRA TRƯỚC KHI GỬI (02/12/2026): thay cho nút bị làm mờ không rõ lý do.
 * checks = { tên ô (data-field): câu lỗi khi sai, hoặc false/null/'' khi đúng }.
 * Có ô sai: tô đỏ, ghi lý do dưới ô, cuộn tới ô đầu tiên và trả về câu thông báo; tất cả đúng: trả null.
 * Ví dụ: const err = checkFields({ amount: !amount && 'Nhập số tiền.' }); if (err) return toast(err)
 */
export function checkFields(checks: Record<string, string | false | null | undefined | 0>): string | null {
  const bad: Record<string, string[]> = {}
  for (const [k, v] of Object.entries(checks)) if (v) bad[k] = [String(v)]
  if (!Object.keys(bad).length) { clearFieldErrors(); return null }
  const keys = Object.keys(bad), m = applyFieldErrors(bad)
  return keys.length === 1 ? bad[keys[0]][0] : m || bad[keys[0]][0]
}

/**
 * Dùng thẳng trong nút: @click="guard({ amount: !amount && 'Nhập số tiền.' }) && save()".
 * Sai thì tô đỏ ô + cuộn tới; không tìm thấy ô nào trên trang thì hiện hộp thông báo. Đúng hết trả true.
 */
export function guard(checks: Record<string, string | false | null | undefined | 0>): boolean {
  const m = checkFields(checks)
  if (!m) return true
  if (typeof document !== 'undefined' && !document.querySelector('[' + ERR + ']')) window.alert(m)
  return false
}

/** Bỏ dấu lỗi của 1 ô (dùng cho khối không phải ô nhập, ví dụ danh sách sản phẩm vừa được chọn). */
export function clearFieldError(key: string) {
  const el = findField(key)
  if (!el) return
  el.removeAttribute(ERR)
  const next = el.nextElementSibling ?? el.parentElement?.nextElementSibling
  if (next?.classList.contains(MSG)) next.remove()
}
