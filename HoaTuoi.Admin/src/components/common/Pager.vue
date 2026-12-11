<template>
  <div v-if="pages > 1" class="mt-4 flex flex-wrap items-center justify-between gap-2 text-sm text-gray-600 dark:text-gray-400">
    <span>{{ total.toLocaleString('vi-VN') }} mục · trang {{ page }}/{{ pages }}</span>
    <div class="flex gap-1">
      <button class="btn btn-light btn-sm" :disabled="page <= 1" @click="go(page - 1)">‹ Trước</button>
      <button v-for="p in nums" :key="p" class="btn btn-sm" :class="p === page ? 'btn-primary' : 'btn-light'" @click="go(p)">{{ p }}</button>
      <button class="btn btn-light btn-sm" :disabled="page >= pages" @click="go(page + 1)">Sau ›</button>
    </div>
  </div>
</template>
<script setup lang="ts">
import { computed } from 'vue'
const props = defineProps<{ page: number; pageSize: number; total: number }>()
const emit = defineEmits<{ (e: 'change', p: number): void }>()
const pages = computed(() => Math.max(1, Math.ceil(props.total / props.pageSize)))
const nums = computed(() => {
  const s = Math.max(1, props.page - 2), e = Math.min(pages.value, s + 4)
  return Array.from({ length: e - s + 1 }, (_, i) => s + i)
})
const go = (p: number) => emit('change', p)
</script>
