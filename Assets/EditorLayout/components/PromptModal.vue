<template>
  <div id="editor-prompt-modal" class="modal fade" tabindex="-1">
    <div class="modal-dialog modal-md">
      <div class="modal-content">
        <div class="modal-header">
          <h5 class="modal-title">{{ store.promptTitle }}</h5>
          <button type="button" class="btn-close" data-bs-dismiss="modal"></button>
        </div>
        <div class="modal-body">
          <input
            ref="input"
            v-model="inputValue"
            type="text"
            class="form-control"
            @keydown.enter.prevent="handleOk"
          />
        </div>
        <div class="modal-footer">
          <button type="button" class="btn btn-secondary" data-bs-dismiss="modal">Cancel</button>
          <button type="button" class="btn btn-primary" @click="handleOk">OK</button>
        </div>
      </div>
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

export default defineComponent({
  name: 'PromptModal',
  props: {
    store: { type: Object, required: true },
  },
  data() {
    return { inputValue: '' };
  },
  watch: {
    'store.promptVisible'(val: boolean) {
      if (val) {
        this.inputValue = this.store.promptDefault || '';
        this.$nextTick(() => {
          const el = this.$refs.input as HTMLInputElement;
          const modalEl = document.getElementById('editor-prompt-modal');
          if (modalEl && typeof bootstrap !== 'undefined') {
            const modal = new bootstrap.Modal(modalEl);
            modal.show();
            modalEl.addEventListener('shown.bs.modal', () => { el?.focus(); el?.select(); }, { once: true });
            modalEl.addEventListener('hidden.bs.modal', () => { this.store.promptVisible = false; this.store.promptCallback = null; }, { once: true });
          }
        });
      }
    },
  },
  methods: {
    handleOk() {
      const val = this.inputValue.trim();
      if (val && this.store.promptCallback) { this.store.promptCallback(val); }
      const modalEl = document.getElementById('editor-prompt-modal');
      if (modalEl) { bootstrap.Modal.getInstance(modalEl)?.hide(); }
    },
  },
});
</script>
