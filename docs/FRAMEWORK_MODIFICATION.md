# Spesifikasi Modifikasi Framework RyzCore: Workspace & Multi-Modul
**Proyek:** Kulla ERP
**Status:** Draft / Perancangan
**Target Framework:** RyzCore (.NET 10, Blazor WebAssembly, SQL Server)

## 1. Latar Belakang
Framework RyzCore secara bawaan (default) mengarahkan pengguna dari halaman Login langsung ke halaman Dashboard utama. Untuk kebutuhan Kulla ERP, diperlukan sebuah halaman perantara (Workspace) yang berfungsi sebagai *launcher* (peluncur) modul. Hal ini dikarenakan Kulla ERP terdiri dari 9 modul bisnis yang terpisah ditambah 1 modul administrasi sistem, sehingga memerlukan pemisahan konteks yang jelas antar modul.

## 2. Perubahan Alur Navigasi (User Flow)
- **Alur Lama:** Login -> Dashboard Utama.
- **Alur Baru:** Login -> **Workspace (Modul Carousel)** -> [Klik Modul] -> **Buka Tab Baru Browser** -> Dashboard Modul Spesifik.

## 3. Daftar Modul & Hak Akses
Aplikasi akan memiliki 10 modul yang direpresentasikan dalam bentuk icon pada Carousel Workspace. Visibilitas modul bergantung pada Role-Based Access Control (RBAC).

| Kode | Nama Modul | Deskripsi Singkat | Hak Akses Default |
|---|---|---|---|
| SLS | Sales | Manajemen penjualan | Sesuai Role |
| PRC | Procurement | Pembelian & pengadaan | Sesuai Role |
| MFG | Manufacturing | Produksi & perencanaan | Sesuai Role |
| QMS | Quality Management | Kontrol kualitas & lot traceability | Sesuai Role |
| DLV | Delivery | Pengiriman & logistik | Sesuai Role |
| FIN | Finance | Keuangan & akuntansi | Sesuai Role |
| HRIS | Human Resource | SDM & kepegawaian | Sesuai Role |
| DOC | Document Management | Arsip & dokumen resmi | Sesuai Role |
| ADM | Administration | Approval, Sequence, Template | Sesuai Role |
| **SET** | **Setting** | **Konfigurasi sistem & user** | **hanya User-user dengan group_id = 00** |

## 4. Dampak Terhadap Skema Database (Database Schema Impact)
*Catatan: Modifikasi ini akan mengubah dan/atau menambah tabel serta kolom pada skema bawaan RyzCore.*

### 4.1. Tabel Baru
1. **`um_module`** (Master Data Modul)
   - `module_id` (PK, nvarchar,50)
   - `module_code` (nvarchar,10) -> Contoh: 'SLS', 'MFG', 'SET'
   - `module_name` (nvarchar,50) -> Contoh: 'Sales', 'Manufacturing'
   - `module_icon` (nvarchar,50)
   - `module_url` (nvarchar,255) -> Contoh: '/sales/dashboard'
   - `order` (int) -> Urutan carousel
   - *baseEntity class*

2. **`um_group_module`** (Mapping Hak Akses Modul)
   - `group_module_id` (PK, nvarchar,50)
   - `group_id` (FK ke tabel Roles bawaan RyzCore)
   - `module_id` (FK ke tabel Modules)
   - *baseEntity class*

### 4.2. Modifikasi Tabel Bawaan
1. **Tabel `um_menu`**
   - Penambahan kolom `module_id` (nvarchar,50) -> Agar menu sidebar di dalam dashboard modul bisa difilter hanya menampilkan menu yang relevan dengan modul yang sedang dibuka.
   - Penyesuaian `menu_url` agar mengarah ke rute spesifik modul (misal: `/mfg/dashboard`, bukan hanya `/dashboard`).

## 5. Persyaratan UI/UX (Workspace)
1. **Layout Terpisah:** Halaman Workspace menggunakan layout khusus (`WorkspaceLayout.razor`) yang **tidak memiliki sidebar/menu navigasi** (berbeda dengan `MainLayout.razor`). Halaman layout ini tentu terauthorisasi, tidak bisa sembarang akses dan secure. Ini juga mengadopsi single sign on nya framework ryzcore, dimana jika user membuka halaman login pada browser atau tab baru, kemudian memasukkan user name dan password yang sudah digunakan sebelumnya, maka halaman workspace yang lama akan terlogout kembali lagi ke halaman login awal, dan workspace akan terbentuk pada browser atau tab yang baru. 
2. **Header Workspace:**
   - Sisi Kiri: Logo Kulla ERP .
   - Tengah: Teks Selamat Datang (Hero Banner section) yang dinamis memanggil nama user. Hello, @namaUser. Welcome to Your Workspace.
   - Sisi Kanan: Profile Picture (avatar), dimana jika diklik akan turun dropdown menu yaitu menu "Log Out". Jika di klik akan kembali ke halaman login
