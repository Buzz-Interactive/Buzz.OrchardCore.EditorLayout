import Vue from 'vue';
import { createStore, syncHiddenInput } from './store';
import EditorLayout from './components/EditorLayout.vue';

declare global {
  interface Window {
    __editorLayoutData: any;
    __editorDefaultLayout: any;
    __editorAvailableItems: any[];
    __editorIsEnabled: boolean;
    __editorActiveTabIndex: number;
    __editorContentType: string;
    __editorPreviewPlacementUrl: string;
  }
}

const el = document.getElementById('editor-layout-app');
if (el) {
  const form = el.closest('form');
  const tokenInput = form?.querySelector<HTMLInputElement>('input[name="__RequestVerificationToken"]');

  const store = createStore(
    window.__editorLayoutData || {},
    window.__editorDefaultLayout || {},
    window.__editorAvailableItems || [],
    !!window.__editorIsEnabled,
    window.__editorActiveTabIndex || 0,
    window.__editorContentType || '',
    tokenInput?.value || '',
    window.__editorPreviewPlacementUrl || '',
  );

  new Vue({
    el,
    render(h) {
      return h(EditorLayout, { props: { store } });
    },
  });

  // Sync hidden inputs on form submit to ensure the latest state is saved.
  if (form) {
    form.addEventListener('submit', () => syncHiddenInput(store));
  }
}
