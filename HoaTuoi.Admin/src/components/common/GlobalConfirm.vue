<script setup lang="ts">
import { ref, watch, nextTick } from 'vue'
import { AlertTriangle } from 'lucide-vue-next'
import { useConfirmStore } from '@/stores/confirmStore'

const confirmStore = useConfirmStore()
const cancelButtonRef = ref<HTMLButtonElement | null>(null)

// Lắng nghe khi popup mở ra thì Auto-focus vào nút Hủy
watch(() => confirmStore.isOpen, (newVal) => {
  if (newVal) {
    nextTick(() => {
      cancelButtonRef.value?.focus()
    })
  }
})

const executeAction = async () => {
  await confirmStore.config.action()
  confirmStore.closeConfirm()
}
</script>

<template>
  <div v-if="confirmStore.isOpen" class="fixed inset-0 z-[9999] flex items-center justify-center bg-black/50 p-4 backdrop-blur-sm animate-fadeIn">
    <div class="w-full max-w-sm rounded-2xl bg-white p-6 text-center shadow-xl dark:bg-gray-800 border border-gray-100 dark:border-gray-700">
      
      <div class="mx-auto mb-4 flex h-14 w-14 items-center justify-center rounded-full bg-error-50 dark:bg-error-500/10">
        <AlertTriangle class="h-8 w-8 text-error-500" />
      </div>
      
      <h3 class="mb-2 text-lg font-bold text-gray-900 dark:text-white">{{ confirmStore.config.title }}</h3>
      <p class="mb-6 text-sm text-gray-500 dark:text-gray-400">{{ confirmStore.config.message }}</p>
      
      <!-- ĐẢO VỊ TRÍ: Hành động chính bên TRÁI, Hủy bên PHẢI -->
      <div class="flex justify-center gap-3">
        <button
          @click="executeAction"
          :class="['rounded-lg px-5 py-2.5 text-sm font-medium text-white transition focus:ring-4 outline-none', confirmStore.config.confirmClass]"
        >
          {{ confirmStore.config.confirmText }}
        </button>
        <button
          ref="cancelButtonRef"
          @click="confirmStore.closeConfirm"
          class="rounded-lg border border-gray-300 px-5 py-2.5 text-sm font-medium text-gray-700 hover:bg-gray-50 focus:ring-4 focus:ring-gray-200 dark:border-gray-600 dark:text-gray-300 dark:hover:bg-gray-700 dark:focus:ring-gray-700 transition outline-none"
        >
          Hủy bỏ
        </button>
      </div>

    </div>
  </div>
</template>