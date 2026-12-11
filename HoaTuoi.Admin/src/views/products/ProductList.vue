<template>
  <AdminLayout>
    <PageHeader title="Sản phẩm hoa" :desc="`${fmtNum(total)} sản phẩm`">
      <router-link to="/products/new" class="btn btn-primary"><Plus class="h-4 w-4" /> Thêm sản phẩm</router-link>
    </PageHeader>

    <div class="card">
      <div class="mb-4 grid gap-2 sm:grid-cols-2 lg:grid-cols-6">
        <input data-field="q" v-model="f.q" class="input lg:col-span-2" placeholder="Tìm theo tên hoặc mã (vd 125)" @keyup.enter="load(1)" />
        <select data-field="styleId" v-model="f.styleId" class="input" @change="load(1)">
          <option :value="null">Mọi kiểu dáng</option>
          <option v-for="c in styles" :key="c.categoryId" :value="c.categoryId">{{ c.name }}</option>
        </select>
        <select data-field="colorId" v-model="f.colorId" class="input" @change="load(1)">
          <option :value="null">Mọi màu</option>
          <option v-for="c in colors" :key="c.categoryId" :value="c.categoryId">{{ c.name }}</option>
        </select>
        <select data-field="status" v-model="f.status" class="input" @change="load(1)">
          <option value="">Mọi trạng thái</option>
          <option value="active">Đang hiện</option>
          <option value="hidden">Đang ẩn</option>
          <option value="featured">Nổi bật</option>
          <option value="noprice">Chưa có giá</option>
          <option value="nodesc">Chưa có mô tả</option>
        </select>
        <select data-field="sort" v-model="f.sort" class="input" @change="load(1)">
          <option value="new">Mới nhất</option>
          <option value="old">Cũ nhất</option>
          <option value="view">Xem nhiều</option>
          <option value="sort">Theo thứ tự</option>
        </select>
      </div>

      <div v-if="sel.length" class="mb-3 flex flex-wrap items-center gap-2 rounded-lg bg-brand-50 px-3 py-2 text-sm dark:bg-brand-500/10">
        <b>Đã chọn {{ sel.length }}:</b>
        <button class="btn btn-light btn-sm" @click="bulk('show')">Hiện</button>
        <button class="btn btn-light btn-sm" @click="bulk('hide')">Ẩn</button>
        <button class="btn btn-light btn-sm" @click="bulk('feature')">Đặt nổi bật</button>
        <button class="btn btn-light btn-sm" @click="bulk('unfeature')">Bỏ nổi bật</button>
        <select class="input h-8 w-auto text-xs" @change="bulkCat('style', $event)">
          <option value="">Đổi kiểu dáng…</option>
          <option v-for="c in styles" :key="c.categoryId" :value="c.categoryId">{{ c.name }}</option>
        </select>
        <select class="input h-8 w-auto text-xs" @change="bulkCat('color', $event)">
          <option value="">Đổi màu…</option>
          <option v-for="c in colors" :key="c.categoryId" :value="c.categoryId">{{ c.name }}</option>
        </select>
        <button class="btn btn-sm ms-auto" @click="sel = []">Bỏ chọn</button>
      </div>

      <div class="overflow-x-auto">
        <table class="tbl">
          <thead>
            <tr>
              <th class="w-8"><input type="checkbox" :checked="allSel" @change="toggleAll" /></th>
              <th class="w-16">Ảnh</th>
              <th>Mã · Tên</th>
              <th class="hidden md:table-cell">Kiểu / Màu</th>
              <th class="hidden text-right sm:table-cell">Giá</th>
              <th class="hidden text-right sm:table-cell">Lượt xem</th>
              <th>Trạng thái</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="p in items" :key="p.productId">
              <td><input type="checkbox" :value="p.productId" data-field="sel" v-model="sel" /></td>
              <td><img :src="img(p.imagePath)" class="h-14 w-10 rounded object-cover" loading="lazy" /></td>
              <td>
                <router-link :to="`/products/${p.productId}`" class="font-medium text-gray-800 hover:text-brand-600 dark:text-white/90">
                  <span class="text-brand-600">MS {{ p.productId }}</span> · {{ p.name }}
                </router-link>
              </td>
              <td class="hidden text-xs md:table-cell">{{ catName(p.styleId) }}<br /><span class="text-gray-400">{{ catName(p.colorId) }}</span></td>
              <td class="hidden text-right sm:table-cell">{{ p.price ? fmtMoney(p.price) : '—' }}</td>
              <td class="hidden text-right sm:table-cell">{{ fmtNum(p.viewCount) }}</td>
              <td>
                <span :class="['badge', p.isActive ? 'badge-green' : 'badge-gray']">{{ p.isActive ? 'Hiện' : 'Ẩn' }}</span>
                <span v-if="p.isFeatured" class="badge badge-pink ms-1">Nổi bật</span>
              </td>
              <td class="whitespace-nowrap text-right">
                <a :href="p.url" target="_blank" class="btn btn-light btn-sm" title="Xem trên web"><ExternalLink class="h-3.5 w-3.5" /></a>
                <button class="btn btn-light btn-sm ms-1 text-error-600" title="Xóa" @click="remove(p)"><Trash2 class="h-3.5 w-3.5" /></button>
              </td>
            </tr>
            <tr v-if="!loading && !items.length"><td colspan="8" class="py-10 text-center text-gray-500">Không có sản phẩm phù hợp.</td></tr>
          </tbody>
        </table>
      </div>
      <Pager :page="page" :page-size="pageSize" :total="total" @change="load" />
    </div>
  </AdminLayout>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useRoute } from 'vue-router'
