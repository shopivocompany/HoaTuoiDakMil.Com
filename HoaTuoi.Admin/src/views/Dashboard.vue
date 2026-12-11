<template>
  <AdminLayout>
    <PageHeader :title="`Xin chào, ${auth.profile?.fullName ?? ''}`" desc="Tình hình nội dung website" />
    <div v-if="d" class="space-y-5">
      <div class="grid grid-cols-2 gap-3 md:grid-cols-4">
        <router-link v-for="s in stats" :key="s.label" :to="s.to" class="card hover:border-brand-300">
          <div class="text-sm text-gray-500">{{ s.label }}</div>
          <div class="mt-1 text-2xl font-bold text-gray-800 dark:text-white">{{ fmtNum(s.value) }}</div>
          <div v-if="s.sub" class="text-xs text-gray-400">{{ s.sub }}</div>
        </router-link>
      </div>

      <div v-if="tips.length" class="card border-warning-200 bg-warning-50/60 dark:bg-warning-500/5">
        <h3 class="mb-2 font-semibold text-gray-800 dark:text-white">Gợi ý cần làm</h3>
        <ul class="list-disc space-y-1 pl-5 text-sm text-gray-700 dark:text-gray-300">
          <li v-for="t in tips" :key="t.text"><router-link v-if="t.to" :to="t.to" class="link">{{ t.text }}</router-link><span v-else>{{ t.text }}</span></li>
        </ul>
      </div>

      <div class="grid gap-5 lg:grid-cols-2">
        <div class="card">
          <h3 class="mb-3 font-semibold text-gray-800 dark:text-white">Sản phẩm được xem nhiều</h3>
          <table class="tbl">
            <tbody>
              <tr v-for="p in d.topProducts" :key="p.productId">
                <td class="w-12"><img :src="img(p.imagePath)" class="h-10 w-10 rounded object-cover" /></td>
                <td><router-link :to="`/products/${p.productId}`" class="link">MS {{ p.productId }}</router-link> · {{ p.name }}</td>
                <td class="text-right">{{ fmtNum(p.viewCount) }} lượt</td>
              </tr>
            </tbody>
          </table>
        </div>
        <div class="card">
          <h3 class="mb-3 font-semibold text-gray-800 dark:text-white">Bài viết được xem nhiều</h3>
          <table class="tbl">
            <tbody>
              <tr v-for="p in d.topPosts" :key="p.postId"><td>{{ p.title }}</td><td class="text-right">{{ fmtNum(p.viewCount) }} lượt</td></tr>
            </tbody>
          </table>
          <p class="mt-4 text-sm text-gray-500">Link web cũ đã chuyển hướng: <b>{{ fmtNum(d.redirectHits) }}</b> lượt qua {{ d.redirects }} quy tắc.</p>
        </div>
      </div>
    </div>
  </AdminLayout>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import AdminLayout from '@/components/layout/AdminLayout.vue'
import PageHeader from '@/components/common/PageHeader.vue'
import { useAuthStore } from '@/stores/authStore'
import { api } from '@/utils/api'
import { fmtNum, img } from '@/utils/format'

const auth = useAuthStore()
const d = ref<any>(null)
onMounted(async () => { d.value = (await api.get('/dashboard'))?.data })

const stats = computed(() => d.value ? [
  { label: 'Sản phẩm đang hiện', value: d.value.productsActive, sub: `trên tổng ${d.value.products}`, to: '/products' },
  { label: 'Kiểu dáng / Màu', value: d.value.styles, sub: `${d.value.colors} màu sắc`, to: '/categories/STYLE' },
  { label: 'Ý nghĩa hoa', value: d.value.meanings, to: '/posts/MEANING' },
  { label: 'Bài viết', value: d.value.articles, to: '/posts/ARTICLE' },
] : [])

const tips = computed(() => {
  const t: { text: string; to?: string }[] = []
  if (!d.value) return t
  if (d.value.productsNoDescription > 0) t.push({ text: `${d.value.productsNoDescription} sản phẩm chưa có mô tả — thêm vài câu giới thiệu giúp Google xếp hạng tốt hơn.`, to: '/products?status=nodesc' })
  if (d.value.productsNoPrice > 0) t.push({ text: `${d.value.productsNoPrice} sản phẩm chưa có giá (đang hiện “Liên hệ”).`, to: '/products?status=noprice' })
  if (auth.profile?.mustChangePassword) t.push({ text: 'Bạn đang dùng mật khẩu tạm, hãy đổi mật khẩu.', to: '/profile' })
  return t
})
</script>
