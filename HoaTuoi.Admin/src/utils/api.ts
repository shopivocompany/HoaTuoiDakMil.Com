// Gọi API quản trị (/api/admin/...). Tự gắn mã đăng nhập (JWT), tự về trang đăng nhập khi hết phiên.
import axios from 'axios'
import { useToastStore } from '@/stores/toastStore'
import { handleValidationError, clearFieldErrors } from './fieldErrors'

export const TOKEN_KEY = 'htdm_admin_token'

export interface ApiResult<T = any> { success: boolean; message: string; data: T; errorCode?: string }

const http = axios.create({ baseURL: '/api/admin', timeout: 60000 })

http.interceptors.request.use((cfg) => {
  if (cfg.method !== 'get') clearFieldErrors()   // gửi lại thì xóa dấu lỗi cũ
  const t = localStorage.getItem(TOKEN_KEY)
  if (t) cfg.headers.Authorization = `Bearer ${t}`
  return cfg
})

http.interceptors.response.use(
  (r) => r.data,
  (err) => {
    handleValidationError(err)   // tô đỏ ô nhập bị lỗi (lỗi 400/409 có kèm tên ô)
    const status = err.response?.status
    const url: string = err.config?.url ?? ''
    if (status === 401 && !url.includes('auth/login')) {
      localStorage.removeItem(TOKEN_KEY)
      window.location.href = '/admin/login?reason=expired'
      return new Promise(() => {})
    }
    return Promise.reject(err)
  },
)

/** Lấy câu báo lỗi dễ hiểu từ lỗi API */
export function errorText(err: any): string {
  const res = err?.response
  const d = res?.data
  if (d && typeof d === 'object' && d.message) return d.message
  if (d?.errors && typeof d.errors === 'object') {
    const first = Object.values(d.errors).flat()[0]
    if (first) return String(first)
  }
  if (!res) return err?.code === 'ECONNABORTED' ? 'Máy chủ phản hồi quá lâu, thử lại sau.' : 'Không kết nối được máy chủ. Kiểm tra mạng rồi thử lại.'
  const st = res.status
  if (st === 403) return 'Bạn không có quyền thực hiện thao tác này.'
  if (st === 405) return 'Máy chủ chặn thao tác này (lỗi 405 - thường do WebDAV trên IIS). Hãy cập nhật web.config mới nhất.'
  if (st === 413) return 'Tệp gửi lên quá lớn.'
  if (st >= 500) return `Máy chủ bị lỗi (mã ${st}). Thử lại sau hoặc xem Nhật ký / thư mục logs.`
  return `Có lỗi xảy ra (mã ${st}), vui lòng thử lại.`
}

/** Gọi API và tự hiện thông báo lỗi. Trả về null khi lỗi. */
async function call<T>(p: Promise<any>, okToast = false): Promise<ApiResult<T> | null> {
  const toast = useToastStore()
  try {
    const r = (await p) as ApiResult<T>
    if (okToast && r?.message) toast.showToast(r.message, 'success')
    return r
  } catch (e) {
    toast.showToast(errorText(e), 'error', 5000)
    return null
  }
}

export const api = {
  get: <T = any>(url: string, params?: any) => call<T>(http.get(url, { params })),
  post: <T = any>(url: string, body?: any, toast = true) => call<T>(http.post(url, body), toast),
  put: <T = any>(url: string, body?: any, toast = true) => call<T>(http.put(url, body), toast),
  del: <T = any>(url: string, toast = true) => call<T>(http.delete(url), toast),
  upload: (file: File, folder: string, name?: string) => {
    const fd = new FormData()
    fd.append('file', file)
    fd.append('folder', folder)
    if (name) fd.append('name', name)
    return call<{ url: string }>(http.post('/media/upload', fd), false)
  },
  raw: http,
}
