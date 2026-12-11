<template>
  <AdminLayout>
    <PageHeader title="Cấu hình website" desc="Thay đổi có hiệu lực ngay trên web, không cần sửa code.">
      <button class="btn btn-primary" :disabled="busy || !dirty" @click="save">{{ busy ? 'Đang lưu…' : dirty ? 'Lưu thay đổi' : 'Đã lưu' }}</button>
    </PageHeader>
    <div class="mb-4 flex flex-wrap gap-2">
      <button v-for="(g, i) in groups" :key="g" class="btn btn-sm" :class="i === tab ? 'btn-primary' : 'btn-light'" @click="tab = i">{{ g }}</button>
    </div>
    <div class="card space-y-5">
      <div v-for="s in shown" :key="s.key">
        <label class="label">{{ s.label }} <span v-if="s.sadOnly" class="badge badge-gray ms-1">Superadmin</span></label>
        <template v-if="s.type === 'bool'">
          <Toggle :data-field="s.key" :model-value="vals[s.key] === 'true'" :disabled="!s.canEdit" @update:model-value="(v: boolean) => (vals[s.key] = v ? 'true' : 'false')" :label="vals[s.key] === 'true' ? 'Bật' : 'Tắt'" />
        </template>
        <ImagePicker v-else-if="s.type === 'image'" :data-field="s.key" v-model="vals[s.key]" folder="chung" box-class="h-20 w-20" />
        <div v-else-if="s.type === 'color'" class="flex items-center gap-2">
          <input type="color" :data-field="s.key" v-model="vals[s.key]" class="h-10 w-14 cursor-pointer rounded border border-gray-300" :disabled="!s.canEdit" />
          <input :data-field="s.key" v-model="vals[s.key]" class="input w-32" :disabled="!s.canEdit" />
        </div>
        <RichEditor v-else-if="s.type === 'html'" :data-field="s.key" v-model="vals[s.key]" folder="chung" :height="300" />
        <textarea v-else-if="s.type === 'textarea' || s.type === 'code'" :data-field="s.key" v-model="vals[s.key]" :rows="s.type === 'code' ? 6 : 3"
          :class="['input', s.type === 'code' && 'font-mono text-xs']" :disabled="!s.canEdit"></textarea>
        <input v-else :data-field="s.key" v-model="vals[s.key]" :type="s.type === 'number' ? 'number' : 'text'" class="input" :disabled="!s.canEdit" />
        <p v-if="s.hint" class="hint">{{ s.hint }}</p>
        <p v-if="vals[s.key] !== s.default && s.canEdit && s.type !== 'html'" class="mt-1 text-xs">
          <button class="text-gray-400 hover:text-brand-600" @click="vals[s.key] = s.default">↺ Về mặc định</button>
        </p>
      </div>
      <p v-if="groups[tab] === 'Chân trang' || groups[tab] === 'Thương hiệu'" class="rounded-lg bg-gray-50 p-3 text-xs text-gray-600 dark:bg-white/5 dark:text-gray-400">
        Trong nội dung có thể gõ mã tự thay: <code v-pre>{{TEN_WEB}}</code> <code v-pre>{{TEN_SHOP}}</code> <code v-pre>{{TEN_MIEN}}</code>
        <code v-pre>{{HOTLINE}}</code> <code v-pre>{{DIA_CHI}}</code> <code v-pre>{{EMAIL}}</code> <code v-pre>{{NAM}}</code>.
        Ví dụ khi mua tên miền mới chỉ cần đổi “Tên miền” ở mục Thương hiệu.
      </p>
    </div>
  </AdminLayout>
</template>

<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref } from 'vue'
import { onBeforeRouteLeave } from 'vue-router'
import AdminLayout from '@/components/layout/AdminLayout.vue'
import PageHeader from '@/components/common/PageHeader.vue'
import Toggle from '@/components/common/Toggle.vue'
import ImagePicker from '@/components/common/ImagePicker.vue'
import RichEditor from '@/components/common/RichEditor.vue'
import { api } from '@/utils/api'
import { useAuthStore } from '@/stores/authStore'

interface Item { key: string; group: string; label: string; type: string; hint?: string; sadOnly: boolean; default: string; value: string; canEdit: boolean }
const groups = ref<string[]>([])
const items = ref<Item[]>([])
const vals = ref<Record<string, string>>({})
const orig = ref<Record<string, string>>({})
const tab = ref(0)
const busy = ref(false)
const auth = useAuthStore()

const shown = computed(() => items.value.filter((s) => s.group === groups.value[tab.value]))
const changed = computed(() => Object.keys(vals.value).filter((k) => (vals.value[k] ?? '') !== (orig.value[k] ?? '')))
const dirty = computed(() => changed.value.length > 0)

async function load() {
  const r = await api.get('/settings')
  if (!r?.success) return
  const usedGroups = new Set(r.data.items.map((s: Item) => s.group))
  groups.value = r.data.groups.filter((g: string) => usedGroups.has(g))
  items.value = r.data.items
  const v: Record<string, string> = {}
  for (const s of r.data.items as Item[]) v[s.key] = s.value ?? ''
  vals.value = v
  orig.value = { ...v }
}
async function save() {
  busy.value = true
  const body: Record<string, string> = {}
  for (const k of changed.value) body[k] = vals.value[k]
  const r = await api.put('/settings', body)
  busy.value = false
  if (r?.success) { orig.value = { ...vals.value }; auth.loadProfile() }
}
// Nhắc khi rời trang mà chưa lưu
const warn = (e: BeforeUnloadEvent) => { if (dirty.value) e.preventDefault() }
onMounted(() => { load(); window.addEventListener('beforeunload', warn) })
onBeforeUnmount(() => window.removeEventListener('beforeunload', warn))
onBeforeRouteLeave(() => !dirty.value || window.confirm('Có thay đổi chưa lưu. Rời trang?'))
</script>
