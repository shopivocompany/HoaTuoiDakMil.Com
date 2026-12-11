<template>
  <label class="inline-flex cursor-pointer items-center gap-2 select-none" :class="disabled && 'cursor-not-allowed opacity-60'">
    <input type="checkbox" class="sr-only" :checked="modelValue" :disabled="disabled" @change="emit('update:modelValue', ($event.target as HTMLInputElement).checked)" />
    <span class="relative inline-block h-6 w-11 shrink-0 rounded-full transition-colors" :class="modelValue ? 'bg-brand-500' : 'bg-gray-300 dark:bg-gray-700'">
      <span class="absolute top-0.5 h-5 w-5 rounded-full bg-white shadow transition-all" :class="modelValue ? 'left-[22px]' : 'left-0.5'"></span>
    </span>
    <span v-if="label" class="text-sm text-gray-700 dark:text-gray-300">{{ label }}</span>
  </label>
</template>
<script setup lang="ts">
defineProps<{ modelValue: boolean; label?: string; disabled?: boolean }>()
const emit = defineEmits<{ (e: 'update:modelValue', v: boolean): void }>()
</script>
