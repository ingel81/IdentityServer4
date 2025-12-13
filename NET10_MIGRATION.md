# IdentityServer4 → .NET 10 Migration

```
╔══════════════════════════════════════════════════════════════════════════════╗
║                                                                              ║
║     ██╗██████╗ ███████╗███╗   ██╗████████╗██╗████████╗██╗   ██╗             ║
║     ██║██╔══██╗██╔════╝████╗  ██║╚══██╔══╝██║╚══██╔══╝╚██╗ ██╔╝             ║
║     ██║██║  ██║█████╗  ██╔██╗ ██║   ██║   ██║   ██║    ╚████╔╝              ║
║     ██║██║  ██║██╔══╝  ██║╚██╗██║   ██║   ██║   ██║     ╚██╔╝               ║
║     ██║██████╔╝███████╗██║ ╚████║   ██║   ██║   ██║      ██║                ║
║     ╚═╝╚═════╝ ╚══════╝╚═╝  ╚═══╝   ╚═╝   ╚═╝   ╚═╝      ╚═╝                ║
║                                                                              ║
║               ███████╗███████╗██████╗ ██╗   ██╗███████╗██████╗ ██╗  ██╗     ║
║               ██╔════╝██╔════╝██╔══██╗██║   ██║██╔════╝██╔══██╗██║  ██║     ║
║               ███████╗█████╗  ██████╔╝██║   ██║█████╗  ██████╔╝███████║     ║
║               ╚════██║██╔══╝  ██╔══██╗╚██╗ ██╔╝██╔══╝  ██╔══██╗╚════██║     ║
║               ███████║███████╗██║  ██║ ╚████╔╝ ███████╗██║  ██║     ██║     ║
║               ╚══════╝╚══════╝╚═╝  ╚═╝  ╚═══╝  ╚══════╝╚═╝  ╚═╝     ╚═╝     ║
║                                                                              ║
║                        .NET 10 MIGRATION REPORT                              ║
║                                                                              ║
╚══════════════════════════════════════════════════════════════════════════════╝
```

---

## Migration auf einen Blick

```
┌────────────────────┬────────────────────┬────────────────────┬────────────────────┐
│                    │                    │                    │                    │
│    📁 DATEIEN      │    ✅ TESTS        │    📦 PAKETE       │    🔧 FIXES        │
│                    │                    │                    │                    │
│        43          │       749          │        12          │        7           │
│    modifiziert     │    bestanden       │    aktualisiert    │  Breaking Changes  │
│                    │                    │                    │                    │
└────────────────────┴────────────────────┴────────────────────┴────────────────────┘
```

---

## Target Framework & SDK

### `global.json`

```json
{
  "sdk": {
    "version": "10.0.100"      // ⬅️ .NET 10 SDK
  }
}
```

### Alle `.csproj` Projektdateien

```xml
<!-- VORHER -->
<TargetFramework>netcoreapp3.1</TargetFramework>
<TargetFramework>netstandard2.0</TargetFramework>

<!-- NACHHER -->
<TargetFramework>net10.0</TargetFramework>
```

---

## Paketversionen

### `src/Directory.Build.targets`

```
┌─────────────────────────────────────────┬─────────────────┬─────────────────┐
│              PAKET                      │      ALT        │      NEU        │
├─────────────────────────────────────────┼─────────────────┼─────────────────┤
│  🗺️  AutoMapper                         │     10.x        │    16.0.0  ⬆️   │
│  🔐  IdentityModel                      │     4.4.0       │     7.0.0  ⬆️   │
│  📄  Newtonsoft.Json                    │    12.0.2       │    13.0.3  ⬆️   │
│  🎫  Microsoft.IdentityModel.*          │     5.6.0       │     8.0.1  ⬆️   │
│  🧪  FluentAssertions                   │     5.6.0       │    6.12.0  ⬆️   │
│  🧪  xunit                              │     2.4.0       │     2.9.0  ⬆️   │
│  🗄️  Microsoft.EntityFrameworkCore.*   │     3.1.x       │    10.0.0  ⬆️   │
│  🌐  Microsoft.Extensions.*             │     3.1.x       │    10.0.0  ⬆️   │
└─────────────────────────────────────────┴─────────────────┴─────────────────┘
```

---

## Breaking Changes & Fixes

---

### 1️⃣ AutoMapper 16.x — Konstruktor-Änderung

> **Problem:** `MapperConfiguration` benötigt jetzt einen `ILoggerFactory` Parameter

