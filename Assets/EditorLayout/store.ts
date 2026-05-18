import Vue from 'vue';
import type {
  EditorLayoutSettings,
  EditorLayoutItem,
  EditorTab,
  AvailableLayoutItem,
  ColumnSize,
} from './types';

export const columnSizes: ColumnSize[] = [
  { value: 'md-3', pct: '25%' },
  { value: 'md-4', pct: '33%' },
  { value: 'md-6', pct: '50%' },
  { value: 'md-8', pct: '66%' },
  { value: 'md-9', pct: '75%' },
  { value: 'md-12', pct: '100%' },
];

// Even column distributions within a 12-col grid.
// Columns are grouped into rows of up to 4. Each row distributes evenly.
const evenSizeByCount: Record<number, string> = {
  1: 'md-12',
  2: 'md-6',
  3: 'md-4',
  4: 'md-3',
};

export function distributeColumnSizes(columns: { size: string }[]): void {
  const count = columns.length;
  if (count <= 4) {
    const size = evenSizeByCount[count];
    for (const col of columns) {
      col.size = size;
    }
  } else {
    // First 4 columns fill the first row evenly
    for (let i = 0; i < 4; i++) {
      columns[i].size = 'md-3';
    }
    // Remaining columns form a new row, distributed evenly
    const remainder = count - 4;
    const remainderSize = evenSizeByCount[remainder] || 'md-3';
    for (let i = 4; i < count; i++) {
      columns[i].size = remainderSize;
    }
  }
}

export interface PlacementEntry {
  place: string;
  differentiator: string;
}

export interface StoreState {
  layoutData: EditorLayoutSettings;
  isEnabled: boolean;
  activeTabIndex: number;
  isDragging: boolean;
  allAvailableItems: AvailableLayoutItem[];
  defaultLayout: EditorLayoutSettings;
  layoutVersion: number;
  contentType: string;
  antiForgeryToken: string;
  previewPlacementUrl: string;
  // Multi-select drag state
  selectedDifferentiators: string[];
  pendingMultiDragItems: EditorLayoutItem[];
  // Modal state
  promptVisible: boolean;
  promptTitle: string;
  promptDefault: string;
  promptCallback: ((val: string) => void) | null;
  confirmVisible: boolean;
  confirmTitle: string;
  confirmMessage: string;
  confirmText: string;
  confirmCallback: (() => void) | null;
  placementPreviewVisible: boolean;
  placementPreviewLoading: boolean;
  placementPreviewError: string | null;
  placementPreviewData: Record<string, PlacementEntry[]> | null;
  placementPreviewIsEnabled: boolean;
}

export function createStore(
  initialLayout: EditorLayoutSettings,
  defaultLayout: EditorLayoutSettings,
  allAvailableItems: AvailableLayoutItem[],
  initialEnabled: boolean,
  initialActiveTabIndex: number = 0,
  contentType: string = '',
  antiForgeryToken: string = '',
  previewPlacementUrl: string = '',
): StoreState {
  const state: StoreState = Vue.observable({
    layoutData: {
      isEnabled: initialLayout.isEnabled ?? false,
      tabs: initialLayout.tabs ?? [],
    },
    isEnabled: initialEnabled,
    activeTabIndex: initialActiveTabIndex,
    isDragging: false,
    allAvailableItems,
    defaultLayout,
    layoutVersion: 0,
    contentType,
    antiForgeryToken,
    previewPlacementUrl,
    selectedDifferentiators: [],
    pendingMultiDragItems: [],
    promptVisible: false,
    promptTitle: '',
    promptDefault: '',
    promptCallback: null,
    confirmVisible: false,
    confirmTitle: '',
    confirmMessage: '',
    confirmText: 'Delete',
    confirmCallback: null,
    placementPreviewVisible: false,
    placementPreviewLoading: false,
    placementPreviewError: null,
    placementPreviewData: null,
    placementPreviewIsEnabled: false,
  });

  normalizeTabs(state.layoutData);
  if (isLayoutEmpty(state.layoutData)) {
    applyDefaultLayout(state);
    normalizeTabs(state.layoutData);
  }
  ensureContentTab(state.layoutData);
  migrateLayoutData(state.layoutData, allAvailableItems);
  // Clamp active tab index to valid range after normalization
  if (state.activeTabIndex >= state.layoutData.tabs.length) {
    state.activeTabIndex = Math.max(0, state.layoutData.tabs.length - 1);
  }

  syncHiddenInput(state);

  return state;
}

// --- Helpers ---

