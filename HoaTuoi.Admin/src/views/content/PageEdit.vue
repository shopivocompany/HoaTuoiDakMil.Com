<template>
  <AdminLayout>
    <PageHeader :title="isNew ? 'Thêm trang' : 'Sửa trang: ' + (m?.title ?? '')">
      <router-link to="/pages" class="btn btn-light">← Danh sách</router-link>
      <a v-if="url" :href="url" target="_blank" class="btn btn-light"><ExternalLink class="h-4 w-4" /> Xem trên web</a>
      <button class="btn btn-primary" :disabled="busy" @click="save">{{ busy ? 'Đang lưu…' : 'Lưu' }}</button>
    </PageHeader>
    <div v-if="m" class="grid gap-5 lg:grid-cols-3">
      <div class="space-y-5 lg:col-span-2">
        <div class="card space-y-4">
          <div><label class="label">Tiêu đề *</label><input data-field="title" v-model="m.title" class="input" maxlength="200" /></div>
          <div>
            <label class="label">Nội dung</label>
            <RichEditor data-field="content" v-model="m.content" folder="trang" :height="560" />
            <p class="hint">
              Có thể gõ mã tự thay: <code v-pre>{{TEN_WEB}}</code>, <code v-pre>{{TEN_SHOP}}</code>, <code v-pre>{{TEN_MIEN}}</code>, <code v-pre>{{HOTLINE}}</code>,
              <code v-pre>{{DIA_CHI}}</code>, <code v-pre>{{EMAIL}}</code>, <code v-pre>{{NAM}}</code> — đổi trong Cấu hình là mọi trang tự đổi theo.
            </p>
          </div>
        </div>
        <div class="card">
          <h3 class="mb-3 font-semibold text-gray-800 dark:text-white">SEO</h3>
          <div class="mb-3">
            <label class="label">Đường dẫn</label>
            <div class="flex items-center gap-2"><span class="text-sm text-gray-500">/</span><input data-field="slug" v-model="m.slug" class="input" :disabled="m.isSystem" placeholder="tự tạo từ tiêu đề" /></div>
            <p v-if="m.isSystem" class="hint">Trang hệ thống giữ cố định đường dẫn.</p>
          </div>
          <SeoFields v-model:title="m.seoTitle" v-model:description="m.seoDescription" :fallback-title="m.title" :url="url" />
        </div>
      </div>
      <div class="card h-fit space-y-3">
        <Toggle data-field="isActive" v-model="m.isActive" label="Hiện trên web" :disabled="m.isSystem" />
        <Toggle data-field="showInMenu" v-model="m.showInMenu" label="Hiện trên menu chính" />
        <Toggle data-field="showInFooter" v-model="m.showInFooter" label="Hiện ở chân trang" />
        <div><label class="label">Thứ tự</label><input data-field="sortOrder" v-model.number="m.sortOrder" type="number" class="input" /></div>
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
import SeoFields from '@/components/common/SeoFields.vue'
import Toggle from '@/components/common/Toggle.vue'
import { api } from '@/utils/api'

const route = useRoute()
const router = useRouter()
const id = computed(() => Number(route.params.id) || 0)
const isNew = computed(() => !id.value)
const m = ref<any>(null)
const url = ref('')
const busy = ref(false)

async function save() {
  busy.value = true
  const body = { ...m.value, sortOrder: Number(m.value.sortOrder) || 0 }
  const r = isNew.value ? await api.post('/pages', body) : await api.put(`/pages/${id.value}`, body)
  busy.value = false
  if (r?.success && isNew.value) router.replace(`/pages/${r.data.pageId}`)
}
onMounted(async () => {
  if (isNew.value) { m.value = { title: '', slug: '', content: '', showInMenu: false, showInFooter: true, sortOrder: 10, isActive: true, seoTitle: '', seoDescription: '' }; return }
  const r = await api.get(`/pages/${id.value}`)
  if (r?.success) { m.value = r.data.page; url.value = r.data.url }
})
</script>