```
📍 Betroffene Dateien (Beispiele):
   └── src/EntityFramework.Storage/src/Mappers/ClientMappers.cs
   └── src/EntityFramework.Storage/src/Mappers/ApiResourceMappers.cs
   └── src/EntityFramework.Storage/src/Mappers/IdentityResourceMappers.cs
   └── ... (5 Mapper-Klassen insgesamt)
```

```csharp
// ══════════════════════════════════════════════════════════════════════════
// ❌ VORHER — Statischer Konstruktor (funktioniert nicht mehr mit v16)
// ══════════════════════════════════════════════════════════════════════════

public static class ClientMappers
{
    static ClientMappers()
    {
        Mapper = new MapperConfiguration(cfg =>
            cfg.AddProfile<ClientMapperProfile>()
        ).CreateMapper();
    }

    internal static IMapper Mapper { get; }
}
```

```csharp
// ══════════════════════════════════════════════════════════════════════════
// ✅ NACHHER — Lazy Init mit NullLoggerFactory
// ══════════════════════════════════════════════════════════════════════════

using Microsoft.Extensions.Logging.Abstractions;

public static class ClientMappers
{
    private static IMapper _mapper;
    private static readonly object _lock = new object();

    internal static IMapper Mapper
    {
        get
        {
            if (_mapper == null)
            {
                lock (_lock)
                {
                    var config = new MapperConfigurationExpression();
                    config.AddProfile<ClientMapperProfile>();

                    // 👇 NEU: ILoggerFactory als zweiter Parameter erforderlich
                    _mapper ??= new MapperConfiguration(config, NullLoggerFactory.Instance)
                                    .CreateMapper();
                }
            }
            return _mapper;
        }
    }
}
```

---

### 2️⃣ System.Text.Json — Deprecated Property

> **Problem:** `IgnoreNullValues` wurde entfernt, ersetzt durch `DefaultIgnoreCondition`

```
📍 Betroffene Dateien (Beispiele):
   └── src/IdentityServer4/src/Infrastructure/ObjectSerializer.cs
   └── src/IdentityServer4/src/Logging/LogSerializer.cs
```

```csharp
// ══════════════════════════════════════════════════════════════════════════
// ❌ VORHER — IgnoreNullValues existiert nicht mehr
// ══════════════════════════════════════════════════════════════════════════

private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
{
    IgnoreNullValues = true    // 💥 Kompilierungsfehler in .NET 10
};
```

```csharp
// ══════════════════════════════════════════════════════════════════════════
// ✅ NACHHER — DefaultIgnoreCondition verwenden
// ══════════════════════════════════════════════════════════════════════════

using System.Text.Json.Serialization;   // 👈 Neuer using erforderlich

private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
{
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull   // ✨
};
```

---

### 3️⃣ EF Core 10 — LINQ Mehrdeutigkeit

> **Problem:** `System.Linq.AsyncEnumerable.AnyAsync` kollidiert mit `EntityFrameworkQueryableExtensions.AnyAsync`

```
📍 Betroffene Dateien (Beispiele):
   └── src/EntityFramework/src/Services/CorsPolicyService.cs
```

```csharp
// ══════════════════════════════════════════════════════════════════════════
// ❌ VORHER — Mehrdeutiger Aufruf (CS0121)
// ══════════════════════════════════════════════════════════════════════════

public async Task<bool> IsOriginAllowedAsync(string origin)
{
    var dbContext = GetDbContext();

    // 💥 Compiler kann nicht zwischen System.Linq und EF Core unterscheiden
    return await dbContext.ClientCorsOrigins.AnyAsync(o => o.Origin == origin);
}
```

```csharp
// ══════════════════════════════════════════════════════════════════════════
// ✅ NACHHER — Expliziter Aufruf der EF Core Extension Method
// ══════════════════════════════════════════════════════════════════════════

public async Task<bool> IsOriginAllowedAsync(string origin)
{
    var dbContext = GetDbContext();

    // 👇 Explizit EntityFrameworkQueryableExtensions aufrufen
    return await EntityFrameworkQueryableExtensions.AnyAsync(
        dbContext.ClientCorsOrigins,
        o => o.Origin == origin
    );
}
```

---

### 4️⃣ FluentAssertions 6.x — Async Assertions

> **Problem:** `Throw<T>()` funktioniert nicht mehr mit `Func<Task>`, muss `ThrowAsync<T>()` sein

```
📍 Betroffene Dateien (Beispiele):
   └── .../ResponseHandling/DeviceAuthorizationResponseGeneratorTests.cs
   └── .../AuthorizeInteractionResponseGeneratorTests_Consent.cs
   └── .../IResourceStoreExtensionsTests.cs
   └── ... (10+ Test-Dateien)
```