export function getPlacedKeys(layoutData: EditorLayoutSettings): Set<string> {
  const keys = new Set<string>();
  for (const tab of layoutData.tabs) {
    for (const item of tab.items) keys.add(item.differentiator);
    for (const col of tab.columns) {
      for (const item of col.items) keys.add(item.differentiator);
    }
    for (const card of tab.cards) {
      for (const item of card.items) keys.add(item.differentiator);
      for (const col of card.columns) {
        for (const item of col.items) keys.add(item.differentiator);
      }
    }
  }
  return keys;
}

export function getItemPlacement(layoutData: EditorLayoutSettings, differentiator: string): { tab: string; card: string } | null {
  for (const tab of layoutData.tabs) {
    for (const card of tab.cards) {
      for (const item of card.items) {
        if (item.differentiator === differentiator) return { tab: tab.name, card: card.name };
      }
      for (const col of card.columns) {
        for (const item of col.items) {
          if (item.differentiator === differentiator) return { tab: tab.name, card: card.name };
        }
      }
    }
    for (const item of tab.items) {
      if (item.differentiator === differentiator) return { tab: tab.name, card: 'Content' };
    }
    for (const col of tab.columns) {
      for (const item of col.items) {
        if (item.differentiator === differentiator) return { tab: tab.name, card: 'Content' };
      }
    }
  }
  return null;
}

export function findLayoutItem(layoutData: EditorLayoutSettings, differentiator: string): EditorLayoutItem | null {
  const result = findItemContainer(layoutData, differentiator);
  return result ? result.items[result.index] : null;
}

export function findItemContainer(layoutData: EditorLayoutSettings, differentiator: string): { items: EditorLayoutItem[]; index: number } | null {
  for (const tab of layoutData.tabs) {
    for (let i = 0; i < tab.items.length; i++) {
      if (tab.items[i].differentiator === differentiator) return { items: tab.items, index: i };
    }
    for (const col of tab.columns) {
      for (let i = 0; i < col.items.length; i++) {
        if (col.items[i].differentiator === differentiator) return { items: col.items, index: i };
      }
    }
    for (const card of tab.cards) {
      for (let i = 0; i < card.items.length; i++) {
        if (card.items[i].differentiator === differentiator) return { items: card.items, index: i };
      }
      for (const col of card.columns) {
        for (let i = 0; i < col.items.length; i++) {
          if (col.items[i].differentiator === differentiator) return { items: col.items, index: i };
        }
      }
    }
  }
  return null;
}

/** Process any pending multi-drag items by finding the anchor item in the layout and inserting after it. */
export function processPendingDrop(store: StoreState): void {
  const draggedDiff: string | null = (store as any)._draggedDifferentiator;
  if (!draggedDiff) return;

  // Insert pending items after the dragged item
  if (store.pendingMultiDragItems.length > 0) {
    const container = findItemContainer(store.layoutData, draggedDiff);
    if (container) {
      container.items.splice(container.index + 1, 0, ...store.pendingMultiDragItems);
    }
  }

  // Clean up
  store.pendingMultiDragItems = [];
  (store as any)._draggedDifferentiator = null;
}

export function removeItemFromLayout(layoutData: EditorLayoutSettings, differentiator: string): void {
  for (const tab of layoutData.tabs) {
    tab.items = tab.items.filter((i) => i.differentiator !== differentiator);
    for (const col of tab.columns) {
      col.items = col.items.filter((i) => i.differentiator !== differentiator);
    }
    for (const card of tab.cards) {
      card.items = card.items.filter((i) => i.differentiator !== differentiator);
      for (const col of card.columns) {
        col.items = col.items.filter((i) => i.differentiator !== differentiator);
      }
    }
  }
}

/** Check if a card has any items (in columns or loose). */
export function cardHasItems(card: { items?: EditorLayoutItem[]; columns?: { items?: EditorLayoutItem[] }[] }): boolean {
  if (card.items && card.items.length > 0) return true;
  if (card.columns && card.columns.some((c) => c.items && c.items.length > 0)) return true;
  return false;
}

export function getUnplacedItems(state: StoreState): AvailableLayoutItem[] {
  const placed = getPlacedKeys(state.layoutData);
  return state.allAvailableItems.filter((item) => !placed.has(item.differentiator));
}

