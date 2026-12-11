import { defineStore } from 'pinia'
import { ref } from 'vue'

export type ToastType = 'success' | 'error'

export interface ToastItem {
  id: number
  message: string
  type: ToastType
  duration: number // mili giây: thanh tiến trình chạy hết thời gian này thì thông báo tự đóng
}

const DEFAULT_DURATION = 3000
const MAX_TOASTS = 4 // Hiện chồng tối đa 4 thông báo, cái cũ nhất tự đóng khi có cái mới

// Thông báo nổi góc phải dưới (components/common/GlobalToast.vue).
// Mỗi thông báo có thanh đếm ngược, nút X để đóng sớm; di chuột vào thì tạm dừng đếm ngược.
export const useToastStore = defineStore('toast', () => {
  const toasts = ref<ToastItem[]>([])
  let nextId = 1

  const showToast = (msg: string, toastType: ToastType = 'success', duration = DEFAULT_DURATION) => {
    toasts.value.push({ id: nextId++, message: msg, type: toastType, duration })
    if (toasts.value.length > MAX_TOASTS) toasts.value.splice(0, toasts.value.length - MAX_TOASTS)
  }

  const closeToast = (id: number) => {
    toasts.value = toasts.value.filter((t) => t.id !== id)
  }

  return { toasts, showToast, closeToast }
})
