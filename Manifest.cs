using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Buzz Editor Layout",
    Author = "Buzz Interactive",
    Website = "https://buzzinteractive.co.uk",
    Version = "1.0.0",
    Category = "Content"
)]

[assembly: Feature(
    Id = "Buzz.OrchardCore.EditorLayout",
    Name = "Editor Layout",
    Description = "Provides a visual editor for arranging content type editor fields into tabs, cards, and columns.",
    Dependencies = ["OrchardCore.ContentTypes"],
    Category = "Content"
)]
