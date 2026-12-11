<template>
  <AdminLayout>
    <PageHeader :title="label" :desc="`${list.length} bài`">
      <input data-field="q" v-model="q" class="input w-56" placeholder="Tìm tiêu đề…" @keyup.enter="load" />
      <router-link :to="`/posts/${type}/new`" class="btn btn-primary"><Plus class="h-4 w-4" /> Viết bài mới</router-link>
    </PageHeader>
    <div class="card overflow-x-auto">
      <table class="tbl">
        <thead><tr><th class="w-16">Ảnh</th><th>Tiêu đề</th><th class="hidden text-right sm:table-cell">Lượt xem</th><th class="hidden md:table-cell">Cập nhật</th><th>Trạng thái</th><th></th></tr></thead>
        <tbody>
          <tr v-for="p in list" :key="p.postId">
            <td><img :src="img(p.imagePath)" class="h-10 w-12 rounded object-cover" loading="lazy" /></td>
            <td><router-link :to="`/posts/${type}/${p.postId}`" class="font-medium hover:text-brand-600">{{ p.title }}</router-link></td>
            <td class="hidden text-right sm:table-cell">{{ fmtNum(p.viewCount) }}</td>
            <td class="hidden text-xs md:table-cell">{{ fmtDate(p.updatedAt, false) }}</td>
            <td><span :class="['badge', p.isActive ? 'badge-green' : 'badge-gray']">{{ p.isActive ? 'Hiện' : 'Ẩn' }}</span></td>
            <td class="whitespace-nowrap text-right">
              <a :href="p.url" target="_blank" class="btn btn-light btn-sm"><ExternalLink class="h-3.5 w-3.5" /></a>
              <button class="btn btn-light btn-sm ms-1 text-error-600" @click="remove(p)"><Trash2 class="h-3.5 w-3.5" /></button>
            </td>
          </tr>
          <tr v-if="!list.length"><td colspan="6" class="py-8 text-center text-gray-500">Chưa có bài nào.</td></tr>
        </tbody>
      </table>
    </div>
  </AdminLayout>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import { Plus, ExternalLink, Trash2 } from 'lucide-vue-next'
import AdminLayout from '@/components/layout/AdminLayout.vue'
import PageHeader from '@/components/common/PageHeader.vue'
import { api } from '@/utils/api'
import { fmtDate, fmtNum, img } from '@/utils/format'
import { confirmDanger } from '@/utils/confirm'

const route = useRoute()
const type = computed(() => String(route.params.type))
const label = computed(() => (type.value === 'MEANING' ? 'Ý nghĩa hoa' : 'Tin tức / bài viết'))
const list = ref<any[]>([])
const q = ref('')
async function load() { list.value = (await api.get('/posts', { type: type.value, q: q.value || undefined }))?.data ?? [] }
function remove(p: any) {
  confirmDanger('Xóa bài viết?', `“${p.title}”. Link bài sẽ tự chuyển về trang danh sách.`, async () => {
    if ((await api.del(`/posts/${p.postId}`))?.success) load()
  })
}
onMounted(load)
</script>
