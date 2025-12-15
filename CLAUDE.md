# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Status

**This project is archived and no longer maintained.** IdentityServer4 reached end of life with .NET Core 3.1 (December 2022). Active development continues at [Duende Software](https://duendesoftware.com). There is also a known Open Redirect vulnerability (CVE-2024-39694) that will not be addressed.

## Build Commands

```powershell
# Full build (all packages) - runs tests and creates NuGet packages
./build.ps1

# Quick build (skip tests)
./build.ps1 quick

# Build individual package (from package directory, e.g., src/IdentityServer4/)
./build.ps1

# Run tests only for a specific package
dotnet test -c Release src/IdentityServer4/test/IdentityServer.UnitTests
dotnet test -c Release src/IdentityServer4/test/IdentityServer.IntegrationTests

# Run tests for IdentityModel, OAuth2Introspection and AccessTokenValidation
dotnet test -c Release src/IdentityModel/test
dotnet test -c Release src/OAuth2Introspection/test
dotnet test -c Release src/AccessTokenValidation/test
```

The build system uses [Bullseye](https://github.com/adamralph/bullseye) and [SimpleExec](https://github.com/adamralph/simple-exec). Each package has its own `build.ps1` that invokes `build/Program.cs` with targets: `build`, `test`, `pack`, `quick` (pack without tests), `default` (test + pack).

## Architecture Overview

IdentityServer4 is an OpenID Connect and OAuth 2.0 framework for ASP.NET Core, migrated to .NET 10. The codebase is organized as a mono-repo with eight NuGet packages:

### Package Structure

```
IdentityServer4.Storage              (net10.0) - Core models, interfaces, stores
    ↓
IdentityServer4                      (net10.0) - Main framework implementation
    ↓
IdentityServer4.EntityFramework.Storage (net10.0) - EF Core entities/contexts
    ↓
IdentityServer4.EntityFramework      (net10.0) - EF Core integration with DI
IdentityServer4.AspNetIdentity       (net10.0) - ASP.NET Identity integration

IdentityModel                        (net10.0) - OAuth 2.0 / OpenID Connect client library
    ↓
IdentityServer4.OAuth2Introspection  (net10.0) - Token introspection handler (RFC 7662)
    ↓
IdentityServer4.AccessTokenValidation (net10.0) - Combined JWT + reference token validation
```

### Core Components (src/IdentityServer4/src/)

**Endpoints** (`Endpoints/`): Protocol endpoints implementing `IEndpointHandler`
- `AuthorizeEndpoint`, `TokenEndpoint`, `UserInfoEndpoint`, `IntrospectionEndpoint`
- `DiscoveryEndpoint`, `DeviceAuthorizationEndpoint`, `EndSessionEndpoint`, `TokenRevocationEndpoint`

**Services** (`Services/`): Core business logic interfaces
- `ITokenService`, `IClaimsService`, `IRefreshTokenService` - Token handling
- `IProfileService` - User profile claims (main customization point)
- `IConsentService`, `IUserSession` - User interaction
- `IKeyMaterialService` - Signing credentials

**Validation** (`Validation/`): Request validators
- `IAuthorizeRequestValidator`, `ITokenRequestValidator` - Protocol validation
- `IResourceOwnerPasswordValidator` - Password grant (implement for custom auth)
- `IExtensionGrantValidator` - Custom grant types
- `ISecretValidator`, `ISecretParser` - Client authentication

**ResponseHandling** (`ResponseHandling/`): Response generators for each endpoint

**Hosting** (`Hosting/`): ASP.NET Core middleware pipeline
- `IdentityServerMiddleware` - Main middleware
- `EndpointRouter` - Routes requests to appropriate `IEndpointHandler`

**Configuration** (`Configuration/`): DI setup and options
- `IdentityServerOptions` - Main configuration
- Builder extensions in `DependencyInjection/BuilderExtensions/`

### Storage Layer (src/Storage/src/)

**Models** (`Models/`): Core domain models
- `Client`, `ApiResource`, `ApiScope`, `IdentityResource`
- `PersistedGrant`, `RefreshToken`, `AuthorizationCode`

**Stores** (`Stores/`): Data access interfaces
- `IClientStore`, `IResourceStore` - Configuration data
- `IPersistedGrantStore` - Operational data (tokens, codes, consent)
- `IDeviceFlowStore` - Device authorization

### Key Extension Points

1. **IProfileService** - Customize claims included in tokens
2. **IResourceOwnerPasswordValidator** - Implement password grant authentication
3. **IExtensionGrantValidator** - Add custom grant types
4. **ISecretValidator/ISecretParser** - Custom client authentication
5. **IPersistedGrantStore** - Custom token/grant storage
6. **IClientStore/IResourceStore** - Custom configuration storage

### Token Validation Packages (src/OAuth2Introspection/, src/AccessTokenValidation/)

**OAuth2Introspection** - ASP.NET Core authentication handler for token introspection (RFC 7662):
- Validates reference tokens by calling the IdentityServer introspection endpoint
- Supports caching of introspection responses
- Namespace: `IdentityModel.AspNetCore.OAuth2Introspection`

**AccessTokenValidation** - Combined authentication handler:
- Supports both JWT tokens (local validation) and reference tokens (introspection)
- Automatically selects validation strategy based on token format
- Configurable via `IdentityServerAuthenticationOptions`
- Namespace: `IdentityServer4.AccessTokenValidation`

### Test Structure

Tests use xUnit and FluentAssertions:
- `src/IdentityServer4/test/IdentityServer.UnitTests/` - Isolated unit tests with mocks (749 tests)
- `src/IdentityServer4/test/IdentityServer.IntegrationTests/` - Full pipeline tests using `TestServer` (292 tests)
- `src/IdentityModel/test/` - IdentityModel client library tests (296 tests)
- `src/OAuth2Introspection/test/` - Introspection handler tests (24 tests)
- `src/AccessTokenValidation/test/` - Access token validation tests (3 tests)

Run a single test:
```bash
dotnet test --filter "FullyQualifiedName~TokenEndpointTests"
```
