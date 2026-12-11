<template>
  <div class="rich-editor">
  <Editor
    :model-value="modelValue ?? ''"
    @update:model-value="(v: string) => emit('update:modelValue', v)"
    tinymce-script-src="/admin/tinymce/tinymce.min.js"
    license-key="gpl"
    :init="init"
  />
  </div>
</template>

<script setup lang="ts">
// Trình soạn thảo nội dung (TinyMCE tự host, giấy phép GPL). Ảnh dán/chèn vào được tải lên máy chủ.
import Editor from '@tinymce/tinymce-vue'
import { api } from '@/utils/api'

const props = withDefaults(defineProps<{ modelValue?: string | null; folder?: string; height?: number }>(), { folder: 'chung', height: 420 })
const emit = defineEmits<{ (e: 'update:modelValue', v: string): void }>()
const dark = document.documentElement.classList.contains('dark')

const init = {
  height: props.height,
  menubar: false,
  language: 'vi',
  promotion: false,
  branding: false,
  skin: dark ? 'oxide-dark' : 'oxide',
  content_css: dark ? 'dark' : 'default',
  plugins: 'lists link image table code autolink fullscreen preview wordcount',
  toolbar:
    'undo redo | blocks | bold italic underline forecolor | alignleft aligncenter alignright | bullist numlist | link image table | removeformat code fullscreen',
  block_formats: 'Đoạn văn=p; Tiêu đề 2=h2; Tiêu đề 3=h3; Tiêu đề 4=h4',
  relative_urls: false,
  convert_urls: false,
  image_caption: true,
  image_advtab: false,
  automatic_uploads: true,
  paste_data_images: true,
  file_picker_types: 'image',
  images_upload_handler: async (blob: any) => {
    const file = new File([blob.blob()], blob.filename(), { type: blob.blob().type })
    const r = await api.upload(file, props.folder)
    if (!r?.success) throw new Error('Không tải được ảnh')
    return r.data.url
  },
  content_style: 'body{font-family:Arial,sans-serif;font-size:15px;line-height:1.6} img{max-width:100%;height:auto}',
}
</script>
