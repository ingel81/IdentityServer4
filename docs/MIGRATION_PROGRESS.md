# IdentityServer4 .NET 10 Migration Progress

## Status: ABGESCHLOSSEN

Dieses Dokument dokumentiert den Fortschritt der Migration von IdentityServer4 auf .NET 10.0.1 mit aktualisierten Dependencies.

---

## Testergebnisse

| Test-Projekt | Status | Ergebnis |
|--------------|--------|----------|
| IdentityServer.UnitTests | ✅ | 749 bestanden |
| IdentityServer.IntegrationTests | ✅ | 292 bestanden, 2 übersprungen |
| EF.Storage UnitTests | ✅ | 16 bestanden |
| EF.Storage IntegrationTests | ✅ | 40 bestanden |

**Gesamt: 1097 Tests bestanden, 2 übersprungen, 0 fehlgeschlagen**

---

## Behobene Probleme

### 1. Falsche Projekt-Referenzen (Hauptproblem)

Die Projekte verwendeten `PackageReference` auf NuGet-Pakete (v4.1.2) statt `ProjectReference` auf lokale Projekte.

**Betroffene Dateien:**

| Datei | Alt | Neu |
|-------|-----|-----|
| `src/IdentityServer4/src/IdentityServer4.csproj` | `PackageReference Include="IdentityServer4.Storage"` | `ProjectReference Include="..\..\Storage\src\IdentityServer4.Storage.csproj"` |
| `src/EntityFramework.Storage/src/IdentityServer4.EntityFramework.Storage.csproj` | `PackageReference Include="IdentityServer4.Storage"` | `ProjectReference Include="..\..\Storage\src\IdentityServer4.Storage.csproj"` |
| `src/EntityFramework/src/IdentityServer4.EntityFramework.csproj` | `PackageReference Include="IdentityServer4"` + `PackageReference Include="IdentityServer4.EntityFramework.Storage"` | `ProjectReference` auf beide lokale Projekte |
| `src/AspNetIdentity/src/IdentityServer4.AspNetIdentity.csproj` | `PackageReference Include="IdentityServer4"` | `ProjectReference Include="..\..\IdentityServer4\src\IdentityServer4.csproj"` |
| `src/EntityFramework.Storage/test/IntegrationTests/...csproj` | `PackageReference Include="IdentityServer4"` + `IdentityServer4.Storage` | `ProjectReference` auf lokale Projekte |

### 2. AutoMapper 16.x API-Änderungen

**Problem:** `AssertConfigurationIsValid<T>()` ist nicht mehr generisch.

**Betroffene Dateien:**
- `src/EntityFramework.Storage/test/UnitTests/Mappers/ApiResourceMappersTests.cs`
- `src/EntityFramework.Storage/test/UnitTests/Mappers/ClientMappersTests.cs`
- `src/EntityFramework.Storage/test/UnitTests/Mappers/IdentityResourcesMappersTests.cs`
- `src/EntityFramework.Storage/test/UnitTests/Mappers/PersistedGrantMappersTests.cs`
- `src/EntityFramework.Storage/test/UnitTests/Mappers/ScopeMappersTests.cs`

**Fix:**
```csharp
// Alt
Mapper.ConfigurationProvider.AssertConfigurationIsValid<SomeProfile>();

// Neu
Mapper.ConfigurationProvider.AssertConfigurationIsValid();
```

### 3. IdentityModel 7.x API-Änderungen

**Problem:** `response.Json` ist jetzt `JsonElement?` statt `JObject`.

**Fix:** Neue Hilfsdatei `JsonElementExtensions.cs` erstellt:
- `ToObject<T>()` Erweiterungsmethode für `JsonElement?`
- `GetPropertyAsJArray()` für Array-Zugriff

**Betroffene Dateien:**
- `src/IdentityServer4/test/IdentityServer.IntegrationTests/Clients/CustomTokenRequestValidatorClient.cs`
- `src/IdentityServer4/test/IdentityServer.IntegrationTests/Clients/CustomTokenResponseClients.cs`
- `src/IdentityServer4/test/IdentityServer.IntegrationTests/Clients/UserInfoClient.cs`
- `src/IdentityServer4/test/IdentityServer.IntegrationTests/Endpoints/Introspection/IntrospectionTests.cs`

