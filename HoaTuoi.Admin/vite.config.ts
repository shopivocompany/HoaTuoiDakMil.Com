import { fileURLToPath, URL } from 'node:url'
import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'

// Trang quản trị chạy dưới /admin/ của cùng web (HoaTuoi.Web).
// Build ra thẳng HoaTuoi.Web/wwwroot/admin để web phục vụ luôn, không cần chạy riêng.
// Khi chạy thử (npm run dev, cổng 8090) các lệnh /api và ảnh /upload được chuyển sang web đang chạy ở cổng 5280.
export default defineConfig({
  base: '/admin/',
  plugins: [vue()],
  resolve: { alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) } },
  build: { outDir: '../HoaTuoi.Web/wwwroot/admin', emptyOutDir: true, chunkSizeWarningLimit: 1500 },
  server: {
    host: '127.0.0.1',
    port: 8090,
    strictPort: true,
    proxy: {
      '/api': 'http://127.0.0.1:5280',
      '/upload': 'http://127.0.0.1:5280',
    },
  },
})
