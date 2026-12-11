<template>
  <div>
    <div class="flex items-start gap-3">
      <div class="relative shrink-0 overflow-hidden rounded-lg border border-gray-200 bg-gray-50 dark:border-gray-700 dark:bg-gray-800" :class="boxClass">
        <img :src="img(modelValue)" class="h-full w-full object-cover" alt="" @click="modelValue && preview()" />
        <div v-if="busy" class="absolute inset-0 flex items-center justify-center bg-white/70 text-xs dark:bg-black/60">Đang tải…</div>
      </div>
      <div class="flex min-w-0 flex-1 flex-col gap-2">
        <div class="flex flex-wrap gap-2">
          <label class="btn btn-primary btn-sm cursor-pointer">
            <Upload class="h-3.5 w-3.5" /> Tải ảnh lên
            <input type="file" accept="image/jpeg,image/png,image/gif,image/webp" class="hidden" @change="onFile" />
          </label>
          <button type="button" class="btn btn-light btn-sm" @click="openLib"><ImageIcon class="h-3.5 w-3.5" /> Ảnh đã tải</button>
          <button v-if="modelValue" type="button" class="btn btn-light btn-sm text-error-600" @click="emit('update:modelValue', '')">Bỏ ảnh</button>
        </div>
        <input class="input h-8 text-xs" :value="modelValue" placeholder="hoặc dán đường dẫn ảnh" @change="emit('update:modelValue', ($event.target as HTMLInputElement).value.trim())" />
        <p v-if="hint" class="hint">{{ hint }}</p>
      </div>
    </div>

    <Modal v-model="libOpen" title="Chọn ảnh đã tải lên" width="max-w-4xl">
      <p v-if="!lib.length" class="text-sm text-gray-500">Chưa có ảnh nào trong mục này.</p>
      <div class="grid grid-cols-3 gap-3 sm:grid-cols-5">
        <button v-for="f in lib" :key="f.url" type="button" class="overflow-hidden rounded-lg border-2 border-transparent hover:border-brand-500" @click="pick(f.url)">
          <img :src="f.url" class="aspect-square w-full object-cover" loading="lazy" />
        </button>
      </div>
    </Modal>
  </div>
</template>

<script setup lang="ts">
import { ref } from 'vue'
import { Upload, Image as ImageIcon } from 'lucide-vue-next'
import Modal from './Modal.vue'
import { api } from '@/utils/api'
import { img, slugify } from '@/utils/format'
import { useToastStore } from '@/stores/toastStore'

const props = withDefaults(defineProps<{ modelValue?: string | null; folder: string; name?: string; hint?: string; boxClass?: string }>(), {
  boxClass: 'h-28 w-28',
})
const emit = defineEmits<{ (e: 'update:modelValue', v: string): void }>()
const busy = ref(false)
const libOpen = ref(false)
const lib = ref<{ url: string }[]>([])

async function onFile(e: Event) {
  const input = e.target as HTMLInputElement
  const file = input.files?.[0]
  input.value = ''
  if (!file) return
  if (file.size > 10 * 1024 * 1024) return useToastStore().showToast('Ảnh quá lớn (tối đa 10MB).', 'error')
  busy.value = true
  const r = await api.upload(file, props.folder, props.name ? slugify(props.name) : undefined)
  busy.value = false
  if (r?.success) emit('update:modelValue', r.data.url)
}
async function openLib() {
  libOpen.value = true
  const r = await api.get('/media', { folder: props.folder })
  lib.value = r?.data ?? []
}
function pick(url: string) { emit('update:modelValue', url); libOpen.value = false }
function preview() { window.open(img(props.modelValue), '_blank') }
</script>
