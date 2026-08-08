# Garage Discovery, Call-to-Book & Slot Management App

This covers **Phases 1-2** of the build: architecture, auth, 4-slot system,
call-first booking, concurrency-safe auto-assignment, navigation handoff,
arrival, engage/free, reviews/ranking, real-time availability, garage owner
dashboard & onboarding, and admin dashboard. It's a real, integrated
codebase - the Angular services call the exact API contracts the ASP.NET
controllers implement.

**The frontend has been `npm install`ed and built (`ng build`) in this
sandbox - it compiles clean with zero TypeScript/template errors.** The
backend could not be `dotnet restore`d here (see "Why nothing was executed
here" below) so treat it as carefully-written but not build-verified.

## What's implemented end-to-end right now

- **Auth**: register/login/JWT, role-based (`Customer`, `GarageOwner`,
  `Admin`), with working Angular login/register screens and route guards
- **4-slot system**: `GarageSlots` table, exactly 4 rows seeded automatically
  when an owner registers a garage, DB CHECK constraint on `SlotNumber`
  (1-4), never exposed to customers
- **Call-first rule**: `POST /api/garages/{id}/call` records proof; `POST
  /api/bookings` rejects booking if no live call exists - enforced server-side
- **Automatic, concurrency-safe slot assignment**: transaction + EF Core
  row-version optimistic concurrency + retry loop, backed by a unique filtered
  index so two simultaneous `BOOK` clicks can never win the same slot
- **Automatic navigation**: fires immediately after a successful booking,
  opening real Google Maps directions (honest fallback - see
  `NavigationService`)
- **Track -> Arrived -> owner-confirmed Engaged -> Completed** lifecycle, with
  server-side geofence re-verification on arrival
- **Reviews**: one per completed booking, updates garage average rating
- **Ranking**: weighted, normalized score (50% completed services / 20%
  rating / 20% distance / 10% availability), top-20 cutoff
- **Real-time availability**: SignalR hub + Angular client; garage cards and
  the owner dashboard update live without a refresh
- **Customer UI state machine**: CALL -> (CALL + BOOK) -> TRACK -> FULL,
  matching spec section 36 exactly, with backend re-validating every transition
- **Garage owner dashboard**: onboarding form (creates the garage + seeds its
  4 slots), live slot cards (FREE/RESERVED/ENGAGED), Confirm Arrival and
  Service Completed actions
- **Admin dashboard**: platform stats, garage approval queue, enable/disable
  garages and users, recent bookings feed - matching spec section 39

## What's intentionally not built yet (next phases)

EF Core migration output (run `dotnet ef migrations add InitialCreate`
locally), rate limiting wiring, DTO/FluentValidation rules, Material/Bootstrap
styling pass (current UI is plain CSS, functional not polished), automated
tests, and deployment configs (Docker/CI). Say the word and I'll build the
next phase the same way - fully wired, not stubs.

## Why nothing on the backend was executed here

This sandbox can reach npm registries but not **nuget.org**, so the ASP.NET
Core backend can't be `dotnet restore`d/run in this environment - you'll do
that locally or in your CI.

## Run it locally

### Backend
```bash
cd backend/GarageApp.Api
# 1. Point ConnectionStrings:DefaultConnection at your SQL Server instance
#    (defaults to Windows Authentication against a local SQLEXPRESS instance -
#    change Server= if yours is different, or swap Trusted_Connection=True for
#    User Id=...;Password=... if you're using SQL authentication instead)
# 2. Replace Jwt:Key in appsettings.json with a real secret
dotnet restore
dotnet tool install --global dotnet-ef   # first time only
dotnet ef migrations add InitialCreate
dotnet ef database update
dotnet run
```
API will be at `https://localhost:5001`, Swagger at `/swagger`.

### Frontend
```bash
cd frontend
npm install
npm start
```
App will be at `http://localhost:4200`. Update `src/environments/environment.ts`
if your API runs on a different port.

## Trying the full flow

1. Register as a `GarageOwner` -> you'll land on `/owner` -> fill in the
   onboarding form (needs lat/lng - use your browser's location or any test
   coordinates) -> garage is created with 4 FREE slots but `IsApproved = false`.
2. Admins can't self-register from the UI (by design). Create one directly
   via Swagger's `/api/auth/register` with `"role": "Admin"` for testing,
   then log in at `/admin` and approve the pending garage.
3. Register/log in as a `Customer` -> you'll see the garage on the home page
   once approved -> CALL -> BOOK -> automatic navigation -> track -> arrive ->
   (switch to the owner account) Confirm Arrival -> Service Completed ->
   (back to customer) leave a review.

## Phase 3 additions

- **Database schema without needing the .NET SDK**: `backend/database/01_schema.sql`
  mirrors `AppDbContext` exactly (all tables, constraints, filtered unique
  indexes) - run it directly against SQL Server as a `dotnet ef migrations`
  alternative. `02_seed.sql` adds a demo admin/owner/customer and one
  approved garage (replace the placeholder password hash first - see the
  comment in that file).
- **Security hardening (spec section 40)**: a global exception-handling
  middleware that returns a uniform JSON error instead of leaking stack
  traces, IP-based rate limiting (`AspNetCoreRateLimit`, tighter limits on
  `/auth/login`, `/auth/register`, `/bookings`), and FluentValidation
  validators for every mutating request DTO (registration, login, garage
  creation, booking creation, arrival confirmation, reviews).
- **Real Angular Material integration**, not just a listed dependency: theming
  via `styles.scss` + the indigo/pink prebuilt theme, `provideAnimations()`
  wired into `app.config.ts`, and every component (garage card, garage list,
  login, register, booking status, owner dashboard, admin dashboard)
  rewritten with `mat-card`, `mat-button`, `mat-toolbar`, `mat-table`,
  `mat-chip-set`, `mat-form-field`, and `mat-spinner`. **Rebuilt and verified
  with `ng build` in this sandbox after every change** - zero errors.

## .NET version note

The backend targets **.NET 10** (the current LTS, released Nov 2025 - .NET 8
reaches end of support Nov 2026) and `backend/global.json` pins the SDK to
match. If `dotnet --version` shows a 10.x SDK, `dotnet restore && dotnet build`
in `backend/GarageApp.Api` should just work. If you're on an older SDK,
either install .NET 10, or edit `TargetFramework` in `GarageApp.Api.csproj`
back to `net8.0` and drop the `Microsoft.*` package versions to the `8.0.x`
line (with the .NET 8 runtime installed).
