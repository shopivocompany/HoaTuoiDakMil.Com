<template>
  <AdminLayout>
    <PageHeader :title="isNew ? 'Thêm sản phẩm' : `Sửa sản phẩm MS ${id}`">
      <router-link to="/products" class="btn btn-light">← Danh sách</router-link>
      <a v-if="url" :href="url" target="_blank" class="btn btn-light"><ExternalLink class="h-4 w-4" /> Xem trên web</a>
      <button class="btn btn-primary" :disabled="busy" @click="save()">{{ busy ? 'Đang lưu…' : 'Lưu' }}</button>
    </PageHeader>

    <div v-if="m" class="grid gap-5 lg:grid-cols-3">
      <div class="space-y-5 lg:col-span-2">
        <div class="card space-y-4">
          <div>
            <label class="label">Tên sản phẩm *</label>
            <input data-field="name" v-model="m.name" class="input" maxlength="200" placeholder="vd: Bó hoa sinh nhật màu hồng" />
          </div>
          <div class="grid gap-4 sm:grid-cols-2">
            <div>
              <label class="label">Kiểu dáng</label>
              <select data-field="styleId" v-model="m.styleId" class="input">
                <option :value="null">— Chưa chọn —</option>
                <option v-for="c in styles" :key="c.categoryId" :value="c.categoryId">{{ c.name }}</option>
              </select>
            </div>
            <div>
              <label class="label">Màu sắc</label>
              <select data-field="colorId" v-model="m.colorId" class="input">
                <option :value="null">— Chưa chọn —</option>
                <option v-for="c in colors" :key="c.categoryId" :value="c.categoryId">{{ c.name }}</option>
              </select>
            </div>
          </div>
          <div>
            <label class="label">Tóm tắt ngắn</label>
            <textarea data-field="summary" v-model="m.summary" class="input" rows="2" maxlength="300" placeholder="1–2 câu hiện dưới tên sản phẩm"></textarea>
          </div>
          <div>
            <label class="label">Mô tả chi tiết</label>
            <RichEditor data-field="description" v-model="m.description" folder="hoa" :height="380" />
            <p class="hint">Gợi ý: loại hoa, số bông, kích thước, dịp tặng phù hợp, ý nghĩa… Viết riêng cho từng mẫu giúp lên Google tốt hơn.</p>
          </div>
        </div>
        <div class="card">
          <h3 class="mb-3 font-semibold text-gray-800 dark:text-white">SEO</h3>
          <div class="mb-3">
            <label class="label">Đường dẫn (slug)</label>
            <div class="flex items-center gap-2">
              <span class="text-sm text-gray-500">/hoa/</span>
              <input data-field="slug" v-model="m.slug" class="input" placeholder="tự tạo từ tên" />
              <span class="text-sm text-gray-500">-{{ isNew ? 'mã' : id }}</span>
            </div>
            <p class="hint">Để trống = tự tạo theo tên. Đổi đường dẫn thì link cũ tự chuyển (301) sang link mới.</p>
          </div>
          <SeoFields v-model:title="m.seoTitle" v-model:description="m.seoDescription" :fallback-title="m.name" :url="url || '/hoa/…'" />
        </div>
      </div>

      <div class="space-y-5">
        <div class="card space-y-3">
          <h3 class="font-semibold text-gray-800 dark:text-white">Hiển thị</h3>
          <Toggle data-field="isActive" v-model="m.isActive" label="Hiện trên web" />
          <Toggle data-field="isFeatured" v-model="m.isFeatured" label="Nổi bật (lên trang chủ)" />
          <div>
            <label class="label">Thứ tự</label>
            <input data-field="sortOrder" v-model.number="m.sortOrder" type="number" class="input" />
            <p class="hint">Số nhỏ đứng trước khi sắp “theo thứ tự”.</p>
          </div>
        </div>
        <div class="card space-y-3">
          <h3 class="font-semibold text-gray-800 dark:text-white">Ảnh sản phẩm</h3>
          <ImagePicker data-field="imagePath" v-model="m.imagePath" folder="hoa" :name="m.name" box-class="h-40 w-28" hint="Nên dùng ảnh dọc, tỉ lệ 2:3 (vd 800×1200)." />
        </div>
        <div class="card space-y-3">
          <h3 class="font-semibold text-gray-800 dark:text-white">Giá (không bắt buộc)</h3>
          <div>
            <label class="label">Giá bán (đồng)</label>
            <input data-field="price" v-model.number="m.price" type="number" min="0" step="1000" class="input" placeholder="để trống = Liên hệ" />
            <p v-if="m.price" class="hint">{{ fmtMoney(m.price) }}</p>
          </div>
          <div>
            <label class="label">Giá cũ (gạch ngang)</label>
            <input data-field="oldPrice" v-model.number="m.oldPrice" type="number" min="0" step="1000" class="input" />
          </div>
        </div>
        <div v-if="!isNew" class="card text-sm text-gray-500">
          Lượt xem: <b>{{ fmtNum(m.viewCount) }}</b><br />Cập nhật: {{ fmtDate(m.updatedAt) }}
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
import { fmtDate, fmtMoney, fmtNum } from '@/utils/format'

const route = useRoute()
const router = useRouter()
const id = computed(() => Number(route.params.id) || 0)
const isNew = computed(() => !id.value)
const m = ref<any>(null)
const url = ref('')
const busy = ref(false)
const cats = ref<any[]>([])
const styles = computed(() => cats.value.filter((c) => c.type === 'STYLE'))
const colors = computed(() => cats.value.filter((c) => c.type === 'COLOR'))

const blank = () => ({ name: '', slug: '', styleId: null, colorId: null, price: null, oldPrice: null, summary: '', description: '', imagePath: '', sortOrder: 0, isActive: true, isFeatured: false, seoTitle: '', seoDescription: '' })
const num = (v: any) => (v === '' || v == null ? null : Number(v))

async function save() {
  busy.value = true
  const body = { ...m.value, price: num(m.value.price), oldPrice: num(m.value.oldPrice), sortOrder: Number(m.value.sortOrder) || 0 }
  const r = isNew.value ? await api.post('/products', body) : await api.put(`/products/${id.value}`, body)
  busy.value = false
  if (!r?.success) return
  if (isNew.value) router.replace(`/products/${r.data.productId}`)
  else url.value = r.data.url
}

onMounted(async () => {
  cats.value = (await api.get('/categories'))?.data ?? []
  if (isNew.value) { m.value = blank(); return }
  const r = await api.get(`/products/${id.value}`)
  if (r?.success) { m.value = r.data.product; url.value = r.data.url }
})
</script>
