import { defineStore } from 'pinia'
import { ref, computed } from 'vue'
import { api, TOKEN_KEY } from '@/utils/api'

export interface Profile {
  adminId: number
  username: string
  fullName: string
  email?: string
  phone?: string
  roleId: number
  roleName?: string
  mustChangePassword: boolean
  isSuperAdmin: boolean
  permissions: string[]
  siteName?: string
}

export const useAuthStore = defineStore('auth', () => {
  const token = ref<string | null>(localStorage.getItem(TOKEN_KEY))
  const profile = ref<Profile | null>(null)
  const isLoggedIn = computed(() => !!token.value)
  const isSad = computed(() => !!profile.value?.isSuperAdmin)

  const setToken = (t: string | null) => {
    token.value = t
    if (t) localStorage.setItem(TOKEN_KEY, t)
    else localStorage.removeItem(TOKEN_KEY)
  }

  /** Nạp thông tin người đang đăng nhập (gọi 1 lần khi mở trang) */
  const loadProfile = async () => {
    if (!token.value) return null
    const r = await api.get<Profile>('/auth/me')
    if (r?.success) profile.value = r.data
    return profile.value
  }

  const login = async (username: string, password: string) => {
    try {
      const r: any = await api.raw.post('/auth/login', { username, password })
      setToken(r.data.token)
      profile.value = r.data.profile
      return { ok: true, message: '' }
    } catch (e: any) {
      const d = e?.response?.data
      const msg = d?.errors ? String(Object.values(d.errors).flat()[0]) : d?.message
      return { ok: false, message: msg || 'Không kết nối được máy chủ.' }
    }
  }

  const logout = () => {
    setToken(null)
    profile.value = null
    window.location.href = '/admin/login'
  }

  /** Superadmin có mọi quyền. Truyền nhiều mã "A,B" = có 1 trong các quyền là được */
  const can = (code?: string) =>
    !code || isSad.value || code.split(',').some((c) => profile.value?.permissions?.includes(c.trim()))

  return { token, profile, isLoggedIn, isSad, setToken, loadProfile, login, logout, can }
})
