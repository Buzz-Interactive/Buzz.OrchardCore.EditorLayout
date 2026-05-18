using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Buzz.OrchardCore.EditorLayout.Models;
using Buzz.OrchardCore.EditorLayout.Services;
using Buzz.OrchardCore.EditorLayout.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using OrchardCore.Admin;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.DisplayManagement.Notify;
using ContentTypesPermissions = OrchardCore.ContentTypes.Permissions;

namespace Buzz.OrchardCore.EditorLayout.Controllers;

[Admin]
public sealed class AdminController : Controller
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
    };

    private readonly IContentDefinitionManager _contentDefinitionManager;
    private readonly EditorLayoutManager _editorLayoutManager;
    private readonly EditorShapeDiscoveryService _discoveryService;
    private readonly EditorLayoutDefaultBuilder _defaultBuilder;
    private readonly IAuthorizationService _authorizationService;
    private readonly INotifier _notifier;
    private readonly IHtmlLocalizer H;

    public AdminController(
        IContentDefinitionManager contentDefinitionManager,
        EditorLayoutManager editorLayoutManager,
        EditorShapeDiscoveryService discoveryService,
        EditorLayoutDefaultBuilder defaultBuilder,
        IAuthorizationService authorizationService,
        INotifier notifier,
        IHtmlLocalizer<AdminController> localizer)
    {
        _contentDefinitionManager = contentDefinitionManager;
        _editorLayoutManager = editorLayoutManager;
        _discoveryService = discoveryService;
        _defaultBuilder = defaultBuilder;
        _authorizationService = authorizationService;
        _notifier = notifier;
        H = localizer;
    }

    public async Task<IActionResult> Edit(string contentType, int activeTabIndex = 0)
    {
        if (!await _authorizationService.AuthorizeAsync(User, ContentTypesPermissions.EditContentTypes))
        {
            return Forbid();
        }

        var typeDefinition = await _contentDefinitionManager.GetTypeDefinitionAsync(contentType);
        if (typeDefinition == null)
        {
            return NotFound();
        }

        var settings = await _editorLayoutManager.GetEditorLayoutAsync(contentType) ?? new EditorLayoutSettings();
        var availableItems = await _discoveryService.DiscoverAsync(typeDefinition);
        var defaultLayout = await _defaultBuilder.BuildAsync(typeDefinition, availableItems);

        var model = new EditorLayoutViewModel
        {
            ContentType = contentType,
            ContentTypeDisplayName = typeDefinition.DisplayName,
            IsEnabled = settings.IsEnabled,
            LayoutJson = JsonSerializer.Serialize(settings, _jsonOptions),
            DefaultLayoutJson = JsonSerializer.Serialize(defaultLayout, _jsonOptions),
            AvailableItems = availableItems,
            ActiveTabIndex = activeTabIndex,
        };

        return View(model);
    }

    [HttpPost]
    [ActionName(nameof(Edit))]
    public async Task<IActionResult> EditPost(EditorLayoutViewModel model, string submit)
    {
        if (!await _authorizationService.AuthorizeAsync(User, ContentTypesPermissions.EditContentTypes))
        {
            return Forbid();
        }

        var typeDefinition = await _contentDefinitionManager.GetTypeDefinitionAsync(model.ContentType);
        if (typeDefinition == null)
        {
            return NotFound();
        }

        EditorLayoutSettings settings;

        if (!string.IsNullOrEmpty(model.LayoutJson))
        {
            try
            {
                settings = JsonSerializer.Deserialize<EditorLayoutSettings>(model.LayoutJson, _jsonOptions)
                    ?? new EditorLayoutSettings();
            }
            catch (JsonException)
            {
                await _notifier.ErrorAsync(H["The layout could not be saved because it was malformed."]);
                return await RebuildEditViewAsync(model, typeDefinition.DisplayName);
            }
        }
        else
        {
            settings = new EditorLayoutSettings();
        }

        settings.IsEnabled = model.IsEnabled;

        await _editorLayoutManager.UpdateEditorLayoutAsync(model.ContentType, settings);

        await _notifier.SuccessAsync(H["Editor layout for {0} has been saved.", typeDefinition.DisplayName]);

        if (submit == "SaveAndContinue")
        {
            return RedirectToAction(nameof(Edit), new { contentType = model.ContentType, activeTabIndex = model.ActiveTabIndex });
        }

        return RedirectToAction("Edit", "Admin", new { area = "OrchardCore.ContentTypes", id = model.ContentType });
    }

    [HttpPost]
    public async Task<IActionResult> PreviewPlacement(string contentType, string layoutJson)
    {
        if (!await _authorizationService.AuthorizeAsync(User, ContentTypesPermissions.EditContentTypes))
        {
            return Forbid();
        }

        var typeDefinition = await _contentDefinitionManager.GetTypeDefinitionAsync(contentType);
        if (typeDefinition == null)
        {
            return NotFound();
        }

        EditorLayoutSettings settings;
        if (!string.IsNullOrEmpty(layoutJson))
        {
            try
            {
                settings = JsonSerializer.Deserialize<EditorLayoutSettings>(layoutJson, _jsonOptions)
                    ?? new EditorLayoutSettings();
            }
            catch (JsonException)
            {
                return BadRequest(new { error = "Malformed layout JSON." });
            }
        }
        else
        {
            settings = new EditorLayoutSettings();
        }

        var map = EditorLayoutPlacementProvider.BuildPlacementMap(settings, contentType);

        var grouped = map
            .GroupBy(kvp => kvp.Key.ShapeType)
            .OrderBy(g => g.Key, System.StringComparer.Ordinal)
            .ToDictionary(
                g => g.Key,
                g => g
                    .OrderBy(kvp => kvp.Value, System.StringComparer.Ordinal)
                    .Select(kvp => new
                    {
                        place = kvp.Value,
                        differentiator = kvp.Key.Differentiator,
                        contentType = new[] { contentType },
                    })
                    .ToArray());

        return Json(new { placement = grouped, isEnabled = settings.IsEnabled }, _jsonOptions);
    }

    /// <summary>
    /// Re-renders the edit view after a non-fatal save failure, preserving the user's submitted
    /// JSON so they don't lose work.
    /// </summary>
    private async Task<IActionResult> RebuildEditViewAsync(EditorLayoutViewModel posted, string contentTypeDisplayName)
    {
        var typeDefinition = await _contentDefinitionManager.GetTypeDefinitionAsync(posted.ContentType);
        var availableItems = typeDefinition is null
            ? []
            : await _discoveryService.DiscoverAsync(typeDefinition);
        var defaultLayout = typeDefinition is null
            ? new EditorLayoutSettings()
            : await _defaultBuilder.BuildAsync(typeDefinition, availableItems);

        posted.ContentTypeDisplayName = contentTypeDisplayName;
        posted.AvailableItems = availableItems;
        posted.DefaultLayoutJson = JsonSerializer.Serialize(defaultLayout, _jsonOptions);
        return View(nameof(Edit), posted);
    }
}
