<template>
  <AdminLayout>
    <PageHeader title="Ảnh trình chiếu trang chủ" desc="Ảnh lớn chạy đầu trang chủ. Nên dùng ảnh ngang khoảng 1600×615.">
      <button class="btn btn-primary" @click="edit()"><Plus class="h-4 w-4" /> Thêm ảnh</button>
    </PageHeader>
    <div class="grid gap-4 sm:grid-cols-2 xl:grid-cols-3">
      <div v-for="s in list" :key="s.slideId" class="card p-0 overflow-hidden">
        <img :src="img(s.imagePath)" class="aspect-[1600/615] w-full object-cover" />
        <div class="flex items-center gap-2 p-3">
          <div class="min-w-0 flex-1">
            <div class="truncate font-medium text-gray-800 dark:text-white">{{ s.title }}</div>
            <div class="text-xs text-gray-500">Thứ tự {{ s.sortOrder }} · <span :class="s.isActive ? 'text-success-600' : ''">{{ s.isActive ? 'Đang hiện' : 'Đang ẩn' }}</span></div>
          </div>
          <button class="btn btn-light btn-sm" @click="edit(s)">Sửa</button>
          <button class="btn btn-light btn-sm text-error-600" @click="remove(s)"><Trash2 class="h-3.5 w-3.5" /></button>
        </div>
      </div>
    </div>
    <Modal v-model="open" :title="m?.slideId ? 'Sửa ảnh trình chiếu' : 'Thêm ảnh trình chiếu'">
      <div v-if="m" class="space-y-4">
        <div><label class="label">Tiêu đề (chữ thay thế ảnh) *</label><input data-field="title" v-model="m.title" class="input" /></div>
        <ImagePicker data-field="imagePath" v-model="m.imagePath" folder="slide" :name="m.title" box-class="h-24 w-64" hint="Ảnh ngang 1600×615, dung lượng dưới 400KB là đẹp." />
        <div><label class="label">Bấm vào ảnh thì mở link (không bắt buộc)</label><input data-field="linkUrl" v-model="m.linkUrl" class="input" placeholder="vd /kieu-dang/bo-hoa" /></div>
        <div class="flex items-center gap-6">
          <div class="w-32"><label class="label">Thứ tự</label><input data-field="sortOrder" v-model.number="m.sortOrder" type="number" class="input" /></div>
          <Toggle data-field="isActive" v-model="m.isActive" label="Hiện" />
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
import ImagePicker from '@/components/common/ImagePicker.vue'
import Toggle from '@/components/common/Toggle.vue'
import { api } from '@/utils/api'
import { img } from '@/utils/format'
import { confirmDanger } from '@/utils/confirm'

const list = ref<any[]>([])
const open = ref(false)
const m = ref<any>(null)
async function load() { list.value = (await api.get('/slides'))?.data ?? [] }
function edit(s?: any) { m.value = s ? { ...s } : { title: '', imagePath: '', linkUrl: '', sortOrder: list.value.length + 1, isActive: true }; open.value = true }
async function save() {
  const body = { ...m.value, sortOrder: Number(m.value.sortOrder) || 0 }
  const r = m.value.slideId ? await api.put(`/slides/${m.value.slideId}`, body) : await api.post('/slides', body)
  if (r?.success) { open.value = false; load() }
}
function remove(s: any) { confirmDanger('Xóa ảnh trình chiếu?', s.title, async () => { if ((await api.del(`/slides/${s.slideId}`))?.success) load() }) }
onMounted(load)
</script>
