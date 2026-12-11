<template>
  <AdminLayout>
    <PageHeader title="Hồ sơ & mật khẩu" />
    <p v-if="force" class="mb-4 rounded-lg bg-warning-50 px-4 py-3 text-sm text-warning-700 dark:bg-warning-500/10">
      Bạn đang dùng mật khẩu tạm. Hãy đặt mật khẩu mới để tiếp tục.
    </p>
    <div class="grid gap-5 lg:grid-cols-2">
      <form class="card space-y-4" @submit.prevent="changePass">
        <h3 class="font-semibold text-gray-800 dark:text-white">Đổi mật khẩu</h3>
        <div><label class="label">Mật khẩu hiện tại</label><input data-field="oldPassword" v-model="pw.oldPassword" type="password" class="input" autocomplete="current-password" required /></div>
        <div><label class="label">Mật khẩu mới (tối thiểu 8 ký tự)</label><input data-field="newPassword" v-model="pw.newPassword" type="password" class="input" autocomplete="new-password" minlength="8" required /></div>
        <div><label class="label">Nhập lại mật khẩu mới</label><input data-field="confirm" v-model="pw.confirm" type="password" class="input" autocomplete="new-password" required /></div>
        <p v-if="pw.confirm && pw.confirm !== pw.newPassword" class="text-sm text-error-600">Hai lần nhập chưa khớp.</p>
        <button class="btn btn-primary" :disabled="pw.confirm !== pw.newPassword || pw.newPassword.length < 8">Đổi mật khẩu</button>
      </form>
      <form v-if="!force" class="card space-y-4" @submit.prevent="saveProfile">
        <h3 class="font-semibold text-gray-800 dark:text-white">Thông tin</h3>
        <div><label class="label">Tên đăng nhập</label><input :value="auth.profile?.username" class="input" disabled /></div>
        <div><label class="label">Họ tên</label><input data-field="fullName" v-model="pf.fullName" class="input" required /></div>
        <div><label class="label">Email</label><input data-field="email" v-model="pf.email" type="email" class="input" /></div>
        <div><label class="label">Điện thoại</label><input data-field="phone" v-model="pf.phone" class="input" /></div>
        <button class="btn btn-primary">Lưu thông tin</button>
      </form>
    </div>
  </AdminLayout>
</template>

<script setup lang="ts">
import { computed, reactive } from 'vue'
import { useRouter } from 'vue-router'
import AdminLayout from '@/components/layout/AdminLayout.vue'
import PageHeader from '@/components/common/PageHeader.vue'
import { api } from '@/utils/api'
import { useAuthStore } from '@/stores/authStore'

const auth = useAuthStore()
const router = useRouter()
const force = computed(() => !!auth.profile?.mustChangePassword)
const pw = reactive({ oldPassword: '', newPassword: '', confirm: '' })
const pf = reactive({ fullName: auth.profile?.fullName ?? '', email: auth.profile?.email ?? '', phone: auth.profile?.phone ?? '' })

async function changePass() {
  const r = await api.post<{ token: string }>('/auth/change-password', { oldPassword: pw.oldPassword, newPassword: pw.newPassword })
  if (!r?.success) return
  auth.setToken(r.data.token)   // mã đăng nhập mới (các thiết bị khác bị đăng xuất)
  const wasForced = force.value
  await auth.loadProfile()
  Object.assign(pw, { oldPassword: '', newPassword: '', confirm: '' })
  if (wasForced) router.replace('/')
}
async function saveProfile() {
  const r = await api.put('/auth/profile', pf)
  if (r?.success) auth.profile = r.data
}
</script>