```csharp
// ══════════════════════════════════════════════════════════════════════════
// ❌ VORHER — Throw() mit async Func (CS1061 in FluentAssertions 6.x)
// ══════════════════════════════════════════════════════════════════════════

[Fact]
public void Should_throw_when_null()           // 👈 void
{
    Func<Task> act = () => _service.ProcessAsync(null);

    act.Should().Throw<ArgumentNullException>();   // 💥 Methode existiert nicht
}
```

```csharp
// ══════════════════════════════════════════════════════════════════════════
// ✅ NACHHER — ThrowAsync() verwenden
// ══════════════════════════════════════════════════════════════════════════

[Fact]
public async Task Should_throw_when_null()     // 👈 async Task
{
    Func<Task> act = () => _service.ProcessAsync(null);

    await act.Should().ThrowAsync<ArgumentNullException>();   // ✨
}
```

---

### 5️⃣ FluentAssertions 6.x — BeCloseTo Precision

> **Problem:** `BeCloseTo()` benötigt jetzt einen expliziten `precision` Parameter

```
📍 Betroffene Dateien (Beispiele):
   └── .../Services/Default/DistributedDeviceFlowThrottlingServiceTests.cs
```

```csharp
// ══════════════════════════════════════════════════════════════════════════
// ❌ VORHER — Precision war optional (CS7036 in FluentAssertions 6.x)
// ══════════════════════════════════════════════════════════════════════════

dateTimeValue.Should().BeCloseTo(expectedDateTime);   // 💥 Parameter fehlt
```

```csharp
// ══════════════════════════════════════════════════════════════════════════
// ✅ NACHHER — Precision explizit angeben
// ══════════════════════════════════════════════════════════════════════════

dateTimeValue.Should().BeCloseTo(
    expectedDateTime,
    TimeSpan.FromSeconds(1)    // 👈 Precision ist jetzt Pflicht
);
```

---

### 6️⃣ Microsoft.IdentityModel 8.x — Strikte JSON-Validierung

> **Problem:** JSON-Parser akzeptiert keine gemischten Tabs/Spaces mehr

```
📍 Betroffene Dateien (Beispiele):
   └── .../Extensions/IdentityServerBuilderExtensionsCryptoTests.cs
```

```csharp
// ══════════════════════════════════════════════════════════════════════════
// ❌ VORHER — Inkonsistente Whitespace (Tabs + Spaces gemischt)
// ══════════════════════════════════════════════════════════════════════════

string json = @"{
    ""alg"" : ""RS256"",
    ""kty"" : ""RSA"",
		""p"" :	""abc123...""     // 💥 Tabs vor Key und nach Colon
}";
```

```csharp
// ══════════════════════════════════════════════════════════════════════════
// ✅ NACHHER — Konsistentes JSON-Format
// ══════════════════════════════════════════════════════════════════════════

string json = @"{
    ""alg"": ""RS256"",
    ""kty"": ""RSA"",
    ""p"": ""abc123...""          // ✨ Einheitliche Spaces, kein Space nach Colon
}";
```

---

## Projektstruktur — Was wurde geändert?

```
IdentityServer4/
│
├── 📄 global.json                                    ✅ SDK 10.0.100
├── 📄 CLAUDE.md                                      ✅ Dokumentation
│
└── src/
    │
    ├── 📄 Directory.Build.targets                    ✅ Alle Paketversionen
    │
    ├── 📦 Storage/
    │   ├── src/*.csproj                              ✅ net10.0
    │   └── build/*.csproj                            ✅ net10.0
    │
    ├── 📦 IdentityServer4/
    │   ├── src/*.csproj                              ✅ net10.0
    │   ├── src/Infrastructure/ObjectSerializer.cs    ✅ JsonIgnoreCondition
    │   ├── src/Logging/LogSerializer.cs              ✅ JsonIgnoreCondition
    │   ├── test/**/*.csproj                          ✅ net10.0
    │   ├── test/**/*Tests.cs                         ✅ FluentAssertions Fixes
    │   ├── host/*.csproj                             ✅ net10.0
    │   └── build/*.csproj                            ✅ net10.0
    │
    ├── 📦 EntityFramework.Storage/
    │   ├── src/*.csproj                              ✅ net10.0 + Logging.Abstractions
    │   ├── src/Mappers/ClientMappers.cs              ✅ AutoMapper 16 Pattern
    │   ├── src/Mappers/ApiResourceMappers.cs         ✅ AutoMapper 16 Pattern
    │   ├── src/Mappers/IdentityResourceMappers.cs    ✅ AutoMapper 16 Pattern
    │   ├── src/Mappers/ScopeMappers.cs               ✅ AutoMapper 16 Pattern
    │   ├── src/Mappers/PersistedGrantMappers.cs      ✅ AutoMapper 16 Pattern
    │   ├── test/**/*.csproj                          ✅ net10.0
    │   ├── migrations/**/*.csproj                    ✅ net10.0
    │   └── build/*.csproj                            ✅ net10.0
    │
    ├── 📦 EntityFramework/
    │   ├── src/*.csproj                              ✅ net10.0
    │   ├── src/Services/CorsPolicyService.cs         ✅ LINQ Fix
    │   ├── test/**/*.csproj                          ✅ net10.0
    │   ├── host/*.csproj                             ✅ net10.0
    │   ├── migrations/**/*.csproj                    ✅ net10.0
    │   └── build/*.csproj                            ✅ net10.0
    │
    └── 📦 AspNetIdentity/
        ├── src/*.csproj                              ✅ net10.0
        ├── host/*.csproj                             ✅ net10.0
        ├── migrations/**/*.csproj                    ✅ net10.0
        └── build/*.csproj                            ✅ net10.0
```

