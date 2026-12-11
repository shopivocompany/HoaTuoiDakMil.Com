<template>
  <div class="flex min-h-screen items-center justify-center bg-gradient-to-br from-brand-50 to-pink-50 p-4 dark:from-gray-900 dark:to-gray-950">
    <form class="w-full max-w-sm rounded-2xl bg-white p-7 shadow-xl dark:bg-gray-900" @submit.prevent="submit">
      <div class="mb-6 text-center">
        <span class="mx-auto mb-3 flex h-14 w-14 items-center justify-center rounded-2xl bg-brand-500 text-white"><Flower2 class="h-7 w-7" /></span>
        <h1 class="text-xl font-bold text-gray-800 dark:text-white">Đăng nhập quản trị</h1>
        <p class="text-sm text-gray-500">Quản lý nội dung website hoa tươi</p>
      </div>
      <p v-if="notice" class="mb-4 rounded-lg bg-warning-50 px-3 py-2 text-sm text-warning-700 dark:bg-warning-500/10">{{ notice }}</p>
      <p v-if="error" class="mb-4 rounded-lg bg-error-50 px-3 py-2 text-sm text-error-600 dark:bg-error-500/10">{{ error }}</p>
      <label class="label">Tên đăng nhập</label>
      <input data-field="username" v-model="username" class="input mb-4" autocomplete="username" autofocus required />
      <label class="label">Mật khẩu</label>
      <div class="relative mb-6">
        <input data-field="password" v-model="password" :type="show ? 'text' : 'password'" class="input pr-10" autocomplete="current-password" required />
        <button type="button" class="absolute right-2 top-2 text-gray-400" @click="show = !show" tabindex="-1">
          <EyeOff v-if="show" class="h-5 w-5" /><Eye v-else class="h-5 w-5" />
        </button>
      </div>
      <button class="btn btn-primary w-full py-2.5" :disabled="busy">{{ busy ? 'Đang đăng nhập…' : 'Đăng nhập' }}</button>
      <p class="mt-5 text-center text-xs text-gray-400"><a href="/" class="hover:underline">← Về trang web</a></p>
    </form>
  </div>
</template>

<script setup lang="ts">
import { ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { Flower2, Eye, EyeOff } from 'lucide-vue-next'
import { useAuthStore } from '@/stores/authStore'

const auth = useAuthStore()
const route = useRoute()
const router = useRouter()
const username = ref('')
const password = ref('')
const show = ref(false)
const busy = ref(false)
const error = ref('')
const notice = ref(route.query.reason === 'expired' ? 'Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại.' : '')

async function submit() {
  busy.value = true
  error.value = ''
  const r = await auth.login(username.value.trim(), password.value)
  busy.value = false
  if (!r.ok) { error.value = r.message; return }
  const next = typeof route.query.next === 'string' && route.query.next.startsWith('/') ? route.query.next : '/'
  router.replace(next)
}
</script>
