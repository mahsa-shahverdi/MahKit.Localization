# MahKit.Localization

Lightweight localization helpers for ASP.NET Core (.NET 8), with a set of common, reusable messages in English and Persian.

## Features

- One-line setup for request localization.
- Supports English (`en-US`) and Persian (`fa-IR`) out of the box.
- Optionally read the supported cultures from configuration.
- Common messages (not found, already exists, required, ...) with format placeholders, translated to English and Persian.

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

`UseMahKitLocalization()` must be called before any middleware or endpoint that returns localized messages.

## Supported cultures

By default the supported cultures are `en-US` and `fa-IR`. The first one (`en-US`) is the default culture, used when the request does not specify a culture.

### Read cultures from configuration

```json
{
  "CultureSettings": {
    "SupportedCultures": [ "fa-IR", "en-US" ]
  }
}
```

```csharp
builder.Services.AddMahKitLocalization(
    builder.Configuration,
    "CultureSettings:SupportedCultures");
```

The first item is the default culture. If the section is missing or empty, the defaults (`en-US`, `fa-IR`) are used.

## Choosing the language of a request

The culture is resolved per request, in this order:

1. Query string: `?culture=fa-IR`
2. Cookie: `.AspNetCore.Culture`
3. `Accept-Language` header: `Accept-Language: fa-IR`

> Note: the value must match a supported culture. With `fa-IR` supported, sending `Accept-Language: fa` will **not** match and the default culture is used. Send `fa-IR`.

## Common messages

Messages contain placeholders, so the same text can be reused everywhere:

```csharp
// "Product with id '42' was not found."  /  «محصول با شناسه «42» یافت نشد.»
var message = string.Format(Messages.NotFoundById, Messages.Product, 42);

// "Name is required."
var required = string.Format(Messages.Required, "Name");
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
| `ValidationFailed` / `UnexpectedError` | Generic error messages |

See the package's `Messages` resource for the full list.

## Requirements

- .NET 8
- ASP.NET Core