import { Plus, ExternalLink, Trash2 } from 'lucide-vue-next'
import AdminLayout from '@/components/layout/AdminLayout.vue'
import PageHeader from '@/components/common/PageHeader.vue'
import Pager from '@/components/common/Pager.vue'
import { api } from '@/utils/api'
import { fmtMoney, fmtNum, img } from '@/utils/format'
import { confirmDanger } from '@/utils/confirm'

const route = useRoute()
const items = ref<any[]>([])
const total = ref(0)
const page = ref(1)
const pageSize = 30
const loading = ref(false)
const sel = ref<number[]>([])
const cats = ref<any[]>([])
const styles = computed(() => cats.value.filter((c) => c.type === 'STYLE'))
const colors = computed(() => cats.value.filter((c) => c.type === 'COLOR'))
const catName = (id?: number) => cats.value.find((c) => c.categoryId === id)?.name ?? ''

// Bộ lọc được nhớ trong phiên để quay lại từ trang sửa vẫn giữ nguyên
const saved = JSON.parse(sessionStorage.getItem('htdm_product_filter') || '{}')
const f = reactive({ q: '', styleId: null as number | null, colorId: null as number | null, status: '', sort: 'new', ...saved })
if (typeof route.query.status === 'string') f.status = route.query.status

async function load(p = page.value) {
  page.value = p
  loading.value = true
  sessionStorage.setItem('htdm_product_filter', JSON.stringify({ ...f, page: p }))
  const r = await api.get('/products', { page: p, pageSize, ...f, styleId: f.styleId ?? undefined, colorId: f.colorId ?? undefined })
  loading.value = false
  if (r?.success) { items.value = r.data.items; total.value = r.data.total }
}
const allSel = computed(() => items.value.length > 0 && items.value.every((p) => sel.value.includes(p.productId)))
const toggleAll = () => (sel.value = allSel.value ? [] : items.value.map((p) => p.productId))

async function bulk(action: string, value?: number) {
  const r = await api.post('/products/bulk', { ids: sel.value, action, value })
  if (r?.success) { sel.value = []; load() }
}
function bulkCat(action: string, e: Event) {
  const el = e.target as HTMLSelectElement
  if (el.value) bulk(action, Number(el.value))
  el.value = ''
}
function remove(p: any) {
  confirmDanger('Xóa sản phẩm?', `MS ${p.productId} · ${p.name}. Link cũ sẽ tự chuyển về danh mục. Nếu chỉ muốn tạm ngừng, hãy chọn "Ẩn" thay vì xóa.`, async () => {
    if ((await api.del(`/products/${p.productId}`))?.success) load()
  })
}

onMounted(async () => {
  cats.value = (await api.get('/categories'))?.data ?? []
  load(saved.page || 1)
})
</script>
