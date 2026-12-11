<template>
  <div class="space-y-3">
    <div>
      <label class="label">Tiêu đề SEO <span class="text-gray-400">({{ (title || '').length }}/65)</span></label>
      <input data-field="seoTitle" class="input" :value="title" @input="emit('update:title', ($event.target as HTMLInputElement).value)" :placeholder="fallbackTitle || 'Để trống = dùng tên/tiêu đề'" maxlength="200" />
    </div>
    <div>
      <label class="label">Mô tả SEO <span class="text-gray-400">({{ (description || '').length }}/160)</span></label>
      <textarea data-field="seoDescription" class="input" rows="3" :value="description" @input="emit('update:description', ($event.target as HTMLTextAreaElement).value)" placeholder="Để trống = tự lấy từ nội dung" maxlength="500"></textarea>
    </div>
    <div class="rounded-lg border border-gray-200 p-3 dark:border-gray-700">
      <div class="text-xs text-gray-500">Xem trước trên Google</div>
      <div class="truncate text-[17px] text-[#1a0dab] dark:text-blue-400">{{ title || fallbackTitle }}</div>
      <div class="truncate text-xs text-success-700">{{ url }}</div>
      <div class="line-clamp-2 text-sm text-gray-600 dark:text-gray-400">{{ description || '(mô tả tự lấy từ nội dung)' }}</div>
    </div>
  </div>
</template>
<script setup lang="ts">
defineProps<{ title?: string | null; description?: string | null; fallbackTitle?: string; url?: string }>()
const emit = defineEmits<{ (e: 'update:title', v: string): void; (e: 'update:description', v: string): void }>()
</script>
