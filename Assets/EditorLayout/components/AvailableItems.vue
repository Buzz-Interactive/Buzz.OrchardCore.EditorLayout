<template>
  <div class="card">
    <div class="card-header d-flex align-items-center">
      <span>Parts / Fields</span>
      <button
        v-if="store.selectedDifferentiators.length > 0"
        type="button"
        class="btn btn-sm btn-link ms-auto p-0"
        @click="clearSelection"
      >
        Clear ({{ store.selectedDifferentiators.length }})
      </button>
    </div>
    <div class="card-body p-2">
      <div class="position-relative mb-2">
        <input
          v-model="search"
          type="text"
          class="form-control form-control-sm"
          placeholder="Search parts / fields..."
        />
        <button
          v-if="search"
          type="button"
          class="btn btn-sm editor-layout-search-clear"
          @click="search = ''"
        >
          <i class="fa-solid fa-xmark"></i>
        </button>
      </div>

      <!-- Parts group -->
      <div v-if="filteredParts.length > 0" class="card mb-2">
        <div
          class="card-header d-flex align-items-center"
          role="button"
          @click="partsCollapsed = !partsCollapsed"
        >
          <i :class="partsCollapsed ? 'fa-solid fa-chevron-right' : 'fa-solid fa-chevron-down'" class="me-2 editor-layout-group-chevron"></i>
          <span>Parts ({{ filteredParts.length }})</span>
        </div>
        <div v-show="!partsCollapsed" class="card-body p-2">
          <draggable
            :list="filteredParts"
            :group="{ name: 'editor-layout-items', pull: 'clone', put: false }"
            :sort="false"
            :clone="handleClone"
            class="editor-layout-drop-zone editor-layout-drop-zone--source"
            :animation="150"
            :item-key="itemKey"
            @start="(evt) => onDragStart(evt, 'Part')"
            @end="onDragEnd"
          >
            <template #item="{ element: item, index }">
              <layout-item
                :item="item"
                :selected="isSelected(item.differentiator)"
                :show-item-type-badge="false"
                :placement-title="placedMap[item.differentiator] ? placementTooltip(item) : ''"
                @click="onItemClick(item, index, 'Part', $event)"
              />
            </template>
          </draggable>
        </div>
      </div>

      <!-- Fields group -->
      <div v-if="filteredFields.length > 0" class="card mb-2">
        <div
          class="card-header d-flex align-items-center"
          role="button"
          @click="fieldsCollapsed = !fieldsCollapsed"
        >
          <i :class="fieldsCollapsed ? 'fa-solid fa-chevron-right' : 'fa-solid fa-chevron-down'" class="me-2 editor-layout-group-chevron"></i>
          <span>Fields ({{ filteredFields.length }})</span>
        </div>
        <div v-show="!fieldsCollapsed" class="card-body p-2">
          <draggable
            :list="filteredFields"
            :group="{ name: 'editor-layout-items', pull: 'clone', put: false }"
            :sort="false"
            :clone="handleClone"
            class="editor-layout-drop-zone editor-layout-drop-zone--source"
            :animation="150"
            :item-key="itemKey"
            @start="(evt) => onDragStart(evt, 'Field')"
            @end="onDragEnd"
          >
            <template #item="{ element: item, index }">
              <layout-item
                :item="item"
                :selected="isSelected(item.differentiator)"
                :show-item-type-badge="false"
                :placement-title="placedMap[item.differentiator] ? placementTooltip(item) : ''"
                @click="onItemClick(item, index, 'Field', $event)"
              />
            </template>
          </draggable>
        </div>
      </div>

      <p v-if="filteredParts.length === 0 && filteredFields.length === 0" class="text-muted text-center small py-3 mb-0">
        No items found
      </p>
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import draggable from 'vuedraggable';
import { getPlacedKeys, getItemPlacement, findLayoutItem, cloneItem, removeItemFromLayout, processPendingDrop, syncHiddenInput } from '../store';
import LayoutItem from './LayoutItem.vue';

function sortAlpha(items: any[]): any[] {
  return [...items].sort((a, b) => a.displayName.localeCompare(b.displayName));
}

