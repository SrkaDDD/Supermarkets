# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Build & Run Commands

```bash
# Build entire solution
dotnet build SUPERMARKETS.Api.sln

# Run the API
dotnet run --project SUPERMARKETS.Api.csproj

# EF Core migrations (run from solution root or specify project)
dotnet ef migrations add <MigrationName> --project ../SUPERMARKETS.Infrastructure --startup-project .
dotnet ef database update --project ../SUPERMARKETS.Infrastructure --startup-project .
```

No test project currently exists in this solution.

## Solution Architecture

Three-layer architecture with three projects:

- **SUPERMARKETS.Api** — ASP.NET Core 9.0 Web API. Controllers, background services, static files (seller logos in `wwwroot/sellers/`). Output caching on product list (15 min). Registers services in `Program.cs`.
- **SUPERMARKETS.Core** — Business logic. `IJwtService`/`JwtService` for JWT generation, DTOs, helpers. No EF dependency.
- **SUPERMARKETS.Infrastructure** — EF Core 9 with SQL Server. `SupermarketsContext` with ~65 entity models. Repositories and infrastructure services.

## Authentication

Two user types coexist throughout the codebase:

1. **Regular users** — `Account` entity (int `Id`). BCrypt password hashing. JWT issued with int account ID.
2. **Google users** — `AspNetUser` entity (string `Id`). Google ID token validated via `Google.Apis.Auth`. JWT issued with string account ID and additional claim `auth_provider: "google"`.

All authenticated controllers must handle both types. Pattern used in controllers:

```csharp
var accountIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
bool isGoogle = User.FindFirst("auth_provider")?.Value == "google";
```

JWT config lives in `appsettings.json` under `Jwt:Key`, `Jwt:Issuer`, `Jwt:Audience`, `Jwt:ExpiryDays` (default 90 days).

## Key Domain Concepts

**Products**: Each product has multiple seller prices (`ProductSellerPriceHistory`). Prices have validity windows (`StartPriceValidity`/`EndPriceValidity`). `Product.LowestDiscountPercent` is recalculated hourly by `DiscountUpdateService`.

**Receipt scanning**: `ReceiptController` parses HTML receipt files (HtmlAgilityPack), matches line items to products via `ReceiptItemMappings` and `ProductName` variants, stores price history, and queues unmatched items in `UnmatchedReceiptItems`.

**Shopping optimization** (`ShoppingController.Optimize`): Returns 3 strategies — cheapest per product (most stores), minimum stores (within 15% of cheapest), single best store. Uses Haversine formula for store proximity filtering.

**Family groups**: `FamilyGroup` → `FamilyMember` (owner/member roles). Max 10 members. Shared cart (`SharedCartItem`) with per-user item ownership. Only owners can clear all / kick members.

**Fridge & recipes**: `UserFridge` items per user. Recipe generation calls Anthropic Claude API (model from appsettings `Anthropic:Model`) and stores results in `FridgeRecipe`.

## Configuration (appsettings.json)

- `ConnectionStrings:DefaultConnection` — SQL Server SQLEXPRESS
- `Anthropic:ApiKey` and `Anthropic:Model` — Claude API for recipe generation
- `Jwt:*` — JWT signing and validation
- `Authentication:Google:*` — Google OAuth web + Android client IDs

## Controllers Overview

| Controller | Route | Auth | Responsibility |
|---|---|---|---|
| `AuthController` | `/api/auth` | None | Login, register, Google OAuth |
| `ProductController` | `/api/product` | None | Browse, search, images, discounts |
| `FridgeController` | `/api/fridge` | Required | Personal pantry, AI recipes |
| `ReceiptController` | `/api/receipt` | None | Parse & confirm HTML receipts |
| `ShoppingController` | `/api/shopping` | None | Sellers, locations, optimization, alternatives |
| `FamilyController` | `/api/family` | Required | Family group CRUD |
| `SharedCartController` | `/api/family/cart` | Required | Shared cart with family |