export function normalizeTabs(layoutData: EditorLayoutSettings): void {
  if (!layoutData.tabs) {
    layoutData.tabs = [];
  }
  for (const tab of layoutData.tabs) {
    if (!tab.items) tab.items = [];
    if (!tab.cards) tab.cards = [];
    if (!tab.columns) tab.columns = [];
    for (const card of tab.cards) {
      if (!card.items) card.items = [];
      if (!card.columns) card.columns = [];
      for (const col of card.columns) {
        if (!col.items) col.items = [];
      }

      // Migrate loose card items into a "Content" column.
      if (card.items.length > 0) {
        let contentCol = card.columns.find((c) => c.name === 'Content');
        if (!contentCol) {
          contentCol = { name: 'Content', size: 'md-12', position: '0', items: [] };
          card.columns.unshift(contentCol);
        }
        contentCol.items.push(...card.items);
        card.items = [];
      }

      // Ensure every card has a "Content" column.
      if (!card.columns.some((c) => c.name === 'Content')) {
        card.columns.unshift({ name: 'Content', size: 'md-12', position: '0', items: [] });
      }
    }
    for (const col of tab.columns) {
      if (!col.items) col.items = [];
    }

    // Migrate loose tab items and columns into a "Content" card.
    // OrchardCore renders items without a card in an implicit "Content" card,
    // so wrapping them explicitly lets users reorder them alongside other cards.
    if (tab.items.length > 0 || tab.columns.length > 0) {
      let contentCard = tab.cards.find((c) => c.name === 'Content');
      if (!contentCard) {
        contentCard = { name: 'Content', position: '0', columns: [{ name: 'Content', size: 'md-12', position: '0', items: [] }], items: [] };
        tab.cards.unshift(contentCard);
      }
      if (tab.items.length > 0) {
        // Push into the Content column (not card.items) since card-level migration already ran.
        let contentCol = contentCard.columns.find((c) => c.name === 'Content');
        if (!contentCol) {
          contentCol = { name: 'Content', size: 'md-12', position: '0', items: [] };
          contentCard.columns.unshift(contentCol);
        }
        contentCol.items.push(...tab.items);
        tab.items = [];
      }
      if (tab.columns.length > 0) {
        contentCard.columns.push(...tab.columns);
        tab.columns = [];
      }
    }

    // Ensure every tab has a "Content" card (non-deletable default).
    if (!tab.cards.some((c) => c.name === 'Content')) {
      tab.cards.unshift({ name: 'Content', position: '0', columns: [], items: [] });
    }
  }
}

export function tabHasItems(tab: EditorTab): boolean {
  if (tab.items && tab.items.length > 0) return true;
  if (tab.columns && tab.columns.some((c) => c.items && c.items.length > 0)) return true;
  if (tab.cards && tab.cards.some((card) => cardHasItems(card))) return true;
  return false;
}

function isLayoutEmpty(layoutData: EditorLayoutSettings): boolean {
  if (!layoutData.tabs || layoutData.tabs.length === 0) return true;
  return layoutData.tabs.every((tab) => !tabHasItems(tab));
}

export function applyDefaultLayout(state: StoreState): void {
  state.layoutData.tabs = JSON.parse(JSON.stringify(state.defaultLayout.tabs || []));
  normalizeTabs(state.layoutData);
  ensureContentTab(state.layoutData);
}

export function ensureContentTab(layoutData: EditorLayoutSettings): void {
  const hasContent = layoutData.tabs.some((tab) => tab.name === 'Content');
  if (!hasContent) {
    layoutData.tabs.unshift({
      name: 'Content',
      position: '1',
      cards: [{ name: 'Content', position: '0', columns: [], items: [] }],
      columns: [],
      items: [],
    });
  }
}

function migrateLayoutData(layoutData: EditorLayoutSettings, allAvailableItems: AvailableLayoutItem[]): void {
  const byDifferentiator = new Map<string, AvailableLayoutItem>();
  const byDisplayName = new Map<string, AvailableLayoutItem>();
  for (const item of allAvailableItems) {
    byDifferentiator.set(item.differentiator, item);
    byDisplayName.set(`${item.displayName}|${item.itemType}`, item);
  }

  // Migrates an item against the live discovery data. Returns false when the part/field is no
  // longer attached to the content type so the caller can prune it from the layout — otherwise
  // the orphan would render forever and be written back to settings on every save.
  function migrateAndKeep(item: EditorLayoutItem): boolean {
    let match = byDifferentiator.get(item.differentiator);
    if (!match) {
      match = byDisplayName.get(`${item.displayName}|${item.itemType}`);
    }
    if (!match) {
      return false;
    }
    item.shapeType = match.shapeType;
    item.differentiator = match.differentiator;
    item.displayName = match.displayName;
    item.itemType = match.itemType;
    item.parentPartName = match.parentPartName || '';
    if (item.isHidden === undefined) {
      Vue.set(item, 'isHidden', false);
    }
    return true;
  }

  for (const tab of layoutData.tabs) {
    tab.items = tab.items.filter(migrateAndKeep);
    for (const col of tab.columns) {
      col.items = col.items.filter(migrateAndKeep);
    }
    for (const card of tab.cards) {
      card.items = card.items.filter(migrateAndKeep);
      for (const col of card.columns) {
        col.items = col.items.filter(migrateAndKeep);
      }
    }
  }
}

