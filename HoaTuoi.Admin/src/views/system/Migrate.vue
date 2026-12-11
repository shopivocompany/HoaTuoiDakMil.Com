<template>
  <AdminLayout>
    <PageHeader title="Chuyển dữ liệu web cũ" desc="Đọc dữ liệu web cũ, so với web mới, rồi bổ sung phần còn thiếu. Chạy lại nhiều lần không bị trùng." />

    <div class="grid gap-5 lg:grid-cols-2">
      <div class="card space-y-4">
        <h3 class="font-semibold text-gray-800 dark:text-white">1. Nguồn dữ liệu cũ</h3>
        <div class="flex flex-wrap gap-4 text-sm">
          <label class="flex items-center gap-2"><input type="radio" value="db" data-field="source" v-model="f.source" /> CSDL web cũ (đọc trực tiếp, mới nhất)</label>
          <label class="flex items-center gap-2"><input type="radio" value="seed" data-field="source" v-model="f.source" /> Bản sao kèm bộ cài (lấy lúc 11/12/2026)</label>
        </div>
        <template v-if="f.source === 'db'">
          <div class="grid gap-3 sm:grid-cols-2">
            <div><label class="label">Máy chủ CSDL</label><input data-field="server" v-model="f.server" class="input" placeholder="vd localhost hoặc .\MSSQLSERVER2019" /></div>
            <div><label class="label">Tên CSDL cũ</label><input data-field="database" v-model="f.database" class="input" placeholder="vd hoatuoidakmil" /></div>
            <div><label class="label">Tài khoản</label><input data-field="user" v-model="f.user" class="input" autocomplete="off" /></div>
            <div><label class="label">Mật khẩu</label><input data-field="password" v-model="f.password" type="password" class="input" autocomplete="new-password" /></div>
          </div>
          <p class="hint">Xem trong Plesk → Databases của web cũ. Mật khẩu chỉ dùng cho lần chuyển này, không được lưu lại.</p>
        </template>
        <button class="btn btn-light" :disabled="!!busy" @click="compare">{{ busy === 'compare' ? 'Đang đọc…' : 'Kiểm tra & so sánh' }}</button>

        <table v-if="cmp" class="tbl">
          <thead><tr><th>Loại</th><th class="text-right">Web cũ</th><th class="text-right">Web mới</th><th class="text-right">Còn thiếu</th></tr></thead>
          <tbody>
            <tr v-for="r in cmp" :key="r.name">
              <td>{{ r.name }}</td>
              <td class="text-right">{{ r.oldCount < 0 ? '' : r.oldCount }}</td>
              <td class="text-right">{{ r.newCount }}</td>
              <td class="text-right" :class="r.missing > 0 && 'font-bold text-error-600'">{{ r.missing < 0 ? '' : r.missing }}</td>
            </tr>
          </tbody>
        </table>
      </div>

      <div class="space-y-5">
        <div class="card space-y-4">
          <h3 class="font-semibold text-gray-800 dark:text-white">2. Chuyển dữ liệu</h3>
          <label class="flex items-start gap-2 text-sm"><input type="radio" value="fill" data-field="mode" v-model="f.mode" class="mt-1" />
            <span><b>Bổ sung (an toàn)</b> — thêm mục còn thiếu, điền các ô đang trống. Không đụng tới những gì bạn đã sửa ở web mới.</span></label>
          <label class="flex items-start gap-2 text-sm"><input type="radio" value="overwrite" data-field="mode" v-model="f.mode" class="mt-1" />
            <span><b>Ghi đè theo web cũ</b> — lấy lại tên, nội dung, ảnh, trạng thái từ web cũ cho mọi mục có ở web cũ (đường dẫn giữ nguyên). Những gì đã sửa ở web mới sẽ mất.</span></label>
          <button class="btn" :class="f.mode === 'overwrite' ? 'btn-danger' : 'btn-primary'" :disabled="!!busy" @click="run">
            {{ busy === 'run' ? 'Đang chuyển…' : 'Chuyển dữ liệu' }}
          </button>
          <p v-if="result" class="rounded-lg bg-success-50 p-3 text-sm text-success-700 dark:bg-success-500/10">{{ result }}</p>
        </div>

        <div class="card space-y-4">
          <h3 class="font-semibold text-gray-800 dark:text-white">3. Ảnh</h3>
          <p class="text-sm text-gray-600 dark:text-gray-400">
            Web đang dùng <b>{{ img?.total ?? '…' }}</b> ảnh, thiếu tệp <b :class="img?.missing ? 'text-error-600' : ''">{{ img?.missing ?? '…' }}</b> ảnh.
            Ảnh thiếu có thể tải thẳng từ web cũ khi web cũ còn chạy.
          </p>
          <div class="flex flex-wrap gap-2">
            <input data-field="oldUrl" v-model="oldUrl" class="input flex-1" placeholder="https://hoatuoidakmil.com" />
            <button class="btn btn-primary" :disabled="!!busy || !img?.missing" @click="download">{{ busy === 'img' ? 'Đang tải…' : 'Tải ảnh còn thiếu' }}</button>
          </div>
          <details v-if="img?.list?.length" class="text-xs text-gray-500">
            <summary class="cursor-pointer">Danh sách ảnh thiếu</summary>
            <ul class="mt-1 max-h-48 overflow-auto"><li v-for="u in img.list" :key="u">{{ u }}</li></ul>
          </details>
        </div>
      </div>
    </div>
  </AdminLayout>
</template>

<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import AdminLayout from '@/components/layout/AdminLayout.vue'
import PageHeader from '@/components/common/PageHeader.vue'
import { api, errorText } from '@/utils/api'
import { useToastStore } from '@/stores/toastStore'
import { confirmDanger } from '@/utils/confirm'

const f = reactive({ source: 'db', server: '', database: '', user: '', password: '', mode: 'fill' })
const busy = ref<'' | 'compare' | 'run' | 'img'>('')
const cmp = ref<any[] | null>(null)
const result = ref('')
const img = ref<any>(null)
const oldUrl = ref('https://hoatuoidakmil.com')

async function compare() {
  busy.value = 'compare'
  const r = await api.post('/migrate/compare', f, false)
  busy.value = ''
  if (r?.success) cmp.value = r.data
}
async function doRun() {
  busy.value = 'run'
  result.value = ''
  const r = await api.post('/migrate/run', f)
  busy.value = ''
  if (r?.success) { result.value = r.message; compare(); loadImages() }
}
function run() {
  if (f.mode === 'overwrite') confirmDanger('Ghi đè theo web cũ?', 'Nội dung đã sửa ở web mới (với các mục có ở web cũ) sẽ bị thay bằng nội dung web cũ.', doRun, 'Ghi đè')
  else doRun()
}
async function loadImages() { img.value = (await api.get('/migrate/images'))?.data }
async function download() {
  busy.value = 'img'
  const r = await api.raw.post('/migrate/images', { oldSiteUrl: oldUrl.value }, { timeout: 600000 }).catch((e) => { useToastStore().showToast(errorText(e), 'error', 6000); return null }) as any
  busy.value = ''
  if (r?.success) result.value = `Ảnh: tải được ${r.data.downloaded}, không tải được ${r.data.failed}.`
  loadImages()
}
onMounted(loadImages)
</script>
