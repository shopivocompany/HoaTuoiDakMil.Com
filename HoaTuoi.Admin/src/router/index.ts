import { createRouter, createWebHistory } from 'vue-router'
import { useAuthStore } from '@/stores/authStore'

// meta.perm: mã quyền cần có (Superadmin luôn qua). meta.sad: chỉ Superadmin.
const router = createRouter({
  history: createWebHistory('/admin/'),
  scrollBehavior: (_to, _from, saved) => saved || { left: 0, top: 0 },
  routes: [
    { path: '/login', component: () => import('@/views/Login.vue'), meta: { public: true, title: 'Đăng nhập' } },
    { path: '/', component: () => import('@/views/Dashboard.vue'), meta: { title: 'Tổng quan' } },

    { path: '/products', component: () => import('@/views/products/ProductList.vue'), meta: { title: 'Sản phẩm', perm: 'PRODUCT_MANAGE' } },
    { path: '/products/new', component: () => import('@/views/products/ProductEdit.vue'), meta: { title: 'Thêm sản phẩm', perm: 'PRODUCT_MANAGE' } },
    { path: '/products/:id(\\d+)', component: () => import('@/views/products/ProductEdit.vue'), meta: { title: 'Sửa sản phẩm', perm: 'PRODUCT_MANAGE' } },
    { path: '/categories/:type(STYLE|COLOR|OCCASION)', component: () => import('@/views/products/Categories.vue'), meta: { title: 'Danh mục', perm: 'CATEGORY_MANAGE' } },

    { path: '/posts/:type(MEANING|ARTICLE)', component: () => import('@/views/content/PostList.vue'), meta: { title: 'Bài viết', perm: 'POST_MANAGE' } },
    { path: '/posts/:type(MEANING|ARTICLE)/new', component: () => import('@/views/content/PostEdit.vue'), meta: { title: 'Thêm bài', perm: 'POST_MANAGE' } },
    { path: '/posts/:type(MEANING|ARTICLE)/:id(\\d+)', component: () => import('@/views/content/PostEdit.vue'), meta: { title: 'Sửa bài', perm: 'POST_MANAGE' } },
    { path: '/pages', component: () => import('@/views/content/PageList.vue'), meta: { title: 'Trang nội dung', perm: 'PAGE_MANAGE' } },
    { path: '/pages/new', component: () => import('@/views/content/PageEdit.vue'), meta: { title: 'Thêm trang', perm: 'PAGE_MANAGE' } },
    { path: '/pages/:id(\\d+)', component: () => import('@/views/content/PageEdit.vue'), meta: { title: 'Sửa trang', perm: 'PAGE_MANAGE' } },
    { path: '/slides', component: () => import('@/views/content/Slides.vue'), meta: { title: 'Ảnh trình chiếu', perm: 'SLIDE_MANAGE' } },
    { path: '/contacts', component: () => import('@/views/content/Contacts.vue'), meta: { title: 'Người hỗ trợ (Zalo/Gọi)', perm: 'CONTACT_MANAGE' } },

    { path: '/settings/:group?', component: () => import('@/views/system/Settings.vue'), meta: { title: 'Cấu hình website', perm: 'SETTING_EDIT' } },
    { path: '/seo', component: () => import('@/views/system/Seo.vue'), meta: { title: 'SEO & chuyển hướng', perm: 'SEO_MANAGE' } },
    { path: '/admins', component: () => import('@/views/system/Admins.vue'), meta: { title: 'Tài khoản quản trị', sad: true } },
    { path: '/migrate', component: () => import('@/views/system/Migrate.vue'), meta: { title: 'Chuyển dữ liệu web cũ', sad: true } },
    { path: '/roles', component: () => import('@/views/system/Roles.vue'), meta: { title: 'Vai trò & phân quyền', sad: true } },
    { path: '/logs', component: () => import('@/views/system/Logs.vue'), meta: { title: 'Nhật ký', perm: 'LOG_VIEW' } },
    { path: '/profile', component: () => import('@/views/Profile.vue'), meta: { title: 'Hồ sơ & mật khẩu' } },
    { path: '/:pathMatch(.*)*', component: () => import('@/views/NotFound.vue'), meta: { title: 'Không tìm thấy' } },
  ],
})

router.beforeEach(async (to) => {
  const auth = useAuthStore()
  if (to.meta.public) return auth.isLoggedIn && to.path === '/login' ? '/' : true
  if (!auth.isLoggedIn) return { path: '/login', query: to.fullPath !== '/' ? { next: to.fullPath } : {} }
  if (!auth.profile) await auth.loadProfile()
  if (!auth.profile) return '/login'
  // Mật khẩu tạm (tài khoản mới / mật khẩu do Superadmin đặt): bắt đổi trước khi làm việc khác
  if (auth.profile.mustChangePassword && to.path !== '/profile') return { path: '/profile', query: { force: '1' } }
  if (to.meta.sad && !auth.isSad) return '/'
  if (to.meta.perm && !auth.can(to.meta.perm as string)) return '/'
  return true
})

router.afterEach((to) => {
  const auth = useAuthStore()
  const site = auth.profile?.siteName || 'Hoa Tươi'
  document.title = `${(to.meta.title as string) || 'Quản trị'} · ${site} Admin`
})

export default router
