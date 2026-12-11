// Gọi API quản trị (/api/admin/...). Tự gắn mã đăng nhập (JWT), tự về trang đăng nhập khi hết phiên.
import axios from 'axios'
import { useToastStore } from '@/stores/toastStore'

export const TOKEN_KEY = 'htdm_admin_token'

export interface ApiResult<T = any> { success: boolean; message: string; data: T; errorCode?: string }

const http = axios.create({ baseURL: '/api/admin', timeout: 60000 })

http.interceptors.request.use((cfg) => {
  const t = localStorage.getItem(TOKEN_KEY)
  if (t) cfg.headers.Authorization = `Bearer ${t}`
  return cfg
})

http.interceptors.response.use(
  (r) => r.data,
  (err) => {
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
  const d = err?.response?.data
  if (d?.errors && typeof d.errors === 'object') {
    const first = Object.values(d.errors).flat()[0]
    if (first) return String(first)
  }
  if (d?.message) return d.message
  if (err?.response?.status === 403) return 'Bạn không có quyền thực hiện thao tác này.'
  if (err?.code === 'ECONNABORTED') return 'Máy chủ phản hồi quá lâu, thử lại sau.'
  return 'Có lỗi xảy ra, vui lòng thử lại.'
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
