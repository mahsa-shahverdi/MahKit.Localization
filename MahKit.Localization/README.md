# MahKit.Localization

Lightweight localization helpers for ASP.NET Core (.NET 10), with a set of common, reusable messages in English and Persian.

## Features

- One-line setup for request localization.
- Supports English (`en-US`) and Persian (`fa-IR`) out of the box.
- Optionally configure supported cultures through application configuration.
- Allows consumers to use their own localization resources.
- Common messages (not found, already exists, required, etc.) with format placeholders, translated into English and Persian.

## Installation

```bash
dotnet add package MahKit.Localization
```

## Quick start

```csharp
using MahKit.Localization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMahKitLocalization();

var app = builder.Build();

app.UseMahKitLocalization();

app.MapGet("/login", () => Messages.Unauthorized);

app.Run();
```

Call `UseMahKitLocalization()` before middleware or endpoints that depend on the current request culture.

## Supported cultures

By default, the supported cultures are `en-US` and `fa-IR`.

The first culture (`en-US`) is used as the default culture when a request does not specify a supported culture.

### Read cultures from configuration

You can optionally provide the supported cultures through application configuration.

**appsettings.json**

```json
{
  "CultureSettings": {
    "SupportedCultures": [ "fa-IR", "en-US" ]
  }
}
```

**Program.cs**

```csharp
builder.Services.AddMahKitLocalization(
    builder.Configuration,
    "CultureSettings:SupportedCultures");
```

The first culture in the configured list is used as the default culture.

The configuration section must contain at least one valid culture. If it is missing, empty, or contains an empty or invalid culture name, an `ArgumentException` is thrown.

## Choosing the language of a request

The request culture is resolved using the following providers, in order:

1. Query string: `?culture=fa-IR`
2. Cookie: `.AspNetCore.Culture`
3. `Accept-Language` request header.

For example:

```http
Accept-Language: fa-IR
```

The requested culture must match one of the configured supported cultures.

## Common messages

The package provides reusable messages with format placeholders, allowing the same message templates to be used throughout an application.

```csharp
// "Product with id '10' was not found."
var message = string.Format(
    Messages.NotFoundById,
    Messages.Product,
    10);

// "Name is required."
var required = string.Format(
    Messages.Required,
    "Name");
```

| Key | English |
|---|---|
| `NotFound` | `{0} was not found.` |
| `NotFoundById` | `{0} with id '{1}' was not found.` |
| `AlreadyExists` | `{0} already exists.` |
| `Required` | `{0} is required.` |
| `Invalid` | `{0} is invalid.` |
| `MinLength` / `MaxLength` | `{0} must be at least / must not exceed {1} characters.` |
| `Unauthorized` / `Forbidden` | Generic authentication / permission messages |

See the package's `Messages` resource for the complete list of available messages.

## Custom localization resources

You can define your own `.resx` files in your application and access their generated strongly typed resource classes directly.

For example:

```text
SharedResources/
    SharedResource.resx
    SharedResource.de-DE.resx
    SharedResource.fr-FR.resx
```

The resource class must belong to your application assembly, and the resource files must follow ASP.NET Core resource naming and placement conventions.

## Requirements

- .NET 10
- ASP.NET Core