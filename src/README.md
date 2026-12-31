# Paints App

The app is a locally hosted Blazor WebAssembly UI with an ASP.NET Core API and a persistent SQLite database. It requires the .NET 11 SDK.

## Run locally

From the repository root:

```powershell
dotnet run --project src\PaintsApp.Server\PaintsApp.Server.csproj
```

Open the localhost URL printed by ASP.NET Core. No cloud services are used. The database is created on first run at `src\PaintsApp.Server\App_Data\paints.db`.

## Import the Excel collection

Use **Import Excel** in the app and select `LlistatPintures.xlsx`. The workbook must include a `Colors` sheet with the columns `Nom`, `Referència`, `Marca`, `Tamany (ml)`, `Nom Alternatiu`, `Tipus`, and `Grup`. Rows with no paint name are skipped. Existing paints are updated by brand, paint name, and reference, so repeated names or references remain separate and importing the same workbook again does not duplicate its records. Other database paints are retained.