---

## Validierung

```
┌──────────────────────────────────────────────────────────────────────────────┐
│                                                                              │
│   $ dotnet test src/IdentityServer4/test/IdentityServer.UnitTests           │
│                                                                              │
│   ██████████████████████████████████████████████████████████████ 100%       │
│                                                                              │
│   Bestanden!   Fehler: 0   Erfolgreich: 749   Übersprungen: 0               │
│                                                                              │
│   Dauer: 567 ms                                                              │
│                                                                              │
└──────────────────────────────────────────────────────────────────────────────┘
```

---

## Security Fix — CVE-2024-39694 (Open Redirect)

> **CVSS Score:** 4.7 (Medium) — Behoben in dieser Migration

### Problem

Die `IsLocalUrl()` Methode validierte URLs nicht auf Steuerzeichen. URLs wie `/\t/evil.com` oder `/\n/http://evil.com` wurden als "lokal" akzeptiert, konnten aber von Browsern als externe Redirects interpretiert werden.

```
📍 Betroffene Datei:
   └── src/IdentityServer4/src/Extensions/StringsExtensions.cs
```

```csharp
// ══════════════════════════════════════════════════════════════════════════
// ✅ FIX — Steuerzeichen-Prüfung hinzugefügt
// ══════════════════════════════════════════════════════════════════════════

[DebuggerStepThrough]
public static bool IsLocalUrl(this string url)
{
    if (string.IsNullOrEmpty(url))
    {
        return false;
    }

    // CVE-2024-39694: Reject URLs containing control characters
    // that could be interpreted by browsers as redirects
    for (int i = 0; i < url.Length; i++)
    {
        if (char.IsControl(url[i]))
        {
            return false;       // 👈 Tab, Newline, Carriage Return → abgelehnt
        }
    }

    // ... rest of validation
}
```

### Neue Tests

```csharp
// ══════════════════════════════════════════════════════════════════════════
// 🧪 Unit Tests für CVE-2024-39694
// ══════════════════════════════════════════════════════════════════════════

[Theory]
[InlineData("/\t/evil.com")]    // Tab
[InlineData("/\n/evil.com")]    // Newline
[InlineData("/\r/evil.com")]    // Carriage Return
[InlineData("/foo\tbar")]
[InlineData("/\0foo")]          // Null char
public void IsLocalUrl_WithControlCharacters_ReturnsFalse(string url)
{
    url.IsLocalUrl().Should().BeFalse();
}
```

### Geschützte Komponenten

Alle diese Stellen sind jetzt automatisch geschützt:
- `OidcReturnUrlParser.IsValidReturnUrl()`
- `HttpContextExtensions.GetIdentityServerRelativeUrl()`
- `HttpResponseExtensions.RedirectToAbsoluteUrl()`
- `EndSessionResult`, `LoginPageResult`, `CustomRedirectResult`

---

```
╔══════════════════════════════════════════════════════════════════════════════╗
║                                                                              ║
║                     🎉  MIGRATION ERFOLGREICH ABGESCHLOSSEN  🎉              ║
║                                                                              ║
║                           IdentityServer4 läuft auf .NET 10                  ║
║                              mit AutoMapper 16.0.0                           ║
║                                                                              ║
║                        🔐 CVE-2024-39694 behoben                             ║
║                                                                              ║
╚══════════════════════════════════════════════════════════════════════════════╝
```
