<template>
  <AdminLayout>
    <PageHeader title="Người hỗ trợ khách" desc="Số điện thoại / Zalo hiện ở trang Liên hệ, chân trang và nút nổi. Có nhiều người thì khách được chọn người để nhắn Zalo.">
      <button class="btn btn-primary" @click="edit()"><Plus class="h-4 w-4" /> Thêm người</button>
    </PageHeader>
    <div class="card overflow-x-auto">
      <table class="tbl">
        <thead><tr><th>Tên</th><th>Chức danh</th><th>Điện thoại</th><th>Zalo</th><th>Nút nổi</th><th>Trạng thái</th><th></th></tr></thead>
        <tbody>
          <tr v-for="c in list" :key="c.contactId">
            <td class="font-medium">{{ c.name }}</td>
            <td>{{ c.title }}</td>
            <td>{{ c.phone }}</td>
            <td>{{ c.zaloPhone }}</td>
            <td>{{ c.showInFloating ? '✓' : '' }}</td>
            <td><span :class="['badge', c.isActive ? 'badge-green' : 'badge-gray']">{{ c.isActive ? 'Hiện' : 'Ẩn' }}</span></td>
            <td class="whitespace-nowrap text-right">
              <button class="btn btn-light btn-sm" @click="edit(c)">Sửa</button>
              <button class="btn btn-light btn-sm ms-1 text-error-600" @click="remove(c)"><Trash2 class="h-3.5 w-3.5" /></button>
            </td>
          </tr>
        </tbody>
      </table>
    </div>
    <Modal v-model="open" :title="m?.contactId ? 'Sửa người hỗ trợ' : 'Thêm người hỗ trợ'">
      <div v-if="m" class="grid gap-4 sm:grid-cols-2">
        <div><label class="label">Tên *</label><input data-field="name" v-model="m.name" class="input" placeholder="vd Kim Oanh" /></div>
        <div><label class="label">Chức danh</label><input data-field="title" v-model="m.title" class="input" placeholder="vd Chủ shop / Tư vấn" /></div>
        <div><label class="label">Số điện thoại (nút Gọi)</label><input data-field="phone" v-model="m.phone" class="input" inputmode="tel" /></div>
        <div><label class="label">Số Zalo</label><input data-field="zaloPhone" v-model="m.zaloPhone" class="input" inputmode="tel" placeholder="để trống = dùng số điện thoại" /></div>
        <div><label class="label">Thứ tự</label><input data-field="sortOrder" v-model.number="m.sortOrder" type="number" class="input" /></div>
        <div class="flex flex-col justify-end gap-2">
          <Toggle data-field="showInFloating" v-model="m.showInFloating" label="Dùng cho nút nổi Zalo/Gọi" />
          <Toggle data-field="isActive" v-model="m.isActive" label="Hiện trên web" />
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
import Toggle from '@/components/common/Toggle.vue'
import { api } from '@/utils/api'
import { confirmDanger } from '@/utils/confirm'

const list = ref<any[]>([])
const open = ref(false)
const m = ref<any>(null)
async function load() { list.value = (await api.get('/contacts'))?.data ?? [] }
function edit(c?: any) { m.value = c ? { ...c } : { name: '', title: '', phone: '', zaloPhone: '', showInFloating: true, sortOrder: list.value.length + 1, isActive: true }; open.value = true }
async function save() {
  const body = { ...m.value, sortOrder: Number(m.value.sortOrder) || 0 }
  const r = m.value.contactId ? await api.put(`/contacts/${m.value.contactId}`, body) : await api.post('/contacts', body)
  if (r?.success) { open.value = false; load() }
}
function remove(c: any) { confirmDanger('Xóa người hỗ trợ?', c.name, async () => { if ((await api.del(`/contacts/${c.contactId}`))?.success) load() }) }
onMounted(load)
</script>
