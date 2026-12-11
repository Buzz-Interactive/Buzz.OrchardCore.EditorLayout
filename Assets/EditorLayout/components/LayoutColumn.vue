<template>
  <div :class="[bsClass, 'widget-template']">
    <div class="widget widget-editor card my-1">
      <div class="widget-editor-header card-header text-muted py-1 ps-2 pe-1 d-flex align-items-center">
        <div class="btn-group btn-group-sm">
          <button
            type="button"
            class="btn btn-secondary btn-sm dropdown-toggle"
            data-bs-toggle="dropdown"
            aria-expanded="false"
          >
            {{ currentPct }}
          </button>
          <div class="dropdown-menu">
            <label
              v-for="s in sizes"
              :key="s.value"
              class="btn btn-secondary dropdown-item"
              :class="{ active: s.value === column.size }"
              @click.prevent="setSize(s.value)"
            >
              {{ s.pct }}
            </label>
          </div>
        </div>
        <span class="ms-auto"></span>
        <button v-if="!isContentColumn" type="button" class="btn btn-sm btn-danger" @click="$emit('remove')">
          <i class="fa-solid fa-trash" aria-hidden="true"></i>
        </button>
      </div>
      <div class="widget-editor-body card-body p-2">
        <draggable
          :list="column.items"
          group="editor-layout-items"
          class="editor-layout-drop-zone"
          ghost-class="sortable-ghost"
          chosen-class="sortable-chosen"
          :animation="150"
          @start="onColumnDragStart"
          @end="onDragEnd"
          @change="onDragChange"
          item-key="differentiator"
        >
          <template #item="{ element: item, index }">
            <layout-item
              :item="item"
              :selected="isSelected(item.differentiator)"
              :show-visibility-toggle="true"
              @toggle-visibility="toggleVisibility()"
              @click="onItemClick(item, index, $event)"
            />
          </template>
        </draggable>
        <div class="btn-group btn-bag-add mt-1 d-md-none">
          <button
            type="button"
            class="btn btn-primary btn-sm dropdown-toggle"
            data-bs-toggle="dropdown"
            aria-haspopup="true"
            aria-expanded="false"
          >
            Add Item
          </button>
          <div class="dropdown-menu">
            <a
              v-for="avail in allItems"
              :key="avail.differentiator"
              class="dropdown-item d-flex align-items-center"
              href="#"
              :title="placedMap[avail.differentiator] ? placementTooltip(avail) : ''"
              @click.prevent="addItem(avail)"
            >
              <span class="me-auto">{{ avail.displayName }}</span>
            </a>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import draggable from 'vuedraggable';
import { columnSizes, syncHiddenInput, getPlacedKeys, getItemPlacement, cloneItem, removeItemFromLayout, findLayoutItem, processPendingDrop } from '../store';
import type { AvailableLayoutItem, EditorLayoutItem } from '../types';
import LayoutItem from './LayoutItem.vue';

export default defineComponent({
  name: 'LayoutColumn',
  components: { draggable, LayoutItem },
  props: {
    column: { type: Object, required: true },
    store: { type: Object, required: true },
    isContentColumn: { type: Boolean, default: false },
  },
  data() {
    return {
      lastClickedIndex: -1,
      didDrag: false,
    };
  },
  computed: {
    bsClass(): string {
      return this.column.size ? `col-${this.column.size}` : 'col-md-6';
    },
    currentPct(): string {
      const match = columnSizes.find((s) => s.value === this.column.size);
      return match ? match.pct : '50%';
    },
    sizes() {
      return columnSizes;
    },
    allItems() {
      return this.store.allAvailableItems;
    },
    placedMap(): Record<string, boolean> {
      void this.store.layoutVersion;
      const keys = getPlacedKeys(this.store.layoutData);
      const map: Record<string, boolean> = {};
      for (const item of this.store.allAvailableItems) {
        map[item.differentiator] = keys.has(item.differentiator);
      }
      return map;
    },
  },
  methods: {
    isSelected(differentiator: string): boolean {
      return this.store.selectedDifferentiators.indexOf(differentiator) !== -1;
    },
    onItemClick(item: any, index: number, event: MouseEvent) {
      if (this.didDrag) {
        this.didDrag = false;
        return;
      }
      const sel: string[] = this.store.selectedDifferentiators;
      if (event.shiftKey && this.lastClickedIndex >= 0) {
        const from = Math.min(this.lastClickedIndex, index);
        const to = Math.max(this.lastClickedIndex, index);
        for (let i = from; i <= to; i++) {
          const diff = this.column.items[i].differentiator;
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
      this.lastClickedIndex = index;
    },
    toggleVisibility() {
      syncHiddenInput(this.store);
    },
    setSize(value: string) {
      this.column.size = value;
      syncHiddenInput(this.store);
    },
    placementTooltip(item: any): string {
      const placement = getItemPlacement(this.store.layoutData, item.differentiator);
      if (!placement) return '';
      return `Placed: ${placement.tab} > ${placement.card}`;
    },
    addItem(avail: AvailableLayoutItem) {
      if (this.placedMap[avail.differentiator]) {
        removeItemFromLayout(this.store.layoutData, avail.differentiator);
      }
      this.column.items.push(cloneItem(avail));
      syncHiddenInput(this.store);
    },
    onColumnDragStart(evt: any) {
      this.didDrag = true;
      this.store.isDragging = true;
      const draggedItem = this.column.items[evt.oldIndex];
      const sel: string[] = this.store.selectedDifferentiators;

      if (sel.indexOf(draggedItem.differentiator) === -1) {
        // Dragged item not selected — solo drag, clear selection
        sel.splice(0, sel.length);
        return;
      }

      // Collect other selected items from the layout, clone them, then remove originals
      const pending: EditorLayoutItem[] = [];
      for (const diff of sel) {
        if (diff === draggedItem.differentiator) continue;
        const found = findLayoutItem(this.store.layoutData, diff);
        if (found) {
          pending.push({ ...found });
        }
      }
      // Remove after cloning so we don't lose data
      for (const diff of sel) {
        if (diff === draggedItem.differentiator) continue;
        removeItemFromLayout(this.store.layoutData, diff);
      }
      this.store.pendingMultiDragItems = pending;
      (this.store as any)._draggedDifferentiator = draggedItem.differentiator;
    },
    onDragChange() {
      syncHiddenInput(this.store);
    },
    onDragEnd() {
      this.didDrag = true;

      // Process pending multi-drag items — by now vuedraggable has placed the
      // dragged item, so we can find it in the layout and insert the rest after it.
      processPendingDrop(this.store);

      this.store.isDragging = false;
      this.store.selectedDifferentiators.splice(0, this.store.selectedDifferentiators.length);
      syncHiddenInput(this.store);
    },
  },
});
</script>