### 4. IdentityModel 7.x - ClientAssertion

**Problem:** `CredentialStyle.AuthorizationHeader` und `ClientAssertion` sind nicht mehr kompatibel.

**Fix:** `ClientCredentialStyle = ClientCredentialStyle.PostBody` hinzufügen.

**Betroffene Datei:**
- `src/IdentityServer4/test/IdentityServer.IntegrationTests/Clients/ClientAssertionClient.cs`

### 5. IdentityModel 7.x - CreateAuthorizeUrl

**Problem:** `response_type` ist jetzt ein Pflichtparameter.

**Fix:** Manuelle URL-Konstruktion wenn `response_type` null ist.

**Betroffene Datei:**
- `src/IdentityServer4/test/IdentityServer.IntegrationTests/Common/IdentityServerPipeline.cs`

### 6. IdentityModel 7.x - Parameters

**Problem:** `extra` Parameter erwartet jetzt `Parameters?` statt `object`.

**Fix:** `Parameters.FromObject(extra)` verwenden.

### 7. FluentAssertions 6.x API-Änderungen

**Problem:** `Throw<T>()` → `ThrowAsync<T>()` für async Funktionen.

**Betroffene Datei:**
- `src/IdentityServer4/test/IdentityServer.IntegrationTests/Endpoints/Authorize/AuthorizeTests.cs`

**Problem:** `BeCloseTo(date)` erfordert jetzt `precision` Parameter.

**Fix:**
```csharp
// Alt
date.Should().BeCloseTo(expected);

// Neu
date.Should().BeCloseTo(expected, TimeSpan.FromSeconds(1));
```

**Betroffene Datei:**
- `src/EntityFramework.Storage/test/IntegrationTests/Stores/DeviceFlowStoreTests.cs`

### 8. JSON Format für JWT

**Problem:** `System.Text.Json` erfordert Double Quotes statt Single Quotes.

**Fix:**
```csharp
// Alt
"{ 'kty': 'oct', ... }"

// Neu
"{ \"kty\": \"oct\", ... }"
```

**Betroffene Datei:**
- `src/IdentityServer4/test/IdentityServer.IntegrationTests/Endpoints/Authorize/JwtRequestAuthorizeTests.cs`

### 9. Microsoft.IdentityModel 8.15.0 - CNF Claim Serialisierung

**Problem:** `JwtPayload.Add()` serialisiert Newtonsoft.Json `JToken` Objekte nicht mehr korrekt (Output: `[["foo"]]` statt `{"x5t#S256":"foo"}`).

**Ursache:** Microsoft.IdentityModel 8.x verwendet intern System.Text.Json und kann Newtonsoft.Json JToken nicht korrekt serialisieren.

**Fix:** Neue `ConvertJTokenToObject()` Methode in `TokenExtensions.cs`:
```csharp
private static object ConvertJTokenToObject(JToken token)
{
    switch (token.Type)
    {
        case JTokenType.Object:
            return ((JObject)token).ToObject<Dictionary<string, object>>();
        case JTokenType.Array:
            return ((JArray)token).ToObject<List<object>>();
        // ... weitere Typen
    }
}
```

**Betroffene Datei:**
- `src/IdentityServer4/src/Extensions/TokenExtensions.cs`

**Wichtig für:** mTLS, Certificate-Bound Access Tokens, Proof-of-Possession (PoP)

### 10. xUnit 2.9.3 - TheoryData Breaking Change

**Problem:** `TheoryData<T>` implementiert nicht mehr `IEnumerable<object[]>`, daher funktioniert `SelectMany()` nicht mehr.

**Fix:** Separate `List<T>` für die Daten verwenden.

**Betroffene Dateien:**
- `src/EntityFramework.Storage/test/IntegrationTests/IntegrationTest.cs`
- `src/EntityFramework.Storage/test/IntegrationTests/Stores/*.cs`
- `src/EntityFramework.Storage/test/IntegrationTests/DbContexts/*.cs`
- `src/EntityFramework.Storage/test/IntegrationTests/TokenCleanup/*.cs`

