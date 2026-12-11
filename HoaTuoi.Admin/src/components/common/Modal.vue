<template>
  <Teleport to="body">
    <div v-if="modelValue" class="fixed inset-0 z-[100000] flex items-start justify-center overflow-y-auto bg-black/50 p-4 sm:p-8" @mousedown.self="close">
      <div :class="['w-full rounded-2xl bg-white shadow-xl dark:bg-gray-900 animate-fadeIn', width]">
        <div class="flex items-center justify-between border-b border-gray-200 px-5 py-3.5 dark:border-gray-800">
          <h3 class="text-lg font-bold text-gray-800 dark:text-white">{{ title }}</h3>
          <button class="rounded-lg p-1.5 text-gray-500 hover:bg-gray-100 dark:hover:bg-white/5" @click="close"><X class="h-5 w-5" /></button>
        </div>
        <div class="p-5"><slot /></div>
        <div v-if="$slots.footer" class="flex justify-end gap-2 border-t border-gray-200 px-5 py-3.5 dark:border-gray-800"><slot name="footer" /></div>
      </div>
    </div>
  </Teleport>
</template>
<script setup lang="ts">
import { X } from 'lucide-vue-next'
withDefaults(defineProps<{ modelValue: boolean; title: string; width?: string }>(), { width: 'max-w-2xl' })
const emit = defineEmits<{ (e: 'update:modelValue', v: boolean): void }>()
const close = () => emit('update:modelValue', false)
</script>
