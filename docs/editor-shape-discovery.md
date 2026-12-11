# Editor Shape Discovery

This document explains how the module enumerates the parts, fields, and sub-shapes that appear in the **Parts / Fields** sidebar of the layout editor. The discovery step turns a content type definition into a flat list of placeable shapes, each tagged with what it is (part / field / sub-shape) and what part owns it.

## Entry point

`AdminController.Edit` (`Controllers/AdminController.cs:53`) calls discovery before rendering the editor:

```csharp
var availableItems = await _discoveryService.DiscoverAsync(typeDefinition);
```

The result is passed to the view as `Model.AvailableItems`, then serialised into `window.__editorAvailableItems` by `Views/Admin/Edit.cshtml:33` and read by the Vue store on boot.

## Discovery service

`Services/EditorShapeDiscoveryService.cs` — registered as a scoped service in `Startup.ConfigureServices` (`Startup.cs:36`).

### Flow inside `DiscoverAsync`

```
ContentManager.NewAsync(typeName)              // create an in-memory content item
→ ContentItemDisplayManager.BuildEditorAsync   // run every part/field display driver
→ Walk(rootShape, ...)                         // depth-first traversal
→ TryRecord(shape) → Classify(shape)           // filter + tag each shape
→ List<AvailableLayoutItem>                    // returned to controller
```

Code references:
- `EditorShapeDiscoveryService.cs:36-64` — `DiscoverAsync`
- `EditorShapeDiscoveryService.cs:66-100` — `Walk` (depth-first; traverses `Shape.Items` and any `IShape` value in `Shape.Properties`, skipping `ZoneOnDemand` placeholders)
- `EditorShapeDiscoveryService.cs:102-147` — `TryRecord` (keeps only `*_Edit` shapes with a differentiator; drops the generic `ContentPart_Edit` wrapper)
- `EditorShapeDiscoveryService.cs:149-210` — `Classify` (resolves each shape to a `Part`, `Field`, or `SubShape`)

### Surfacing hidden shapes

`BuildEditorAsync` invokes the full display pipeline, which includes every registered `IShapePlacementProvider` — including this module's own `EditorLayoutPlacementProvider`. Shapes that `placement.json` (or another provider) hides with `-` are never added to the shape tree, so the walker would not find them and they could not be placed.

The fix:

1. `DiscoverAsync` sets `IEditorLayoutDiscoveryState.IsDiscovering = true` before `BuildEditorAsync`, resets it in `finally` (`EditorShapeDiscoveryService.cs:41-54`).
2. While the flag is set, `EditorLayoutPlacementProvider.BuildPlacementInfoResolverAsync` returns `DiscoveryUnhideResolver` instead of the saved layout (`Services/EditorLayoutPlacementProvider.cs:30-33`). It places every shape in the `Content` zone; because module providers run after the shape-table provider and the later placement wins, any upstream `-` is overridden and the shape lands in the tree. The saved layout is not applied during discovery.

The state object is scoped per request (`Services/EditorLayoutDiscoveryState.cs`, registered in `Startup.cs:35`).

## Classification rules

`Classify` (`EditorShapeDiscoveryService.cs:149`) inspects the shape's `Type` and `Differentiator` against a lookup of registered parts and their fields:

| Differentiator pattern | Owning part exists? | Sub-segment is a known field? | Result `ItemType` |
| --- | --- | --- | --- |
| `{PartName}` | yes | n/a | `Part` |
| `{PartName}-{FieldName}` | yes | yes | `Field` |
| `{PartName}-{Other}` | yes | no | `SubShape` (e.g. `SeoMetaPart-OpenGraph`) |
| anything else | no | n/a | `SubShape` (humanised fallback) |

The part lookup is built once per call by `BuildPartLookup` (`EditorShapeDiscoveryService.cs:247-268`), reading `ContentTypeDefinition.Parts` and each part's `PartDefinition.Fields`.

### Output shape

Each entry is an `AvailableLayoutItem` (`ViewModels/EditorLayoutViewModel.cs:16-23`):

```csharp
public class AvailableLayoutItem
{
    public string ShapeType { get; set; }      // e.g. "SeoMetaPart_Edit"
    public string Differentiator { get; set; } // e.g. "SeoMetaPart" or "SeoMetaPart-OpenGraph"
    public string DisplayName { get; set; }    // human-readable label
    public string ItemType { get; set; }       // "Part", "Field", "SubShape"
    public string ParentPartName { get; set; } // owning part's display name, for fields/sub-shapes
}
```

## How discovery results are used downstream

- The Vue store's `migrateLayoutData` (`Assets/EditorLayout/store.ts:359`) matches saved layout items against the discovery list by differentiator (with a display-name + item-type fallback). It overwrites the saved item's metadata with the live values and drops any item that no longer matches anything — that's the orphan prune for parts/fields removed from the type.
- `AvailableItems.vue` (`Assets/EditorLayout/components/AvailableItems.vue:145-154`) splits the list into the **Parts** group (`Part` + `SubShape`) and the **Fields** group (`Field`) for the sidebar.
- `EditorLayoutDefaultBuilder` (`Services/EditorLayoutDefaultBuilder.cs`) uses the same list to seed the default layout when no settings exist.

## File map

| Concern | File |
| --- | --- |
| Discovery service | `Services/EditorShapeDiscoveryService.cs` |
| Discovery flag interface | `Services/IEditorLayoutDiscoveryState.cs` |
| Discovery flag implementation | `Services/EditorLayoutDiscoveryState.cs` |
| Placement provider (reads the flag; `DiscoveryUnhideResolver`) | `Services/EditorLayoutPlacementProvider.cs` |
| Output model | `ViewModels/EditorLayoutViewModel.cs` |
| DI registrations | `Startup.cs` |
| Controller call site | `Controllers/AdminController.cs` |
| View bridge to JS | `Views/Admin/Edit.cshtml` |
| Client-side migration / orphan prune | `Assets/EditorLayout/store.ts` |
| Sidebar rendering | `Assets/EditorLayout/components/AvailableItems.vue` |
