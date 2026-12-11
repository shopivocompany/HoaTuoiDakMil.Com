// Menu trái của trang quản trị. perm = mã quyền cần có, sad = chỉ Superadmin thấy.
import {
  DatabaseZap, LayoutDashboard, Flower2, Tags, BookOpen, FileText, Images, Phone, Settings, Search, Users, ShieldCheck, ScrollText,
} from 'lucide-vue-next'

export interface SubItem { name: string; path: string; perm?: string; sad?: boolean }
export interface MenuItem { icon: any; name: string; path?: string; perm?: string; sad?: boolean; subItems?: SubItem[] }
export interface MenuGroup { title: string; items: MenuItem[] }

export const menuGroups: MenuGroup[] = [
  {
    title: 'Nội dung',
    items: [
      { icon: LayoutDashboard, name: 'Tổng quan', path: '/' },
      { icon: Flower2, name: 'Sản phẩm hoa', path: '/products', perm: 'PRODUCT_MANAGE' },
      {
        icon: Tags, name: 'Danh mục', perm: 'CATEGORY_MANAGE',
        subItems: [
          { name: 'Kiểu dáng', path: '/categories/STYLE' },
          { name: 'Màu sắc', path: '/categories/COLOR' },
          { name: 'Dịp / chủ đề', path: '/categories/OCCASION' },
        ],
      },
      {
        icon: BookOpen, name: 'Bài viết', perm: 'POST_MANAGE',
        subItems: [
          { name: 'Ý nghĩa hoa', path: '/posts/MEANING' },
          { name: 'Tin tức / bài viết', path: '/posts/ARTICLE' },
        ],
      },
      { icon: FileText, name: 'Trang nội dung', path: '/pages', perm: 'PAGE_MANAGE' },
      { icon: Images, name: 'Ảnh trình chiếu', path: '/slides', perm: 'SLIDE_MANAGE' },
      { icon: Phone, name: 'Người hỗ trợ', path: '/contacts', perm: 'CONTACT_MANAGE' },
    ],
  },
  {
    title: 'Hệ thống',
    items: [
      { icon: Settings, name: 'Cấu hình website', path: '/settings', perm: 'SETTING_EDIT' },
      { icon: Search, name: 'SEO & chuyển hướng', path: '/seo', perm: 'SEO_MANAGE' },
      { icon: Users, name: 'Tài khoản quản trị', path: '/admins', sad: true },
      { icon: ShieldCheck, name: 'Vai trò & quyền', path: '/roles', sad: true },
      { icon: ScrollText, name: 'Nhật ký', path: '/logs', perm: 'LOG_VIEW' },
      { icon: DatabaseZap, name: 'Chuyển dữ liệu web cũ', path: '/migrate', sad: true },
    ],
  },
]
