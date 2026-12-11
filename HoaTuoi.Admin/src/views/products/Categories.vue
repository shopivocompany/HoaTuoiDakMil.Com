<template>
  <AdminLayout>
    <PageHeader :title="info.title" :desc="info.desc">
      <button class="btn btn-primary" @click="edit()"><Plus class="h-4 w-4" /> Thêm</button>
    </PageHeader>
    <div class="card overflow-x-auto">
      <table class="tbl">
        <thead><tr><th class="w-16">Ảnh</th><th>Tên</th><th class="hidden sm:table-cell">Đường dẫn</th><th class="text-right">Số SP</th><th class="text-right">Thứ tự</th><th>Trạng thái</th><th></th></tr></thead>
        <tbody>
          <tr v-for="c in list" :key="c.categoryId">
            <td><img :src="img(c.imagePath)" class="h-10 w-10 rounded object-cover" /></td>
            <td class="font-medium"><button class="hover:text-brand-600" @click="edit(c)">{{ c.name }}</button></td>
            <td class="hidden text-xs text-gray-500 sm:table-cell">{{ c.url }}</td>
            <td class="text-right">{{ c.productCount }}</td>
            <td class="text-right">{{ c.sortOrder }}</td>
            <td><span :class="['badge', c.isActive ? 'badge-green' : 'badge-gray']">{{ c.isActive ? 'Hiện' : 'Ẩn' }}</span></td>
            <td class="whitespace-nowrap text-right">
              <a v-if="type !== 'OCCASION'" :href="c.url" target="_blank" class="btn btn-light btn-sm"><ExternalLink class="h-3.5 w-3.5" /></a>
              <button class="btn btn-light btn-sm ms-1" @click="edit(c)">Sửa</button>
              <button class="btn btn-light btn-sm ms-1 text-error-600" @click="remove(c)"><Trash2 class="h-3.5 w-3.5" /></button>
            </td>
          </tr>
          <tr v-if="!list.length"><td colspan="7" class="py-8 text-center text-gray-500">Chưa có mục nào.</td></tr>
        </tbody>
      </table>
    </div>

    <Modal v-model="open" :title="m?.categoryId ? 'Sửa: ' + m.name : 'Thêm mới'" width="max-w-3xl">
      <div v-if="m" class="grid gap-4 md:grid-cols-3">
        <div class="space-y-4 md:col-span-2">
          <div><label class="label">Tên *</label><input data-field="name" v-model="m.name" class="input" maxlength="150" /></div>
          <div><label class="label">Đường dẫn</label><input data-field="slug" v-model="m.slug" class="input" placeholder="tự tạo từ tên" /><p class="hint">Đổi đường dẫn thì link cũ tự chuyển sang link mới.</p></div>
          <div><label class="label">Mô tả (hiện trên đầu trang danh mục)</label><RichEditor data-field="description" v-model="m.description" folder="kieu-dang" :height="220" /></div>
          <SeoFields v-model:title="m.seoTitle" v-model:description="m.seoDescription" :fallback-title="m.name" :url="m.url" />
        </div>
        <div class="space-y-4">
          <ImagePicker data-field="imagePath" v-model="m.imagePath" :folder="type === 'COLOR' ? 'mau-sac' : 'kieu-dang'" :name="m.name" />
          <div><label class="label">Thứ tự</label><input data-field="sortOrder" v-model.number="m.sortOrder" type="number" class="input" /></div>
          <Toggle data-field="isActive" v-model="m.isActive" label="Hiện trên web" />
        </div>
      </div>
      <template #footer>
        <button class="btn btn-light" @click="open = false">Đóng</button>
        <button class="btn btn-primary" :disabled="busy" @click="save">Lưu</button>
      </template>
    </Modal>
  </AdminLayout>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import { Plus, ExternalLink, Trash2 } from 'lucide-vue-next'
import AdminLayout from '@/components/layout/AdminLayout.vue'
import PageHeader from '@/components/common/PageHeader.vue'
import Modal from '@/components/common/Modal.vue'
import RichEditor from '@/components/common/RichEditor.vue'
import ImagePicker from '@/components/common/ImagePicker.vue'
import SeoFields from '@/components/common/SeoFields.vue'
import Toggle from '@/components/common/Toggle.vue'
import { api } from '@/utils/api'
import { img } from '@/utils/format'
import { confirmDanger } from '@/utils/confirm'

const route = useRoute()
const type = computed(() => String(route.params.type))
const info = computed(() => ({
  STYLE: { title: 'Kiểu dáng', desc: 'Bó hoa, giỏ hoa, lẵng hoa, kệ hoa… (trang /kieu-dang/...)' },
  COLOR: { title: 'Màu sắc', desc: 'Lọc hoa theo màu (trang /mau-sac/...)' },
  OCCASION: { title: 'Dịp / chủ đề', desc: 'Lấy từ web cũ (khai trương, chia buồn…). Chưa hiện trên web cho tới khi bật chức năng “Dịp tặng”.' },
}[type.value as 'STYLE']))
const list = ref<any[]>([])
const open = ref(false)
const busy = ref(false)
const m = ref<any>(null)

async function load() { list.value = (await api.get('/categories', { type: type.value }))?.data ?? [] }
function edit(c?: any) {
  m.value = c ? { ...c } : { type: type.value, name: '', slug: '', description: '', imagePath: '', sortOrder: list.value.length + 1, isActive: true, seoTitle: '', seoDescription: '' }
  open.value = true
}
async function save() {
  busy.value = true
  const body = { ...m.value, type: type.value, sortOrder: Number(m.value.sortOrder) || 0 }
  const r = m.value.categoryId ? await api.put(`/categories/${m.value.categoryId}`, body) : await api.post('/categories', body)
  busy.value = false
  if (r?.success) { open.value = false; load() }
}
function remove(c: any) {
  confirmDanger('Xóa mục này?', `“${c.name}”. Chỉ xóa được khi không còn sản phẩm nào thuộc mục này.`, async () => {
    if ((await api.del(`/categories/${c.categoryId}`))?.success) load()
  })
}
onMounted(load)
</script>
