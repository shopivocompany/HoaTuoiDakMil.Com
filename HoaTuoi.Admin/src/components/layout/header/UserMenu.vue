<template>
  <div class="relative" ref="box">
    <button class="flex items-center gap-2 text-gray-700 dark:text-gray-300 cursor-pointer" @click="open = !open" type="button">
      <span class="flex h-9 w-9 items-center justify-center rounded-full bg-brand-50 text-brand-600 font-bold dark:bg-brand-500/15">{{ initial }}</span>
      <span class="hidden sm:block text-sm font-semibold">{{ auth.profile?.fullName }}</span>
      <ChevronDownIcon class="size-5 text-gray-500 transition-transform" :class="{ 'rotate-180': open }" />
    </button>
    <div v-if="open" class="absolute right-0 z-50 mt-3 w-[260px] rounded-2xl border border-gray-200 bg-white shadow-theme-lg dark:border-gray-800 dark:bg-gray-dark animate-fadeIn">
      <div class="border-b border-gray-200 px-4 py-3 dark:border-gray-800">
        <div class="font-bold text-gray-800 dark:text-white">{{ auth.profile?.fullName }}</div>
        <div class="text-xs font-semibold uppercase text-brand-600">{{ auth.profile?.roleName }}</div>
        <div class="text-xs text-gray-500">{{ auth.profile?.username }}</div>
      </div>
      <div class="p-2">
        <router-link to="/profile" @click="open = false" class="flex items-center gap-2 rounded-lg px-3 py-2.5 text-sm text-gray-700 hover:bg-gray-100 dark:text-gray-300 dark:hover:bg-white/5">
          <UserCircleIcon /> Hồ sơ & đổi mật khẩu
        </router-link>
      </div>
      <div class="border-t border-gray-200 p-2 dark:border-gray-800">
        <button @click="auth.logout()" class="w-full rounded-lg bg-error-50 px-3 py-2.5 text-sm font-bold text-error-600 hover:bg-error-100 dark:bg-error-500/10">Đăng xuất</button>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref } from 'vue'
import { ChevronDownIcon, UserCircleIcon } from '@/icons'
import { useAuthStore } from '@/stores/authStore'

const auth = useAuthStore()
const open = ref(false)
const box = ref<HTMLElement | null>(null)
const initial = computed(() => (auth.profile?.fullName || '?').trim().split(' ').pop()!.charAt(0).toUpperCase())
const outside = (e: MouseEvent) => { if (box.value && !box.value.contains(e.target as Node)) open.value = false }
onMounted(() => document.addEventListener('click', outside))
onUnmounted(() => document.removeEventListener('click', outside))
</script>
