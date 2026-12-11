<template>
  <div id="editor-confirm-modal" class="modal fade" tabindex="-1">
    <div class="modal-dialog modal-md">
      <div class="modal-content">
        <div class="modal-header">
          <h5 class="modal-title">{{ store.confirmTitle }}</h5>
          <button type="button" class="btn-close" data-bs-dismiss="modal"></button>
        </div>
        <div class="modal-body">
          <p class="mb-0">{{ store.confirmMessage }}</p>
        </div>
        <div class="modal-footer">
          <button type="button" class="btn btn-secondary" data-bs-dismiss="modal">Cancel</button>
          <button type="button" class="btn btn-danger" @click="handleOk">{{ store.confirmText || 'Delete' }}</button>
        </div>
      </div>
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

export default defineComponent({
  name: 'ConfirmModal',
  props: {
    store: { type: Object, required: true },
  },
  watch: {
    'store.confirmVisible'(val: boolean) {
      if (val) {
        this.$nextTick(() => {
          const modalEl = document.getElementById('editor-confirm-modal');
          if (modalEl && typeof bootstrap !== 'undefined') {
            const modal = new bootstrap.Modal(modalEl);
            modal.show();
            modalEl.addEventListener('hidden.bs.modal', () => { this.store.confirmVisible = false; this.store.confirmCallback = null; }, { once: true });
          }
        });
      }
    },
  },
  methods: {
    handleOk() {
      if (this.store.confirmCallback) { this.store.confirmCallback(); }
      const modalEl = document.getElementById('editor-confirm-modal');
      if (modalEl) { bootstrap.Modal.getInstance(modalEl)?.hide(); }
    },
  },
});
</script>
