<template>
  <AdminLayout>
    <PageHeader title="Vai trò & phân quyền" desc="Mỗi vai trò là một bộ quyền. Superadmin luôn có mọi quyền nên không nằm trong danh sách.">
      <button class="btn btn-primary" @click="edit()"><Plus class="h-4 w-4" /> Thêm vai trò</button>
    </PageHeader>
    <div class="grid gap-4 md:grid-cols-2 xl:grid-cols-3">
      <div v-for="r in roles" :key="r.roleId" class="card">
        <div class="mb-2 flex items-start justify-between gap-2">
          <div>
            <div class="font-semibold text-gray-800 dark:text-white">{{ r.roleName }}</div>
            <div class="text-xs text-gray-500">{{ r.description }} · {{ r.adminCount }} tài khoản</div>
          </div>
          <div class="flex gap-1">
            <button class="btn btn-light btn-sm" @click="edit(r)">Sửa</button>
            <button class="btn btn-light btn-sm text-error-600" @click="remove(r)"><Trash2 class="h-3.5 w-3.5" /></button>
          </div>
        </div>
        <div class="flex flex-wrap gap-1">
          <span v-for="p in r.permissionIds" :key="p" class="badge badge-green">{{ permName(p) }}</span>
          <span v-if="!r.permissionIds.length" class="text-xs text-gray-400">Chưa có quyền nào</span>
        </div>
      </div>
    </div>
    <Modal v-model="open" :title="m?.roleId ? 'Sửa vai trò' : 'Thêm vai trò'">
      <div v-if="m" class="space-y-4">
        <div class="grid gap-4 sm:grid-cols-2">
          <div><label class="label">Tên vai trò *</label><input data-field="roleName" v-model="m.roleName" class="input" /></div>
          <div><label class="label">Mô tả</label><input data-field="description" v-model="m.description" class="input" /></div>
        </div>
        <div>
          <label class="label">Quyền</label>
          <div class="grid gap-2 sm:grid-cols-2">
            <label v-for="p in perms" :key="p.permissionId" class="flex items-center gap-2 rounded-lg border border-gray-200 p-2 text-sm dark:border-gray-700">
              <input type="checkbox" :value="p.permissionId" data-field="permissionIds" v-model="m.permissionIds" />
              {{ p.permissionName }}
            </label>
          </div>
        </div>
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
import { Plus, Trash2 } from 'lucide-vue-next'
import AdminLayout from '@/components/layout/AdminLayout.vue'
import PageHeader from '@/components/common/PageHeader.vue'
import Modal from '@/components/common/Modal.vue'
import { api } from '@/utils/api'
import { confirmDanger } from '@/utils/confirm'

const roles = ref<any[]>([])
const perms = ref<any[]>([])
const open = ref(false)
const m = ref<any>(null)
const permName = (id: string) => perms.value.find((p) => p.permissionId === id)?.permissionName ?? id
async function load() {
  const r = await api.get('/roles')
  roles.value = r?.data?.roles ?? []
  perms.value = r?.data?.permissions ?? []
}
function edit(r?: any) { m.value = r ? { ...r, permissionIds: [...r.permissionIds] } : { roleName: '', description: '', permissionIds: [] }; open.value = true }
async function save() {
  const r = m.value.roleId ? await api.put(`/roles/${m.value.roleId}`, m.value) : await api.post('/roles', m.value)
  if (r?.success) { open.value = false; load() }
}
function remove(r: any) { confirmDanger('Xóa vai trò?', r.roleName, async () => { if ((await api.del(`/roles/${r.roleId}`))?.success) load() }) }
onMounted(load)
</script>
