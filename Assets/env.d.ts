/// <reference types="vite/client" />

declare module '*.vue' {
  import Vue from 'vue';
  export default Vue;
}

declare module 'vuedraggable' {
  import Vue from 'vue';
  const component: typeof Vue;
  export default component;
}

declare const bootstrap: any;
