<template>
  <AdminLayout>
    <PageHeader :title="(isNew ? 'Viết bài mới · ' : 'Sửa bài · ') + label">
      <router-link :to="`/posts/${type}`" class="btn btn-light">← Danh sách</router-link>
      <a v-if="url" :href="url" target="_blank" class="btn btn-light"><ExternalLink class="h-4 w-4" /> Xem trên web</a>
      <button class="btn btn-primary" :disabled="busy" @click="save">{{ busy ? 'Đang lưu…' : 'Lưu' }}</button>
    </PageHeader>
    <div v-if="m" class="grid gap-5 lg:grid-cols-3">
      <div class="space-y-5 lg:col-span-2">
        <div class="card space-y-4">
          <div><label class="label">Tiêu đề *</label><input data-field="title" v-model="m.title" class="input" maxlength="200" /></div>
          <div><label class="label">Tóm tắt</label><textarea data-field="summary" v-model="m.summary" class="input" rows="2" placeholder="Vài câu giới thiệu, hiện ở danh sách bài"></textarea></div>
          <div><label class="label">Nội dung</label><RichEditor data-field="content" v-model="m.content" :folder="folder" :height="520" /></div>
        </div>
        <div class="card">
          <h3 class="mb-3 font-semibold text-gray-800 dark:text-white">SEO</h3>
          <div class="mb-3">
            <label class="label">Đường dẫn</label>
            <div class="flex items-center gap-2"><span class="text-sm text-gray-500">{{ prefix }}</span><input data-field="slug" v-model="m.slug" class="input" placeholder="tự tạo từ tiêu đề" /></div>
          </div>
          <SeoFields v-model:title="m.seoTitle" v-model:description="m.seoDescription" :fallback-title="m.title" :url="url || prefix + '…'" />
        </div>
      </div>
      <div class="space-y-5">
        <div class="card space-y-3">
          <Toggle data-field="isActive" v-model="m.isActive" label="Hiện trên web" />
          <div><label class="label">Thứ tự</label><input data-field="sortOrder" v-model.number="m.sortOrder" type="number" class="input" /></div>
        </div>
        <div class="card space-y-3">
          <h3 class="font-semibold text-gray-800 dark:text-white">Ảnh đại diện</h3>
          <ImagePicker data-field="imagePath" v-model="m.imagePath" :folder="folder" :name="m.title" box-class="h-32 w-28" hint="Dùng khi chia sẻ Facebook/Zalo và ở danh sách bài." />
        </div>
      </div>
    </div>
  </AdminLayout>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ExternalLink } from 'lucide-vue-next'
import AdminLayout from '@/components/layout/AdminLayout.vue'
import PageHeader from '@/components/common/PageHeader.vue'
import RichEditor from '@/components/common/RichEditor.vue'
import ImagePicker from '@/components/common/ImagePicker.vue'
import SeoFields from '@/components/common/SeoFields.vue'
import Toggle from '@/components/common/Toggle.vue'
import { api } from '@/utils/api'

const route = useRoute()
const router = useRouter()
const type = computed(() => String(route.params.type))
const id = computed(() => Number(route.params.id) || 0)
const isNew = computed(() => !id.value)
const label = computed(() => (type.value === 'MEANING' ? 'Ý nghĩa hoa' : 'Bài viết'))
const folder = computed(() => (type.value === 'MEANING' ? 'y-nghia' : 'bai-viet'))
const prefix = computed(() => (type.value === 'MEANING' ? '/y-nghia/' : '/bai-viet/'))
const m = ref<any>(null)
const url = ref('')
const busy = ref(false)

async function save() {
  busy.value = true
  const body = { ...m.value, type: type.value, sortOrder: Number(m.value.sortOrder) || 0 }
  const r = isNew.value ? await api.post('/posts', body) : await api.put(`/posts/${id.value}`, body)
  busy.value = false
  if (!r?.success) return
  if (isNew.value) router.replace(`/posts/${type.value}/${r.data.postId}`)
  else url.value = r.data.url
}
onMounted(async () => {
  if (isNew.value) { m.value = { title: '', slug: '', summary: '', content: '', imagePath: '', sortOrder: 0, isActive: true, seoTitle: '', seoDescription: '' }; return }
  const r = await api.get(`/posts/${id.value}`)
  if (r?.success) { m.value = r.data.post; url.value = r.data.url }
})
</script>
