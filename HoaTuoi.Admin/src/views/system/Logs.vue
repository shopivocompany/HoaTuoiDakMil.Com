<template>
  <AdminLayout>
    <PageHeader title="Nhật ký" desc="Ai đã thêm / sửa / xóa gì, và lịch sử đăng nhập." />
    <div class="mb-4 flex gap-2">
      <button class="btn btn-sm" :class="tab === 0 ? 'btn-primary' : 'btn-light'" @click="switchTab(0)">Thao tác</button>
      <button class="btn btn-sm" :class="tab === 1 ? 'btn-primary' : 'btn-light'" @click="switchTab(1)">Đăng nhập</button>
    </div>
    <div class="card">
      <div v-if="tab === 0" class="mb-3 grid gap-2 sm:grid-cols-3">
        <select data-field="table" v-model="table" class="input" @change="load(1)">
          <option value="">Mọi loại dữ liệu</option>
          <option v-for="(v, k) in tables" :key="k" :value="k">{{ v }}</option>
        </select>
        <input data-field="q" v-model="q" class="input" placeholder="Mã bản ghi hoặc chữ trong nội dung" @keyup.enter="load(1)" />
      </div>
      <div class="overflow-x-auto">
        <table v-if="tab === 0" class="tbl">
          <thead><tr><th>Thời gian</th><th>Người làm</th><th>Thao tác</th><th>Dữ liệu</th><th></th></tr></thead>
          <tbody>
            <template v-for="l in items" :key="l.logId">
              <tr>
                <td class="whitespace-nowrap text-xs">{{ fmtDate(l.createdAt) }}</td>
                <td>{{ l.adminName }}</td>
                <td><span :class="['badge', actionClass(l.actionType)]">{{ actions[l.actionType] ?? l.actionType }}</span></td>
                <td>{{ tables[l.tableName] ?? l.tableName }} #{{ l.recordId }}</td>
                <td class="text-right"><button class="btn btn-light btn-sm" @click="openId = openId === l.logId ? null : l.logId">{{ openId === l.logId ? 'Ẩn' : 'Chi tiết' }}</button></td>
              </tr>
              <tr v-if="openId === l.logId">
                <td colspan="5" class="bg-gray-50 dark:bg-white/5">
                  <table class="w-full text-xs">
                    <tr class="text-gray-500"><th class="w-40 text-left">Trường</th><th class="text-left">Trước</th><th class="text-left">Sau</th></tr>
                    <tr v-for="row in diff(l)" :key="row.k" class="align-top">
                      <td class="py-1 font-medium">{{ row.k }}</td>
                      <td class="break-all py-1 text-error-600">{{ row.o }}</td>
                      <td class="break-all py-1 text-success-700">{{ row.n }}</td>
                    </tr>
                  </table>
                </td>
              </tr>
            </template>
          </tbody>
        </table>
        <table v-else class="tbl">
          <thead><tr><th>Thời gian</th><th>Tên đăng nhập</th><th>Kết quả</th><th>IP</th><th class="hidden md:table-cell">Trình duyệt</th></tr></thead>
          <tbody>
            <tr v-for="l in items" :key="l.loginId">
              <td class="whitespace-nowrap text-xs">{{ fmtDate(l.createdAt) }}</td>
              <td>{{ l.username }}</td>
              <td><span :class="['badge', l.isSuccess ? 'badge-green' : 'badge-pink']">{{ l.isSuccess ? 'Thành công' : 'Sai mật khẩu' }}</span></td>
              <td class="text-xs">{{ l.ipAddress }}</td>
              <td class="hidden max-w-xs truncate text-xs text-gray-500 md:table-cell" :title="l.userAgent">{{ l.userAgent }}</td>
            </tr>
          </tbody>
        </table>
      </div>
      <Pager :page="page" :page-size="50" :total="total" @change="load" />
    </div>
  </AdminLayout>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue'
import AdminLayout from '@/components/layout/AdminLayout.vue'
import PageHeader from '@/components/common/PageHeader.vue'
import Pager from '@/components/common/Pager.vue'
import { api } from '@/utils/api'
import { fmtDate } from '@/utils/format'

const tab = ref(0)
const items = ref<any[]>([])
const total = ref(0)
const page = ref(1)
const table = ref('')
const q = ref('')
const openId = ref<number | null>(null)
const tables: Record<string, string> = {
  OldSite: 'Chuyển dữ liệu web cũ', Products: 'Sản phẩm', Categories: 'Danh mục', Posts: 'Bài viết', Pages: 'Trang', Slides: 'Ảnh trình chiếu', Support_Contacts: 'Người hỗ trợ',
  System_Configs: 'Cấu hình', Url_Redirects: 'Chuyển hướng', Admins: 'Tài khoản', Roles: 'Vai trò', Role_Permissions: 'Phân quyền',
}
const actions: Record<string, string> = { Added: 'Thêm', Modified: 'Sửa', Deleted: 'Xóa', SYNC: 'Chuyển dữ liệu' }
const actionClass = (a: string) => (a === 'Deleted' ? 'badge-pink' : a === 'Added' ? 'badge-green' : 'badge-gray')

function parse(s?: string) { try { return s ? JSON.parse(s) : {} } catch { return { '(nội dung)': s } } }
function short(v: any) { const s = v == null ? '' : typeof v === 'string' ? v : JSON.stringify(v); return s.length > 300 ? s.slice(0, 300) + '…' : s }
function diff(l: any) {
  const o = parse(l.oldValues), n = parse(l.newValues)
  return [...new Set([...Object.keys(o), ...Object.keys(n)])].map((k) => ({ k, o: short(o[k]), n: short(n[k]) }))
}
async function load(p = 1) {
  page.value = p
  const r = tab.value === 0
    ? await api.get('/logs', { page: p, pageSize: 50, table: table.value || undefined, q: q.value || undefined })
    : await api.get('/logs/logins', { page: p, pageSize: 50 })
  items.value = r?.data?.items ?? []
  total.value = r?.data?.total ?? 0
}
function switchTab(t: number) { tab.value = t; items.value = []; load(1) }
onMounted(() => load(1))
</script>
