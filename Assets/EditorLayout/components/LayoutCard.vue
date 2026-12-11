<template>
  <div class="widget widget-editor card" :class="{ collapsed: isCollapsed }">
    <div class="widget-editor-header card-header text-muted py-1 ps-2 pe-1 d-flex align-items-center">
      <div class="widget-editor-handle">
        <i class="fa-solid fa-arrows-alt" aria-hidden="true"></i>
      </div>
      <button type="button" class="btn btn-outline-secondary btn-sm widget-editor-btn-toggle widget-editor-btn-collapse" @click="isCollapsed = true">
        <i class="fa-solid fa-angle-down" aria-hidden="true"></i>
      </button>
      <button type="button" class="btn btn-outline-secondary btn-sm widget-editor-btn-toggle widget-editor-btn-expand" @click="isCollapsed = false">
        <i class="fa-solid fa-angle-right" aria-hidden="true"></i>
      </button>
      <span class="card-name-editable ms-1" @dblclick="handleRename">{{ card.name }}</span>
      <div class="d-flex gap-1 ms-auto">
        <div class="dropdown">
          <button type="button" class="btn btn-sm btn-secondary dropdown-toggle" data-bs-toggle="dropdown" aria-expanded="false">Actions</button>
          <ul class="dropdown-menu dropdown-menu-end">
            <li><a class="dropdown-item" href="#" @click.prevent="$emit('add-column')">Add Column</a></li>
            <li v-if="!isContentCard"><a class="dropdown-item" href="#" @click.prevent="handleRename">Rename</a></li>
          </ul>
        </div>
        <button v-if="!isContentCard" type="button" class="btn btn-sm btn-danger" @click="handleDelete">
          <i class="fa-solid fa-trash" aria-hidden="true"></i>
        </button>
      </div>
    </div>
    <div class="widget-editor-body card-body">
      <div class="row g-3">
        <layout-column
          v-for="(col, colIdx) in card.columns"
          :key="colIdx"
          :column="col"
          :store="store"
          :is-content-column="col.name === 'Content'"
          @remove="removeColumn(colIdx)"
        />
      </div>
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { showPrompt, showConfirm, syncHiddenInput, distributeColumnSizes } from '../store';
import LayoutColumn from './LayoutColumn.vue';

export default defineComponent({
  name: 'LayoutCard',
  components: { LayoutColumn },
  props: {
    card: { type: Object, required: true },
    store: { type: Object, required: true },
  },
  data() {
    return {
      isCollapsed: (this as any).card._collapsed ?? false,
    };
  },
  computed: {
    isContentCard(): boolean {
      return this.card.name === 'Content';
    },
  },
  methods: {
    handleRename() {
      showPrompt(this.store, 'Rename Card', this.card.name, (newName: string) => {
        this.$emit('rename', newName);
      });
    },
    handleDelete() {
      showConfirm(this.store, 'Delete Card', `Delete "${this.card.name}"? Items will return to the available pool.`, () => {
        this.$emit('delete');
      });
    },
    removeColumn(colIdx: number) {
      this.card.columns.splice(colIdx, 1);
      distributeColumnSizes(this.card.columns);
      syncHiddenInput(this.store);
    },
  },
});
</script>
