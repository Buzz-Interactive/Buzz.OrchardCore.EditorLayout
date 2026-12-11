# Buzz.OrchardCore.EditorLayout

A visual drag-and-drop editor for arranging content type editor fields into **tabs**, **cards**, and **columns** in [OrchardCore](https://orchardcore.net/).

By default, OrchardCore renders all parts and fields on a content type's editor in a single flat list. This module lets you organise them into a structured layout using a drag-and-drop interface — without writing any `placement.json` or code.

## Features

- **Tabs** — Group fields across multiple tabs on the editor
- **Cards** — Visually group related fields within a tab
- **Columns** — Arrange fields side-by-side using Bootstrap's grid (e.g. two `col-md-6` columns)
- **Drag and drop** — Reorder fields, move them between tabs/cards/columns
- **Per content type** — Each content type has its own layout, enabled independently
- **Deployment support** — Export and import layouts via OrchardCore deployment plans and recipes

## Requirements

- [.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- OrchardCore 3.x (use the 1.x release for OrchardCore 2.x)

## Installation

This module is not published to NuGet. Add it to your OrchardCore web project as
a project reference:

```bash
dotnet add path/to/YourSite.csproj reference path/to/Buzz.OrchardCore.EditorLayout/Buzz.OrchardCore.EditorLayout.csproj
```

Then enable the **Editor Layout** feature from the OrchardCore admin under
**Tools → Features**, or via a recipe:

```json
{
  "name": "feature",
  "enable": [
    "Buzz.OrchardCore.EditorLayout"
  ]
}
```

### Upgrading from 1.x

Version 2.0 targets OrchardCore 3.x and .NET 10. Saved layouts carry over unchanged — no
migration is needed. Upgrade your site to OrchardCore 3, then update the module reference.

## Usage

1. Go to **Design → Content Definition → Content Types** and edit a content type.
2. Click the **Editor Layout** button that appears on the content type editor page.
3. Toggle **Enable Editor Layout** on.
4. Arrange your parts and fields:
   - **Add tabs** to create tabbed sections on the editor.
   - **Add cards** within a tab to group fields in a bordered card.
   - **Add columns** to a card (**Actions → Add Column**) to place fields side-by-side.
   - **Drag items** from the *Parts / Fields* sidebar into cards or columns.
   - **Reorder items** by dragging them within or between containers.
5. Click **Save**.

When a content item of that type is edited, the editor renders its fields using the configured layout.

### Reset to defaults

Click **Reset to Defaults** to regenerate the layout from existing placement rules. This is useful when you've added new parts or fields to a content type and want to incorporate them.

## How it works

The module stores each content type's layout in a single `EditorLayoutDocument` in the site database. At runtime, an `IShapePlacementProvider` translates the layout into OrchardCore placement strings (e.g. `Parts:3#Main;2%Details;2|Col2_md-6;2`), which drive the tab, card, and column rendering in the admin editor.

OrchardCore 3 renders every shape with a column modifier in its own column. So that several fields can stack inside one column, the module adds a `ColumnGrouping__EditorLayout` alternate that groups shapes by column name. It applies only to shapes placed by this module.

See [`docs/editor-shape-discovery.md`](docs/editor-shape-discovery.md) for details on how editor shapes are discovered.

## Building from source

### Build the module

```bash
dotnet build
```

### Build the frontend assets

The Editor Layout UI is built with Vue 3, TypeScript, and Vite. Source files live in
`Assets/EditorLayout/`.

```bash
cd Assets
npm install
npm run build
```

This compiles the Vue components and outputs `wwwroot/Scripts/editor-layout.js`.

For development with automatic rebuilds on file changes:

```bash
npm run dev
```

The built `editor-layout.js` is committed to the repository so consumers don't need Node.js installed. Only rebuild it when modifying the frontend source.

## Contributing

Issues and pull requests are welcome. Please keep changes focused and include a clear description of the problem being solved.

## License

Released under the [MIT License](LICENSE).
