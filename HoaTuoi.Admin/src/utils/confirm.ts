import { useConfirmStore } from '@/stores/confirmStore'

/** Hộp hỏi lại trước khi xóa / thao tác khó hoàn tác */
export function confirmDanger(title: string, message: string, action: () => Promise<void>, confirmText = 'Xóa') {
  useConfirmStore().openConfirm(title, message, confirmText, 'bg-error-500 hover:bg-error-600 focus:ring-error-200', action)
}