export default defineComponent({
  name: 'AvailableItems',
  components: { draggable, LayoutItem },
  props: {
    store: { type: Object, required: true },
  },
  data() {
    return {
      search: '',
      lastClickedGroup: '' as string,
      lastClickedIndex: -1,
      didDrag: false,
      partsCollapsed: false,
      fieldsCollapsed: false,
    };
  },
  computed: {
    placedMap(): Record<string, boolean> {
      void this.store.layoutVersion;
      const keys = getPlacedKeys(this.store.layoutData);
      const map: Record<string, boolean> = {};
      for (const item of this.store.allAvailableItems) {
        map[item.differentiator] = keys.has(item.differentiator);
      }
      return map;
    },
    filteredParts(): any[] {
      void this.store.layoutVersion;
      // SubShape items (e.g. SeoMetaPartOpenGraph_Edit) are conceptually part-level and grouped
      // under their owning part via the parentPartName badge.
      return sortAlpha(this.applySearch(this.store.allAvailableItems.filter((i: any) => i.itemType === 'Part' || i.itemType === 'SubShape')));
    },
    filteredFields(): any[] {
      void this.store.layoutVersion;
      return sortAlpha(this.applySearch(this.store.allAvailableItems.filter((i: any) => i.itemType === 'Field')));
    },
  },
  methods: {
    itemKey(item: any): string {
      return item.differentiator + '-' + this.store.layoutVersion;
    },
    applySearch(items: any[]): any[] {
      const query = this.search.trim().toLowerCase();
      if (!query) return items;
      return items.filter((item: any) =>
        item.displayName.toLowerCase().includes(query) ||
        item.itemType.toLowerCase().includes(query) ||
        (item.parentPartName && item.parentPartName.toLowerCase().includes(query))
      );
    },
    groupItems(group: string): any[] {
      return group === 'Part' ? this.filteredParts : this.filteredFields;
    },
    isSelected(differentiator: string): boolean {
      return this.store.selectedDifferentiators.indexOf(differentiator) !== -1;
    },
    onItemClick(item: any, index: number, group: string, event: MouseEvent) {
      if (this.didDrag) {
        this.didDrag = false;
        return;
      }
      const sel: string[] = this.store.selectedDifferentiators;
      if (event.shiftKey && this.lastClickedIndex >= 0 && this.lastClickedGroup === group) {
        const items = this.groupItems(group);
        const from = Math.min(this.lastClickedIndex, index);
        const to = Math.max(this.lastClickedIndex, index);
        for (let i = from; i <= to; i++) {
          const diff = items[i].differentiator;
          if (sel.indexOf(diff) === -1) {
            sel.push(diff);
          }
        }
      } else if (event.ctrlKey || event.metaKey) {
        const idx = sel.indexOf(item.differentiator);
        if (idx === -1) {
          sel.push(item.differentiator);
        } else {
          sel.splice(idx, 1);
        }
      } else {
        if (sel.length === 1 && sel[0] === item.differentiator) {
          sel.splice(0, sel.length);
        } else {
          sel.splice(0, sel.length, item.differentiator);
        }
      }
      this.lastClickedGroup = group;
      this.lastClickedIndex = index;
    },
    clearSelection() {
      this.store.selectedDifferentiators.splice(0, this.store.selectedDifferentiators.length);
      this.lastClickedIndex = -1;
      this.lastClickedGroup = '';
    },
    placementTooltip(item: any): string {
      const placement = getItemPlacement(this.store.layoutData, item.differentiator);
      if (!placement) return '';
      const layoutItem = findLayoutItem(this.store.layoutData, item.differentiator);
      const hidden = layoutItem?.isHidden ? ' (Hidden)' : '';
      return `Placed: ${placement.tab} > ${placement.card}${hidden}`;
    },
    handleClone(item: any) {
      return cloneItem(item);
    },
    onDragStart(evt: any, group: string) {
      this.didDrag = true;
      this.store.isDragging = true;
      const items = this.groupItems(group);
      const draggedItem = items[evt.oldIndex];

      const sel: string[] = this.store.selectedDifferentiators;
      if (sel.indexOf(draggedItem.differentiator) === -1) {
        sel.splice(0, sel.length);
      }

      const pending = [];
      const allAvail = this.store.allAvailableItems;
      for (const avail of allAvail) {
        if (avail.differentiator === draggedItem.differentiator) continue;
        if (sel.indexOf(avail.differentiator) !== -1) {
          pending.push(cloneItem(avail));
        }
      }
      this.store.pendingMultiDragItems = pending;
      (this.store as any)._draggedDifferentiator = draggedItem.differentiator;

      // Remove already-placed items from layout immediately (before the clone lands).
      // This only modifies layout arrays, not layoutVersion, so filteredItems won't recompute mid-drag.
      for (const diff of sel) {
        if (this.placedMap[diff]) {
          removeItemFromLayout(this.store.layoutData, diff);
        }
      }
      if (sel.length === 0 && this.placedMap[draggedItem.differentiator]) {
        removeItemFromLayout(this.store.layoutData, draggedItem.differentiator);
      }
    },
    onDragEnd() {
      // Process pending multi-drag items — by now vuedraggable has placed the
      // dragged clone, so we can find it in the layout and insert the rest after it.
      processPendingDrop(this.store);

      this.store.isDragging = false;
      this.store.selectedDifferentiators.splice(0, this.store.selectedDifferentiators.length);
      this.lastClickedIndex = -1;
      this.lastClickedGroup = '';
      syncHiddenInput(this.store);
    },
  },
});
</script>