3. **Modul Carousel (Body):**
   - Berbentuk *slider/carousel* (bisa menggunakan library seperti https://animejs.com/).
   - Menampilkan icon besar dan label nama modul.
   - Navigasi panah kiri/kanan untuk menggeser modul.
   - Animasi transisi yang halus (fade/slide).
   - **Logic:** Hanya me-render modul yang diizinkan untuk Role user tersebut.
   - **Kartu Modul:** setiap item adalah tautan (`<a href="/{moduleCode}/dashboard" target="_blank" rel="noopener">`) berbentuk kartu persegi dengan ikon Material 48 px dan label, mengikuti `DESIGN_SYSTEM.md` §5.2. Dilarang memakai `div onclick` atau `NavigationManager`.
   - **Skeleton:** selama `GET /api/auth/my-modules` memuat, tampilkan siluet kartu dengan `aria-live="polite"`.
   - **Empty state:** bila user tidak memiliki satu modul pun, tampilkan pesan «Belum ada modul yang ditugaskan» dan tombol «Keluar» — bukan carousel kosong.
4. **Interaksi Klik:**
   - Saat modul diklik, browser **wajib** membuka tab baru (`target="_blank"` dengan `rel="noopener"`) yang mengarah ke URL modul tersebut.
   - Bila tab baru ditolak oleh pemblokir popup, tampilkan notifikasi dengan tautan manual ke modul (tidak boleh gagal diam).
5. **Profil, Logout, dan Banner Akses:**
   - **Dropdown profil:** avatar kanan membuka dropdown berisi nama, grup, dan **Log Out**. Log Out membuka **dialog konfirmasi** («Sesi ini akan diakhiri di semua tab») lalu menghapus token dan memicu event lintas tab (`WSP-005`).
   - **Banner 403 / akses dicabut:** `MudDialog` berisi judul «Akses ditolak», alasan sesuai kasus (tidak punya akses / akses dicabut / modul tidak ditemukan), dan satu tombol «Kembali ke Workspace» (`WSP-004`, `WORKSPACE_SPEC.md` §b dan §e).

## 6. Kebutuhan Teknis & Logika Sistem
1. **State Management & Sesi (Blazor WASM):**
   - Karena aplikasi akan membuka tab baru, state autentikasi harus persisten. Token JWT dari framework ryzcore harus berlaku agar tab baru bisa langsung mengenali sesi user tanpa harus login ulang.
2. **Routing (Blazor):**
   - Pemisahan rute antara Workspace (`/workspace`) dan Dashboard Modul (`/{moduleCode}/dashboard`).
   - Endpoint baru: `GET /api/auth/my-modules` untuk mengambil list modul berdasarkan User ID / Role ID yang login.
3. **Keamanan Endpoint:**
   - Meskipun dibuka di tab baru, *backend API* harus tetap memvalidasi token. Jangan hanya mengandalkan penyembunyian UI di frontend. Jika user mengakses URL modul secara manual tanpa hak akses, API harus mengembalikan `403 Forbidden`.
4. **Modul SETTING:**
   - Halaman Setting harus dilengkapi pengecekan ganda (Backend & Frontend). Hanya user dengan group id = 00 yang bisa melihat icon ini di carousel dan mengakses URL-nya.

## 7. Kriteria Penerimaan (Acceptance Criteria)
- [ ] User berhasil login dan langsung diarahkan ke halaman Workspace (bukan dashboard).
- [ ] Halaman Workspace menampilkan modul dalam bentuk carousel yang responsif.
- [ ] Carousel hanya menampilkan modul yang di-assign ke Role user tersebut.
- [ ] Super Admin punya modul wajib SETTING dan modul lainnya yang diizinkan (bisa disetting hak aksesnya pada menu), sedangkan user biasa hanya melihat modul yang diizinkan.
- [ ] Klik pada salah satu icon modul membuka tab baru di browser dengan URL yang sesuai (contoh: `/mfg/dashboard`).
- [ ] Sesi user di tab baru tetap aktif (tidak diminta login ulang).
- [ ] Tabel `um_module` dan `um_group_module` berhasil dibuat dan terintegrasi dengan sistem otorisasi framework.