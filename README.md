# Revit Foundation Detailing

C# add-in for Revit 2026 that turns a foundation design exported as JSON into a Revit model.

The JSON comes from [Smart Foundation](https://github.com/cbastianM/smart-foundation), a web app for shallow foundation design. Together they take a project from calculation to BIM model.

From the JSON file (schema `foundationapp.revit` 2.0) it creates:

- one **footing family** per family in the file, based on `M_Footing-Rectangular.rfa`;
- one **type** per footing size (B x L x thickness);
- the **instances** in plan, with position, level and base elevation;
- the **geotechnical data** as type or instance parameters.

## Structure

| Project | Purpose |
|---|---|
| `FoundationDetail.Core` | Reads, validates and plans the JSON. No Revit dependency |
| `FoundationDetail.Cli` | Dry run: validates a file and prints what would be created |
| `FoundationDetail.Revit` | The add-in: command, families, types and placement |

## Requirements

- Revit 2026
- .NET 10 SDK
- `M_Footing-Rectangular.rfa` from the Autodesk Revit library. It is not included here: copy it to `families/`.

## Try a JSON file without Revit

```powershell
dotnet run --project .\src\FoundationDetail.Cli -- "path\to\foundations.json"
```

## Install the add-in

Close Revit, then run:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Install-FoundationDetail.ps1
```

Full documentation, including the JSON format, is in Spanish: [README.es.md](README.es.md).