<template>
  <div class="tab-pane py-3">
    <draggable
      :list="tab.cards"
      class="editor-layout-cards-container"
      handle=".widget-editor-handle"
      :animation="150"
      @end="onCardsReorder"
      @change="onCardsReorder"
      item-key="name"
    >
      <template #item="{ element: card, index: cardIdx }">
        <layout-card
          :card="card"
          :store="store"
          @rename="(name) => renameCard(cardIdx, name)"
          @delete="deleteCard(cardIdx)"
          @add-column="addCardColumn(cardIdx)"
        />
      </template>
    </draggable>
    <button type="button" class="btn btn-sm btn-primary mt-2" @click="handleAddCard">
      <i class="fa-solid fa-plus me-1"></i>Add Card
    </button>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import draggable from 'vuedraggable';
import { showPrompt, syncHiddenInput, distributeColumnSizes } from '../store';
import LayoutCard from './LayoutCard.vue';

export default defineComponent({
  name: 'TabPane',
  components: { draggable, LayoutCard },
  props: {
    tab: { type: Object, required: true },
    tabIndex: { type: Number, required: true },
    store: { type: Object, required: true },
  },
  methods: {
    renameCard(cardIdx: number, name: string) {
      if (name) {
        this.store.layoutData.tabs[this.tabIndex].cards[cardIdx].name = name;
        syncHiddenInput(this.store);
      }
    },
    deleteCard(cardIdx: number) {
      this.store.layoutData.tabs[this.tabIndex].cards.splice(cardIdx, 1);
      syncHiddenInput(this.store);
    },
    addCardColumn(cardIdx: number) {
      const card = this.store.layoutData.tabs[this.tabIndex].cards[cardIdx];
      card.columns.push({ size: 'md-6', position: String(card.columns.length + 1), items: [] });
      distributeColumnSizes(card.columns);
      syncHiddenInput(this.store);
    },
    handleAddCard() {
      showPrompt(this.store, 'Add Card', '', (name: string) => {
        this.store.layoutData.tabs[this.tabIndex].cards.push({
          name,
          position: String(this.store.layoutData.tabs[this.tabIndex].cards.length + 1),
          columns: [{ name: 'Content', size: 'md-12', position: '0', items: [] }],
          items: [],
        });
        syncHiddenInput(this.store);
      });
    },
    onCardsReorder() {
      syncHiddenInput(this.store);
    },
  },
});
</script>