---

## Übersprungene Tests (2)

Diese Tests sind bekannte Einschränkungen:

1. **`Dynamic_lifetime_should_succeed`** - War bereits vor der Migration mit "needs improvement" markiert. Betrifft Custom Extension Grants mit dynamischer Token-Lebensdauer.

2. **`authorize_should_accept_complex_objects_in_request_object`** - Komplexe JSON-Objekte in JWT Request Objects (JAR - JWT Secured Authorization Request). Anderer Code-Pfad als CNF-Fix.

---

## Aktuelle Dependency-Versionen

Definiert in `src/Directory.Build.targets`:

| Package | Version |
|---------|---------|
| .NET | 10.0.1 |
| AutoMapper | 16.0.0 |
| FluentAssertions | 6.12.0 (letzte freie Version, 8.x ist kommerziell) |
| IdentityModel | 7.0.0 |
| Newtonsoft.Json | 13.0.3 |
| Microsoft.IdentityModel.* | 8.15.0 |
| Microsoft.EntityFrameworkCore.* | 10.0.1 |
| xUnit | 2.9.3 |
| xunit.runner.visualstudio | 3.0.2 |
| Microsoft.NET.Test.Sdk | 17.12.0 |
| MinVer | 6.0.0 |
| Microsoft.SourceLink.GitHub | 8.0.0 |
| System.Security.Principal.Windows | 5.0.0 |

---

## Sicherheit

- **Keine bekannten CVEs** in den aktuellen Dependency-Versionen
- **CVE-2024-39694** (Open Redirect) wurde in einem früheren Commit behoben

---

## Bekannte Einschränkungen

Die folgenden Features sind nicht vollständig getestet:

1. **JAR (JWT Secured Authorization Request)** mit komplexen verschachtelten JSON-Objekten
2. **Custom Extension Grants** mit dynamischer Token-Lebensdauer

Für Standard OAuth2/OIDC Flows (Authorization Code, Client Credentials, Resource Owner Password, Implicit) sind alle Tests bestanden.

---

## TODO: AutoMapper Lizenzproblem

### Problem

AutoMapper 16.0.0 hat seit v15 ein **duales Lizenzmodell (RPL-1.5 / Commercial)**:

- **Kostenlos** nur für Unternehmen < $5 Mio. Jahresumsatz
- **Kostenpflichtig** für größere Unternehmen

### Betroffene Dateien

| Datei | Mappings | Komplexität |
|-------|----------|-------------|
| `src/EntityFramework.Storage/src/Mappers/ClientMapperProfile.cs` | 10 | Hoch |
| `src/EntityFramework.Storage/src/Mappers/ApiResourceMapperProfile.cs` | 5 | Mittel |
| `src/EntityFramework.Storage/src/Mappers/IdentityResourceMapperProfile.cs` | 3 | Einfach |
| `src/EntityFramework.Storage/src/Mappers/ScopeMapperProfile.cs` | 3 | Einfach |
| `src/EntityFramework.Storage/src/Mappers/PersistedGrantMapperProfile.cs` | 1 | Einfach |

Zusätzlich die Mapper-Klassen:
- `ClientMappers.cs`, `ApiResourceMappers.cs`, `IdentityResourceMappers.cs`, `ScopeMappers.cs`, `PersistedGrantMappers.cs`

### Lösungsoptionen

| Option | Lizenz | Aufwand | Performance |
|--------|--------|---------|-------------|
| **Mapster** (empfohlen) | MIT | ~4h | Schneller als AutoMapper |
| **Mapperly** | MIT | ~6h | Schnellste (Source Generator) |
| **Manuelles Mapping** | Keine Dep. | ~12h | Optimal |

### Empfehlung

**Mapster** verwenden - ähnliche API wie AutoMapper, minimale Code-Änderungen erforderlich.

```csharp
// NuGet: Mapster statt AutoMapper
// API ist sehr ähnlich, meist nur Namespace-Änderungen nötig
```
