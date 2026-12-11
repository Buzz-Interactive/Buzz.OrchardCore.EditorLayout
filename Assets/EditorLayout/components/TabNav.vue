<template>
  <draggable
    :list="tabs"
    tag="ul"
    class="nav nav-tabs flex-column flex-md-row"
    handle=".tab-drag-handle"
    :animation="150"
    @end="onTabsReorder"
    item-key="name"
  >
    <template #item="{ element: tab, index: tabIdx }">
    <li class="nav-item pe-md-2 d-flex">
      <a
        class="nav-item nav-link d-flex align-items-center"
        :class="{ active: tabIdx === activeTabIndex }"
        href="#"
        @click.prevent="handleTabClick($event, tabIdx)"
      >
        <span class="tab-drag-handle me-1"><i class="fa-solid fa-arrows-alt"></i></span>
        {{ tab.name }}
        <div v-if="tab.name !== 'Content'" class="dropdown ms-2">
          <button type="button" class="btn btn-sm p-0 tab-dropdown-toggle dropdown-toggle" data-bs-toggle="dropdown" aria-expanded="false"></button>
          <ul class="dropdown-menu dropdown-menu-end">
            <li><a class="dropdown-item" href="#" @click.prevent="handleRenameTab(tabIdx, tab)">Rename</a></li>
            <li><a class="dropdown-item" href="#" @click.prevent="handleDeleteTab(tabIdx, tab)">Delete</a></li>
          </ul>
        </div>
      </a>
    </li>
    </template>
    <template #footer>
      <li class="nav-item">
        <a class="nav-link editor-layout-add-tab" href="#" title="Add Tab" @click.prevent="handleAddTab">
          <i class="fa-solid fa-plus me-1"></i>Add Tab
        </a>
      </li>
    </template>
  </draggable>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import draggable from 'vuedraggable';
import { showPrompt, showConfirm, tabHasItems, syncHiddenInput } from '../store';

export default defineComponent({
  name: 'TabNav',
  components: { draggable },
  props: {
    tabs: { type: Array, required: true },
    activeTabIndex: { type: Number, required: true },
    store: { type: Object, required: true },
  },
  methods: {
    handleTabClick(e: MouseEvent, tabIdx: number) {
      if ((e.target as HTMLElement).closest('.dropdown') || (e.target as HTMLElement).closest('.tab-drag-handle')) return;
      this.$emit('select-tab', tabIdx);
    },
    handleAddTab() {
      showPrompt(this.store, 'Add Tab', '', (name: string) => {
        if (name !== 'Content') {
          this.store.layoutData.tabs.push({
            name,
            position: String(this.store.layoutData.tabs.length + 1),
            cards: [{ name: 'Content', position: '0', columns: [{ name: 'Content', size: 'md-12', position: '0', items: [] }], items: [] }],
            columns: [],
            items: [],
          });
          this.store.activeTabIndex = this.store.layoutData.tabs.length - 1;
          syncHiddenInput(this.store);
        }
      });
    },
    handleRenameTab(tabIdx: number, tab: any) {
      showPrompt(this.store, 'Rename Tab', tab.name, (newName: string) => {
        if (newName && newName !== 'Content') {
          this.store.layoutData.tabs[tabIdx].name = newName;
          syncHiddenInput(this.store);
        }
      });
    },
    handleDeleteTab(tabIdx: number, tab: any) {
      const doDelete = () => {
        this.store.layoutData.tabs.splice(tabIdx, 1);
        if (this.store.activeTabIndex >= this.store.layoutData.tabs.length) {
          this.store.activeTabIndex = Math.max(0, this.store.layoutData.tabs.length - 1);
        }
        syncHiddenInput(this.store);
      };
      if (tabHasItems(tab)) {
        showConfirm(this.store, 'Delete Tab', `Delete "${tab.name}"? Items will return to the available pool.`, doDelete);
      } else {
        doDelete();
      }
    },
    onTabsReorder(evt: any) {
      // Follow the active tab to its new position
      const oldActive = this.store.activeTabIndex;
      const { oldIndex, newIndex } = evt;
      if (oldActive === oldIndex) {
        // User dragged the active tab
        this.store.activeTabIndex = newIndex;
      } else if (oldIndex < oldActive && newIndex >= oldActive) {
        // Tab moved from before active to after/at active — active shifts left
        this.store.activeTabIndex = oldActive - 1;
      } else if (oldIndex > oldActive && newIndex <= oldActive) {
        // Tab moved from after active to before/at active — active shifts right
        this.store.activeTabIndex = oldActive + 1;
      }
      syncHiddenInput(this.store);
    },
  },
});
</script>
