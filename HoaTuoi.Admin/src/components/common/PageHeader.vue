<template>
  <div class="mb-5 flex flex-wrap items-center justify-between gap-3">
    <div>
      <h1 class="text-xl font-bold text-gray-800 dark:text-white/90">{{ title }}</h1>
      <p v-if="desc" class="mt-0.5 text-sm text-gray-500 dark:text-gray-400">{{ desc }}</p>
    </div>
    <div class="flex flex-wrap items-center gap-2"><slot /></div>
  </div>
</template>
<script setup lang="ts">
defineProps<{ title: string; desc?: string }>()
</script>
