<script setup lang="ts">
import { CheckCircle, AlertCircle, X } from 'lucide-vue-next'
import { useToastStore } from '@/stores/toastStore'
const toastStore = useToastStore()
// Đếm ngược bằng animation CSS của thanh tiến trình: di chuột vào (hoặc focus nút X) thì animation tạm dừng,
// rời chuột thì chạy tiếp; chạy hết (animationend) thì đóng thông báo -> thời gian luôn khớp với thanh.
</script>

<template>
  <div class="pointer-events-none fixed bottom-6 right-6 z-[99999] flex flex-col items-end gap-3">
    <TransitionGroup
      enter-active-class="transition duration-300 ease-out"
      enter-from-class="transform translate-y-8 opacity-0"
      enter-to-class="transform translate-y-0 opacity-100"
      leave-active-class="transition duration-200 ease-in"
      leave-from-class="transform translate-y-0 opacity-100"
      leave-to-class="transform translate-y-8 opacity-0"
    >
      <div
        v-for="t in toastStore.toasts"
        :key="t.id"
        role="status"
        aria-live="polite"
        class="toast-box pointer-events-auto relative flex items-center gap-3 overflow-hidden rounded-xl py-4 pl-5 pr-9 shadow-2xl"
        :class="t.type === 'success' ? 'bg-success-500 text-white' : 'bg-error-500 text-white'"
      >
        <CheckCircle v-if="t.type === 'success'" class="h-6 w-6 shrink-0" />
        <AlertCircle v-else class="h-6 w-6 shrink-0" />
        <p class="font-medium">{{ t.message }}</p>

        <button
          type="button"
          aria-label="Đóng thông báo"
          class="absolute right-1.5 top-1.5 rounded-md p-1 text-white/80 transition hover:bg-white/20 hover:text-white"
          @click="toastStore.closeToast(t.id)"
        >
          <X class="h-4 w-4" />
        </button>

        <!-- Thanh đếm ngược: thu ngắn dần khớp với thời gian tự đóng -->
        <div class="absolute inset-x-0 bottom-0 h-1 bg-black/10">
          <div
            class="toast-progress h-full bg-white/80"
            :style="{ animationDuration: t.duration + 'ms' }"
            @animationend="toastStore.closeToast(t.id)"
          ></div>
        </div>
      </div>
    </TransitionGroup>
  </div>
</template>

<style scoped>
.toast-progress {
  transform-origin: left center;
  animation-name: toast-countdown;
  animation-timing-function: linear;
  animation-fill-mode: forwards;
}
.toast-box:hover .toast-progress,
.toast-box:focus-within .toast-progress {
  animation-play-state: paused;
}
@keyframes toast-countdown {
  from {
    transform: scaleX(1);
  }
  to {
    transform: scaleX(0);
  }
}
</style>
