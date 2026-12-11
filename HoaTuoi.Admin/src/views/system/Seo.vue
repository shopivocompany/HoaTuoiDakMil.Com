<template>
  <AdminLayout>
    <PageHeader title="SEO & chuyển hướng" desc="Giữ thứ hạng Google khi đổi link; thay chữ hàng loạt trong toàn bộ nội dung.">
      <a href="/sitemap.xml" target="_blank" class="btn btn-light">sitemap.xml</a>
      <a href="/robots.txt" target="_blank" class="btn btn-light">robots.txt</a>
    </PageHeader>
    <div class="mb-4 flex gap-2">
      <button class="btn btn-sm" :class="tab === 0 ? 'btn-primary' : 'btn-light'" @click="tab = 0">Chuyển hướng 301</button>
      <button class="btn btn-sm" :class="tab === 1 ? 'btn-primary' : 'btn-light'" @click="tab = 1">Tìm & thay chữ</button>
    </div>

    <div v-if="tab === 0" class="card">
      <p class="mb-3 text-sm text-gray-600 dark:text-gray-400">
        Link web cũ (.aspx) đã tự chuyển theo quy tắc sẵn. Khi đổi đường dẫn hay xóa sản phẩm/bài, hệ thống tự thêm dòng “tự động”.
        Thêm tay khi bạn biết một link cũ cụ thể cần chuyển.
      </p>
      <div class="mb-4 grid gap-2 sm:grid-cols-[1fr_1fr_auto]">
        <input data-field="fromPath" v-model="nf.fromPath" class="input" placeholder="Link cũ, vd /khuyen-mai.aspx" />
        <input data-field="toPath" v-model="nf.toPath" class="input" placeholder="Chuyển tới, vd /san-pham" />
        <button class="btn btn-primary" @click="add">Thêm</button>
      </div>
      <input data-field="filter" v-model="filter" class="input mb-3 sm:w-72" placeholder="Lọc…" />
      <div class="overflow-x-auto">
        <table class="tbl">
          <thead><tr><th>Link cũ</th><th>Chuyển tới</th><th class="text-right">Lượt</th><th>Lần cuối</th><th>Loại</th><th></th></tr></thead>
          <tbody>
            <tr v-for="r in shown" :key="r.redirectId">
              <td class="break-all text-xs">{{ r.fromPath }}</td>
              <td class="break-all text-xs"><a :href="r.toPath" target="_blank" class="link">{{ r.toPath }}</a></td>
              <td class="text-right">{{ r.hitCount }}</td>
              <td class="text-xs">{{ fmtDate(r.lastHitAt) }}</td>
              <td><span :class="['badge', r.isAuto ? 'badge-gray' : 'badge-green']">{{ r.isAuto ? 'tự động' : 'thêm tay' }}</span></td>
              <td class="text-right"><button class="btn btn-light btn-sm text-error-600" @click="remove(r)"><Trash2 class="h-3.5 w-3.5" /></button></td>
            </tr>
            <tr v-if="!shown.length"><td colspan="6" class="py-6 text-center text-gray-500">Chưa có.</td></tr>
          </tbody>
        </table>
      </div>
    </div>

    <div v-else class="card space-y-4">
      <p class="text-sm text-gray-600 dark:text-gray-400">
        Thay một đoạn chữ ở mọi sản phẩm, bài viết, trang, danh mục. Ví dụ đổi số điện thoại cũ, đổi “TT. Đắk Mil” thành “xã Đức Lập”.
        Phân biệt chữ hoa/thường. Bấm “Xem trước” để biết sẽ đổi ở đâu trước khi thay thật.
      </p>
      <div class="grid gap-3 sm:grid-cols-2">
        <div><label class="label">Tìm chữ</label><input data-field="find" v-model="rp.find" class="input" /></div>
        <div><label class="label">Thay bằng</label><input data-field="replace" v-model="rp.replace" class="input" /></div>
      </div>
      <div class="flex gap-2">
        <button class="btn btn-light" :disabled="rp.find.trim().length < 3" @click="replace(false)">Xem trước</button>
        <button class="btn btn-danger" :disabled="!preview?.count" @click="applyReplace">Thay tất cả ({{ preview?.count ?? 0 }} chỗ)</button>
      </div>
      <div v-if="preview" class="rounded-lg bg-gray-50 p-3 text-sm dark:bg-white/5">
        <b>{{ preview.count }}</b> chỗ:
        <ul class="mt-1 list-disc pl-5 text-xs"><li v-for="(p, i) in preview.places" :key="i">{{ p }}</li></ul>
      </div>
    </div>
  </AdminLayout>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref, watch } from 'vue'
import { Trash2 } from 'lucide-vue-next'
import AdminLayout from '@/components/layout/AdminLayout.vue'
import PageHeader from '@/components/common/PageHeader.vue'
import { api } from '@/utils/api'
import { fmtDate } from '@/utils/format'
import { confirmDanger } from '@/utils/confirm'

const tab = ref(0)
const list = ref<any[]>([])
const filter = ref('')
const nf = reactive({ fromPath: '', toPath: '' })
const shown = computed(() => {
  const f = filter.value.toLowerCase()
  return f ? list.value.filter((r) => r.fromPath.toLowerCase().includes(f) || r.toPath.toLowerCase().includes(f)) : list.value
})
async function load() { list.value = (await api.get('/seo/redirects'))?.data ?? [] }
async function add() {
  const r = await api.post('/seo/redirects', nf)
  if (r?.success) { nf.fromPath = ''; nf.toPath = ''; load() }
}
function remove(r: any) { confirmDanger('Xóa chuyển hướng?', `${r.fromPath} → ${r.toPath}`, async () => { if ((await api.del(`/seo/redirects/${r.redirectId}`))?.success) load() }) }

const rp = reactive({ find: '', replace: '' })
const preview = ref<{ count: number; places: string[] } | null>(null)
watch(() => [rp.find, rp.replace], () => (preview.value = null))
async function replace(apply: boolean) {
  const r = await api.post('/seo/replace', { ...rp, apply }, apply)
  if (r?.success) preview.value = apply ? null : r.data
}
function applyReplace() {
  confirmDanger('Thay chữ hàng loạt?', `Thay “${rp.find}” bằng “${rp.replace}” ở ${preview.value?.count} chỗ. Thao tác ghi vào nhật ký nhưng không tự hoàn tác được.`, () => replace(true), 'Thay tất cả')
}
onMounted(load)
</script>
