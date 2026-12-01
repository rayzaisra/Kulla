# BASELINE — Catatan Verifikasi RyzCore

> Dokumen ini adalah hasil temuan dari Fase P1 (Inisialisasi RyzCore). 
> Jangan mengisi dokumen ini sebelum menjalankan `create-ryzcore` dan mengecek langsung kode hasil generate.

## 1. Informasi Versi
- **RyzCore Generator Version:** `TBD` (Catat output dari `create-ryzcore --version`)
- **Tanggal Generate:** `TBD`
- **Tag Git Baseline:** `baseline-ryzcore-[versi]`

## 2. Verifikasi Nama Tabel & Skema (Menutup Temuan #4)
- [ ] **Nama Tabel Menu:** Apakah benar `um_menu`, `MenuMappings`, atau nama lain? 
  - *Temuan:* `_________________`
- [ ] **Struktur Tabel Menu:** Apakah ada kolom `module_id`? Jika tidak, apakah kita perlu membuat tabel pivot baru atau menambah kolom?
  - *Temuan:* `_________________`

## 3. Mekanisme Autentikasi & Sesi
- [ ] **Penyimpanan Token (Default):** Apakah RyzCore bawaan menyimpan JWT di `LocalStorage`, `SessionStorage`, atau `Cookie`?
  - *Temuan:* `_________________`
- [ ] **Siklus Refresh Token:** Bagaimana RyzCore menangani *silent refresh* (jika ada)? Apakah ada endpoint `POST /Auth/refresh`?
  - *Temuan:* `_________________`

## 4. Otorisasi & Permission Service
- [ ] **Signature `PermissionService.Can`:** 
  - *Temuan:* `bool Can(string menuId, string action)` atau bentuk lain?
- [ ] **Signature `RequireMenuAccess`:** 
  - *Temuan:* `[RequireMenuAccess("MENU-ID", PermissionAction.View)]` atau bentuk lain?
- [ ] **Pemetaan Role/Grup:** Bagaimana cara sistem mengecek apakah user ada di `group_id = 00` (Super Admin)? Apakah ada klaim khusus di JWT?
  - *Temuan:* `_________________`

## 5. Parameter Seeder & Konfigurasi
- [ ] **Daftar Kartu `ParameterSeeder`:** Catat daftar tabel/parameter yang otomatis ter-seed saat inisialisasi (berguna untuk M1-D01).
- [ ] **Port & Perintah Run:**
  - API: `TBD` (misal: `https://localhost:5001`)
  - Blazor Web: `TBD` (misal: `https://localhost:5002`)
  - Perintah: `dotnet run --project src/Kulla.Api`