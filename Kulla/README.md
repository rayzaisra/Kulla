# Kulla — ERP Manufacturing (RyzCore baseline)

Framework hasil generate **RyzCore** (`create-ryzcore`), dikustomisasi untuk **Kulla ERP Manufacturing**.
Fokus pengembangan saat ini: **Web app** (Blazor WebAssembly). `Kulla.App` (MAUI) tetap ada namun dibangun/diuji lokal via Visual Studio.

## Stack

- .NET 10 / ASP.NET Core Web API
- EF Core 10 + SQL Server (dua database: utama + audit/log)
- Blazor WebAssembly + MudBlazor (gaya **neo**, palet **kulla**)
- JWT access/refresh token, SignalR notifications
- Hangfire (storage SQL Server) + ClosedXML/QuestPDF export
- Dynamic screen/report, maker-checker approval, import Excel, export Excel/PDF

## Struktur

```
Kulla/
├── Kulla.sln
├── Kulla.Domain/          entity, enum, konstanta
├── Kulla.Application/     DTO, interface, kontrak use case (folder per modul: Sls, Prc, ...)
├── Kulla.Infrastructure/  EF Core, repository, query service, job, seeder
├── Kulla.Api/             controller, auth, middleware, SignalR, Hangfire
├── Kulla.Shared/          komponen Razor, halaman, layout, theme, service HTTP klien
├── Kulla.Web/             host Blazor WebAssembly
├── Kulla.App/             MAUI Blazor Hybrid (fokus dev = Web)
├── Kulla.Tests/           (dibuat saat tes pertama M1)
└── database/              script SQL dan stored procedure
```

Konvensi folder per modul: `Application/<Module>/`, `Infrastructure/<Module>/`, `Api/Controllers/<Module>/`, `Shared/Pages/<Module>/` (lihat `AGENTS.md` §5).

## Prasyarat

- .NET SDK 10
- SQL Server (lokal, port 1433)
- Visual Studio 2026 (workload MAUI opsional, hanya untuk `Kulla.App`)
- Node.js hanya untuk generator, bukan untuk menjalankan aplikasi

## Menjalankan (Development)

```bash
dotnet restore
dotnet build
dotnet run --project Kulla.Api    # https://localhost:7143
dotnet run --project Kulla.Web    # https://localhost:44353
```

Atau buka `Kulla.sln` di Visual Studio → set multi-startup `Kulla.Api` + `Kulla.Web` → F5.

- Database utama: **`kulla_db`** · Audit/log: **`kulla_log_db`**
- Migration + seed berjalan otomatis saat startup **hanya di Development**
- Login Development: **`admin` / `12345678`** (kredensial dev, keputusan pemilik produk — wajib diganti sebelum produksi, `SEC-103`)

## Konfigurasi & secrets

- `appsettings.json` di-commit sebagai **templat** (`appsettings.template.json` adalah salinan bersih untuk repo).
- `appsettings.Development.json` / **user-secrets** memuat connection string, `Jwt:Secret`, dan `Encryption:PassPhrase` — **tidak di-commit** (di-ignore via `.gitignore`).
- Token auth disimpan di browser storage — workspace multi-tab memakai **localStorage** (aturan sesi multi-tab, `WSP-005`).

## Perintah penting

```bash
dotnet build Kulla.Api\Kulla.Api.csproj      # build API saja
dotnet build Kulla.Web\Kulla.Web.csproj      # build Web saja
dotnet ef migrations add <Nama> `
  --project Kulla.Infrastructure --startup-project Kulla.Api   # perubahan skema
dotnet test                                  # setelah proyek Kulla.Tests dibuat
```

CI (GitHub Actions `.github/workflows/ci.yml`): build Api + Web pada setiap push/PR ke `main`.

## Admin

Kredensial admin awal Development dicetak oleh installer (`admin`). Segera ganti password setelah login pertama untuk lingkungan selain Development lokal (`SEC-103`).

## Database

Script database dan stored procedure berada di `database/`. Lihat `database/README.md`.

## Status

Baseline RyzCore versi terakhir siap digunakan: auth, menu, role/group/user, parameter management, approval (maker-checker), dynamic screen/report, import Excel, export Excel/PDF, notifikasi real-time.
Fase **P2 (adaptasi Kulla)** berjalan: bahasa Indonesia, palet `kulla`, konvensi folder modul, CI, Workspace Carousel + RBAC modul (`um_module`, `um_group_module`, `um_menu.module_id`).
