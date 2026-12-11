<template>
  <div>
    <div class="mb-3 form-check form-switch">
      <input
        id="isEnabled"
        v-model="store.isEnabled"
        type="checkbox"
        class="form-check-input"
        name="IsEnabled"
        value="true"
      />
      <label class="form-check-label" for="isEnabled">Enable Editor Layout</label>
      <span class="hint">When enabled, parts and fields placed in this layout will use the configured positions.</span>
    </div>

    <div v-show="store.isEnabled" :class="['editor-layout-container', { 'is-dragging': store.isDragging }]">
      <div class="row">
        <div class="col-md-3 d-none d-md-block">
          <available-items :store="store" />
        </div>
        <div class="col-md-9">
          <div class="card">
            <div class="card-header">Layout</div>
            <div class="card-body p-2">
              <template v-if="store.layoutData.tabs.length > 0">
                <tab-nav
                  :tabs="store.layoutData.tabs"
                  :active-tab-index="store.activeTabIndex"
                  :store="store"
                  @select-tab="onSelectTab"
                />
                <div class="tab-content">
                  <div v-for="(tab, tabIdx) in store.layoutData.tabs" :key="tab.name" v-show="tabIdx === store.activeTabIndex">
                    <tab-pane
                      :tab="tab"
                      :tab-index="tabIdx"
                      :store="store"
                    />
                  </div>
                </div>
              </template>
              <div v-else class="text-muted text-center py-4">
                <p>No tabs configured. Click "Add Tab" to get started.</p>
              </div>
            </div>
            <div class="card-footer d-flex justify-content-end gap-2">
              <button type="button" class="btn btn-sm btn-secondary" @click="handleViewPlacement">View Placement JSON</button>
              <button type="button" class="btn btn-sm btn-warning" @click="handleReset">Reset to Defaults</button>
            </div>
          </div>
        </div>
      </div>
    </div>

    <prompt-modal :store="store" />
    <confirm-modal :store="store" />
    <placement-preview-modal :store="store" />
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { showConfirm, applyDefaultLayout, ensureContentTab, syncHiddenInput, showPlacementPreview } from '../store';
import TabNav from './TabNav.vue';
import TabPane from './TabPane.vue';
import AvailableItems from './AvailableItems.vue';
import PromptModal from './PromptModal.vue';
import ConfirmModal from './ConfirmModal.vue';
import PlacementPreviewModal from './PlacementPreviewModal.vue';

export default defineComponent({
  name: 'EditorLayout',
  components: { TabNav, TabPane, AvailableItems, PromptModal, ConfirmModal, PlacementPreviewModal },
  props: {
    store: { type: Object, required: true },
  },
  methods: {
    onSelectTab(tabIdx: number) {
      this.store.activeTabIndex = tabIdx;
      const tabInput = document.getElementById('activeTabIndex') as HTMLInputElement | null;
      if (tabInput) {
        tabInput.value = String(tabIdx);
      }
    },
    handleReset() {
      showConfirm(this.store, 'Reset Layout', 'Reset the layout to default placements? All current changes will be lost.', () => {
        applyDefaultLayout(this.store);
        ensureContentTab(this.store.layoutData);
        this.store.activeTabIndex = 0;
        syncHiddenInput(this.store);
      }, 'Reset');
    },
    handleViewPlacement() {
      showPlacementPreview(this.store);
    },
  },
});
</script>
