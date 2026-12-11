<template>
  <AdminLayout>
    <div class="card py-16 text-center">
      <h1 class="text-4xl font-bold text-gray-800 dark:text-white">404</h1>
      <p class="mt-2 text-gray-500">Không có trang này.</p>
      <router-link to="/" class="btn btn-primary mt-6">Về Tổng quan</router-link>
    </div>
  </AdminLayout>
</template>
<script setup lang="ts">
import AdminLayout from '@/components/layout/AdminLayout.vue'
</script>