/** Re-numbers `position` fields sequentially across the layout tree based on array order. */
export function renumberPositions(layoutData: EditorLayoutSettings): void {
  let pos = 0;
  for (let tabIdx = 0; tabIdx < layoutData.tabs.length; tabIdx++) {
    const tab = layoutData.tabs[tabIdx];
    tab.position = String(tabIdx + 1);
    for (const item of tab.items) item.position = String(++pos);
    for (let colIdx = 0; colIdx < tab.columns.length; colIdx++) {
      const col = tab.columns[colIdx];
      col.position = String(colIdx + 1);
      for (const item of col.items) item.position = String(++pos);
    }
    for (let cardIdx = 0; cardIdx < tab.cards.length; cardIdx++) {
      const card = tab.cards[cardIdx];
      card.position = String(cardIdx + 1);
      for (const item of card.items) item.position = String(++pos);
      for (let colIdx = 0; colIdx < card.columns.length; colIdx++) {
        const col = card.columns[colIdx];
        col.position = String(colIdx + 1);
        if (!col.name) col.name = colIdx === 0 ? 'Content' : undefined;
        for (const item of col.items) item.position = String(++pos);
      }
    }
  }
}

/** Bumps the reactivity counter so dependent computeds re-evaluate on the next tick. */
export function bumpVersion(state: StoreState): void {
  state.layoutVersion++;
}

/** Writes the current layout JSON and active tab index into the form's hidden inputs. */
export function serialiseStateToInputs(state: StoreState): void {
  const input = document.getElementById('layoutJson') as HTMLInputElement | null;
  if (input) {
    input.value = JSON.stringify(state.layoutData);
  }
  const tabInput = document.getElementById('activeTabIndex') as HTMLInputElement | null;
  if (tabInput) {
    tabInput.value = String(state.activeTabIndex);
  }
}

/**
 * Orchestrator called whenever the layout tree is mutated: renumbers positions, bumps the
 * reactivity counter, and pushes the updated state into the form's hidden inputs.
 */
export function syncHiddenInput(state: StoreState): void {
  renumberPositions(state.layoutData);
  bumpVersion(state);
  serialiseStateToInputs(state);
}

export function cloneItem(item: AvailableLayoutItem): EditorLayoutItem {
  return {
    shapeType: item.shapeType,
    differentiator: item.differentiator,
    displayName: item.displayName,
    itemType: item.itemType,
    parentPartName: item.parentPartName || '',
    position: '',
    isHidden: false,
  };
}

// --- Modal helpers ---

export function showPrompt(state: StoreState, title: string, defaultValue: string, callback: (val: string) => void): void {
  state.promptTitle = title;
  state.promptDefault = defaultValue;
  state.promptCallback = callback;
  state.promptVisible = true;
}

export function showConfirm(state: StoreState, title: string, message: string, callback: () => void, text?: string): void {
  state.confirmTitle = title;
  state.confirmMessage = message;
  state.confirmText = text || 'Delete';
  state.confirmCallback = callback;
  state.confirmVisible = true;
}

export async function showPlacementPreview(state: StoreState): Promise<void> {
  state.placementPreviewVisible = true;
  state.placementPreviewLoading = true;
  state.placementPreviewError = null;
  state.placementPreviewData = null;

  const body = new URLSearchParams();
  body.set('contentType', state.contentType);
  body.set('layoutJson', JSON.stringify(state.layoutData));

  try {
    const url = state.previewPlacementUrl || 'PreviewPlacement';
    const response = await fetch(url, {
      method: 'POST',
      credentials: 'same-origin',
      headers: {
        'Content-Type': 'application/x-www-form-urlencoded',
        'RequestVerificationToken': state.antiForgeryToken,
      },
      body: body.toString(),
    });

    if (!response.ok) {
      let message = `Request failed with status ${response.status}.`;
      try {
        const errBody = await response.json();
        if (errBody && typeof errBody.error === 'string') {
          message = errBody.error;
        }
      } catch {
        // ignore — fall back to the status message
      }
      state.placementPreviewError = message;
      return;
    }

    const data = await response.json();
    state.placementPreviewData = data.placement || {};
    state.placementPreviewIsEnabled = !!data.isEnabled;
  } catch (err) {
    state.placementPreviewError = err instanceof Error ? err.message : 'Failed to load placement.';
  } finally {
    state.placementPreviewLoading = false;
  }
}
