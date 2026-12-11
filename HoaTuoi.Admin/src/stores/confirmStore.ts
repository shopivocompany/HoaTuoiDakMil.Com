import { defineStore } from 'pinia'
import { ref } from 'vue'

export const useConfirmStore = defineStore('confirm', () => {
  const isOpen = ref(false)
  const config = ref({
    title: '',
    message: '',
    confirmText: '',
    confirmClass: '',
    action: async () => {}
  })

  const openConfirm = (title: string, message: string, confirmText: string, confirmClass: string, action: () => Promise<void>) => {
    config.value = { title, message, confirmText, confirmClass, action }
    isOpen.value = true
  }

  const closeConfirm = () => {
    isOpen.value = false
  }

  return { isOpen, config, openConfirm, closeConfirm }
})