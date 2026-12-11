<template>
  <div id="editor-placement-preview-modal" class="modal fade" tabindex="-1">
    <div class="modal-dialog modal-lg modal-dialog-scrollable">
      <div class="modal-content">
        <div class="modal-header">
          <h5 class="modal-title">Generated Placement</h5>
          <button type="button" class="btn-close" data-bs-dismiss="modal"></button>
        </div>
        <div class="modal-body">
          <div v-if="store.placementPreviewLoading" class="text-muted">Loading…</div>
          <div v-else-if="store.placementPreviewError" class="alert alert-danger mb-0">
            {{ store.placementPreviewError }}
          </div>
          <template v-else-if="store.placementPreviewData">
            <div v-if="!store.placementPreviewIsEnabled" class="alert alert-warning small">
              Editor Layout is not enabled for this content type. The placement below is computed
              from the current layout but is not currently applied.
            </div>
            <div v-if="isEmpty" class="text-muted">No placement entries.</div>
            <pre v-else class="mb-0 editor-layout-placement-pre"><code>{{ formattedJson }}</code></pre>
          </template>
        </div>
        <div class="modal-footer">
          <button type="button" class="btn btn-secondary" data-bs-dismiss="modal">Close</button>
        </div>
      </div>
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

export default defineComponent({
  name: 'PlacementPreviewModal',
  props: {
    store: { type: Object, required: true },
  },
  computed: {
    formattedJson(): string {
      return JSON.stringify(this.store.placementPreviewData || {}, null, 2);
    },
    isEmpty(): boolean {
      const data = this.store.placementPreviewData;
      return !data || Object.keys(data).length === 0;
    },
  },
  watch: {
    'store.placementPreviewVisible'(val: boolean) {
      if (val) {
        this.$nextTick(() => {
          const modalEl = document.getElementById('editor-placement-preview-modal');
          if (modalEl && typeof bootstrap !== 'undefined') {
            const modal = bootstrap.Modal.getOrCreateInstance(modalEl);
            modal.show();
            modalEl.addEventListener('hidden.bs.modal', () => {
              this.store.placementPreviewVisible = false;
              this.store.placementPreviewData = null;
              this.store.placementPreviewError = null;
            }, { once: true });
          }
        });
      }
    },
  },
});
</script>
