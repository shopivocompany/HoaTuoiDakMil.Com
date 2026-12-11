<template>
  <AdminLayout>
    <PageHeader title="Trang nội dung" desc="Giới thiệu, Liên hệ, chính sách… Trang hệ thống không xóa được.">
      <router-link to="/pages/new" class="btn btn-primary"><Plus class="h-4 w-4" /> Thêm trang</router-link>
    </PageHeader>
    <div class="card overflow-x-auto">
      <table class="tbl">
        <thead><tr><th>Tiêu đề</th><th>Đường dẫn</th><th>Menu</th><th>Chân trang</th><th>Trạng thái</th><th></th></tr></thead>
        <tbody>
          <tr v-for="p in list" :key="p.pageId">
            <td><router-link :to="`/pages/${p.pageId}`" class="font-medium hover:text-brand-600">{{ p.title }}</router-link> <span v-if="p.isSystem" class="badge badge-gray ms-1">hệ thống</span></td>
            <td class="text-xs text-gray-500">{{ p.url }}</td>
            <td>{{ p.showInMenu ? '✓' : '' }}</td>
            <td>{{ p.showInFooter ? '✓' : '' }}</td>
            <td><span :class="['badge', p.isActive ? 'badge-green' : 'badge-gray']">{{ p.isActive ? 'Hiện' : 'Ẩn' }}</span></td>
            <td class="whitespace-nowrap text-right">
              <a :href="p.url" target="_blank" class="btn btn-light btn-sm"><ExternalLink class="h-3.5 w-3.5" /></a>
              <button v-if="!p.isSystem" class="btn btn-light btn-sm ms-1 text-error-600" @click="remove(p)"><Trash2 class="h-3.5 w-3.5" /></button>
            </td>
          </tr>
        </tbody>
      </table>
    </div>
  </AdminLayout>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { Plus, ExternalLink, Trash2 } from 'lucide-vue-next'
import AdminLayout from '@/components/layout/AdminLayout.vue'
import PageHeader from '@/components/common/PageHeader.vue'
import { api } from '@/utils/api'
import { confirmDanger } from '@/utils/confirm'

const list = ref<any[]>([])
async function load() { list.value = (await api.get('/pages'))?.data ?? [] }
function remove(p: any) {
  confirmDanger('Xóa trang?', `“${p.title}”. Link trang sẽ tự chuyển về trang chủ.`, async () => {
    if ((await api.del(`/pages/${p.pageId}`))?.success) load()
  })
}
onMounted(load)
</script>
