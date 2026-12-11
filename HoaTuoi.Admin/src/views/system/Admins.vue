<template>
  <AdminLayout>
    <PageHeader title="Tài khoản quản trị" desc="Tạo tài khoản cho người giúp việc, cấp quyền theo vai trò. Người mới phải đổi mật khẩu khi đăng nhập lần đầu.">
      <button class="btn btn-primary" @click="edit()"><Plus class="h-4 w-4" /> Thêm tài khoản</button>
    </PageHeader>
    <div class="card overflow-x-auto">
      <table class="tbl">
        <thead><tr><th>Tên đăng nhập</th><th>Họ tên</th><th>Vai trò</th><th class="hidden md:table-cell">Đăng nhập gần nhất</th><th>Trạng thái</th><th></th></tr></thead>
        <tbody>
          <tr v-for="a in list" :key="a.adminId">
            <td class="font-medium">{{ a.username }}</td>
            <td>{{ a.fullName }}<div class="text-xs text-gray-400">{{ a.email }} {{ a.phone }}</div></td>
            <td><span :class="['badge', a.isSuperAdmin ? 'badge-pink' : 'badge-gray']">{{ a.roleName }}</span></td>
            <td class="hidden text-xs md:table-cell">{{ fmtDate(a.lastLoginAt) || 'Chưa' }}</td>
            <td><span :class="['badge', a.isActive ? 'badge-green' : 'badge-gray']">{{ a.isActive ? 'Hoạt động' : 'Bị khóa' }}</span></td>
            <td class="whitespace-nowrap text-right">
              <button class="btn btn-light btn-sm" @click="edit(a)">Sửa</button>
              <button v-if="!a.isSuperAdmin" class="btn btn-light btn-sm ms-1 text-error-600" @click="remove(a)"><Trash2 class="h-3.5 w-3.5" /></button>
            </td>
          </tr>
        </tbody>
      </table>
    </div>
    <Modal v-model="open" :title="m?.adminId ? 'Sửa tài khoản' : 'Thêm tài khoản'">
      <div v-if="m" class="grid gap-4 sm:grid-cols-2">
        <div><label class="label">Tên đăng nhập *</label><input data-field="username" v-model="m.username" class="input" :disabled="m.isSuperAdmin" autocomplete="off" /></div>
        <div><label class="label">Họ tên *</label><input data-field="fullName" v-model="m.fullName" class="input" /></div>
        <div><label class="label">Email</label><input data-field="email" v-model="m.email" class="input" type="email" /></div>
        <div><label class="label">Điện thoại</label><input data-field="phone" v-model="m.phone" class="input" /></div>
        <div v-if="!m.isSuperAdmin">
          <label class="label">Vai trò *</label>
          <select data-field="roleId" v-model="m.roleId" class="input"><option v-for="r in roles" :key="r.roleId" :value="r.roleId">{{ r.roleName }}</option></select>
        </div>
        <div>
          <label class="label">{{ m.adminId ? 'Đặt lại mật khẩu' : 'Mật khẩu tạm *' }}</label>
          <div class="flex gap-1">
            <input data-field="password" v-model="m.password" class="input" autocomplete="new-password" :placeholder="m.adminId ? 'để trống = giữ nguyên' : 'tối thiểu 8 ký tự'" />
            <button type="button" class="btn btn-light" title="Tạo ngẫu nhiên" @click="m.password = randomPass()"><Dice5 class="h-4 w-4" /></button>
          </div>
          <p class="hint">Gửi mật khẩu này cho người dùng; họ sẽ phải đổi khi đăng nhập.</p>
        </div>
        <div v-if="!m.isSuperAdmin" class="sm:col-span-2"><Toggle data-field="isActive" v-model="m.isActive" label="Cho phép đăng nhập" /></div>
      </div>
      <template #footer>
        <button class="btn btn-light" @click="open = false">Đóng</button>
        <button class="btn btn-primary" @click="save">Lưu</button>
      </template>
    </Modal>
  </AdminLayout>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { Plus, Trash2, Dice5 } from 'lucide-vue-next'
import AdminLayout from '@/components/layout/AdminLayout.vue'
import PageHeader from '@/components/common/PageHeader.vue'
import Modal from '@/components/common/Modal.vue'
import Toggle from '@/components/common/Toggle.vue'
import { api } from '@/utils/api'
import { fmtDate } from '@/utils/format'
import { confirmDanger } from '@/utils/confirm'

const list = ref<any[]>([])
const roles = ref<any[]>([])
const open = ref(false)
const m = ref<any>(null)

function randomPass() {
  const chars = 'ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789'
  const a = new Uint32Array(10)
  crypto.getRandomValues(a)
  return Array.from(a, (n) => chars[n % chars.length]).join('') + '@1'
}
async function load() {
  list.value = (await api.get('/admins'))?.data ?? []
  roles.value = (await api.get('/roles'))?.data?.roles ?? []
}
function edit(a?: any) {
  m.value = a ? { ...a, password: '' } : { username: '', fullName: '', email: '', phone: '', roleId: roles.value[0]?.roleId, isActive: true, password: randomPass() }
  open.value = true
}
async function save() {
  const body = { ...m.value, password: m.value.password || null }
  const r = m.value.adminId ? await api.put(`/admins/${m.value.adminId}`, body) : await api.post('/admins', body)
  if (r?.success) { open.value = false; load() }
}
function remove(a: any) { confirmDanger('Xóa tài khoản?', `${a.username} sẽ không đăng nhập được nữa. Nhật ký thao tác cũ vẫn giữ.`, async () => { if ((await api.del(`/admins/${a.adminId}`))?.success) load() }) }
onMounted(load)
</script>
