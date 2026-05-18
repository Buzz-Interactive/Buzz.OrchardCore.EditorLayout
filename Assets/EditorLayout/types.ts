export interface EditorLayoutItem {
  shapeType: string;
  differentiator: string;
  displayName: string;
  itemType: string;
  parentPartName?: string;
  position: string;
  isHidden?: boolean;
}

export interface EditorColumn {
  name?: string;
  size: string;
  position: string;
  items: EditorLayoutItem[];
}

export interface EditorCard {
  name: string;
  position: string;
  columns: EditorColumn[];
  items: EditorLayoutItem[];
  _collapsed?: boolean;
}

export interface EditorTab {
  name: string;
  position: string;
  cards: EditorCard[];
  columns: EditorColumn[];
  items: EditorLayoutItem[];
}

export interface EditorLayoutSettings {
  isEnabled: boolean;
  tabs: EditorTab[];
}

export interface AvailableLayoutItem {
  shapeType: string;
  differentiator: string;
  displayName: string;
  itemType: string;
  parentPartName?: string;
}

export interface ColumnSize {
  value: string;
  pct: string;
}
