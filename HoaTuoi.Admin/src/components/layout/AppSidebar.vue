<template>
  <aside
    :class="[
      'fixed flex flex-col top-0 px-5 start-0 bg-white dark:bg-gray-900 dark:border-gray-800 text-gray-900 h-screen transition-all duration-300 ease-in-out z-99999 border-e border-gray-200',
      {
        'xl:w-[290px]': isExpanded || isMobileOpen || isHovered,
        'xl:w-[90px]': !isExpanded && !isHovered,
        'translate-x-0 w-[290px]': isMobileOpen,
        '-translate-x-full': !isMobileOpen,
        'xl:translate-x-0': true,
      },
    ]"
    @mouseenter="!isExpanded && (isHovered = true)"
    @mouseleave="isHovered = false"
  >
    <div :class="['pt-7 pb-6 flex items-center', !wide ? 'xl:justify-center' : 'justify-start']">
      <router-link to="/" class="flex items-center gap-2.5" @click="closeMobile">
        <span class="flex h-9 w-9 shrink-0 items-center justify-center rounded-xl bg-brand-500 text-white"><Flower2 class="h-5 w-5" /></span>
        <span v-if="wide" class="leading-tight">
          <span class="block text-base font-bold text-gray-800 dark:text-white">{{ auth.profile?.siteName || 'Hoa Tươi' }}</span>
          <span class="block text-xs text-gray-500">Trang quản trị</span>
        </span>
      </router-link>
    </div>
    <div class="flex flex-col overflow-y-auto no-scrollbar">
      <nav class="mb-6">
        <div class="flex flex-col gap-4">
          <div v-for="(group, gi) in visibleGroups" :key="gi">
            <h2 :class="['mb-3 text-xs uppercase flex leading-5 text-gray-400', !wide ? 'xl:justify-center' : 'justify-start']">
              <template v-if="wide">{{ group.title }}</template>
              <HorizontalDots v-else />
            </h2>
            <ul class="flex flex-col gap-1">
              <li v-for="(item, ii) in group.items" :key="item.name">
                <template v-if="item.subItems">
                  <button
                    @click="toggle(gi, ii)"
                    :class="['menu-item group w-full', isOpen(gi, ii) ? 'menu-item-active' : 'menu-item-inactive', !wide ? 'xl:justify-center' : 'xl:justify-start']"
                  >
                    <span :class="isOpen(gi, ii) ? 'menu-item-icon-active' : 'menu-item-icon-inactive'"><component :is="item.icon" class="h-5 w-5" /></span>
                    <span v-if="wide" class="menu-item-text truncate">{{ item.name }}</span>
                    <ChevronDownIcon v-if="wide" :class="['ms-auto w-5 h-5 transition-transform duration-200', { 'rotate-180 text-brand-500': isOpen(gi, ii) }]" />
                  </button>
                  <ul v-show="isOpen(gi, ii) && wide" class="mt-2 space-y-1 ms-9">
                    <li v-for="sub in item.subItems" :key="sub.path">
                      <router-link :to="sub.path" @click="closeMobile"
                        :class="['menu-dropdown-item', isActive(sub.path) ? 'menu-dropdown-item-active' : 'menu-dropdown-item-inactive']">
                        {{ sub.name }}
                      </router-link>
                    </li>
                  </ul>
                </template>
                <router-link v-else :to="item.path!" @click="closeMobile"
                  :class="['menu-item group', isActive(item.path!) ? 'menu-item-active' : 'menu-item-inactive', !wide ? 'xl:justify-center' : '']">
                  <span :class="isActive(item.path!) ? 'menu-item-icon-active' : 'menu-item-icon-inactive'"><component :is="item.icon" class="h-5 w-5" /></span>
                  <span v-if="wide" class="menu-item-text">{{ item.name }}</span>
                </router-link>
              </li>
            </ul>
          </div>
        </div>
      </nav>
    </div>
  </aside>
</template>

<script setup lang="ts">
import { computed, watch } from 'vue'
import { useRoute } from 'vue-router'
import { Flower2 } from 'lucide-vue-next'
import { useSidebar } from '@/composables/useSidebar'
import { useAuthStore } from '@/stores/authStore'
import { ChevronDownIcon, HorizontalDots } from '@/icons'
import { menuGroups } from './adminMenu'

const route = useRoute()
const auth = useAuthStore()
const { isExpanded, isMobileOpen, isHovered, openSubmenu } = useSidebar()
const wide = computed(() => isExpanded.value || isHovered.value || isMobileOpen.value)

const allowed = (x: { perm?: string; sad?: boolean }) => (x.sad ? auth.isSad : auth.can(x.perm))
const visibleGroups = computed(() =>
  menuGroups
    .map((g) => ({ ...g, items: g.items.filter(allowed).map((i) => (i.subItems ? { ...i, subItems: i.subItems.filter(allowed) } : i)) }))
    .filter((g) => g.items.length > 0),
)

// Mục đang mở: trùng đường dẫn, hoặc là trang con (vd /products/12 thuộc /products)
const isActive = (path: string) => (path === '/' ? route.path === '/' : route.path === path || route.path.startsWith(path + '/'))
const key = (g: number, i: number) => `${g}-${i}`
const isOpen = (g: number, i: number) => openSubmenu.value === key(g, i)
const toggle = (g: number, i: number) => (openSubmenu.value = isOpen(g, i) ? null : key(g, i))
const closeMobile = () => { if (isMobileOpen.value) isMobileOpen.value = false }

watch(
  () => route.path,
  () => visibleGroups.value.forEach((g, gi) => g.items.forEach((it, ii) => {
    if (it.subItems?.some((s) => isActive(s.path))) openSubmenu.value = key(gi, ii)
  })),
  { immediate: true },
)
</script>
