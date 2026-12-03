# AGENTS.md — Kulla ERP Manufacturing

> Dibaca oleh setiap agent AI (dan developer) **sebelum** mengubah apa pun di repositori ini.
> Status dokumen: **DRAFT v0.9** (24 Nov 2026) — keputusan D4, D5, D8, D9, D11 disetujui direktur; perubahan yang menyentuh kode framework tetap melalui gerbang bagian 3 dan persetujuan technical supervisor.
> Perubahan v0.2: keputusan D1–D3, D6 diterapkan; ditambah retensi (7.15), kesiapan produksi (7.16), desain izin aksi sensitif (7.12b), dan penyimpanan file lokal sementara (7.10).
> Perubahan v0.3: D4 (default retensi), D5 (izin aksi sensitif), D8 (pembulatan), D9 (bahasa UI), D11 (hapus QuestPDF) disetujui; ditambah 7.17 (bahasa), 7.18 (batas integrasi akuntansi), `DEP-002`, `DEP-003`, `UNT-008`, `RET-008`. D6, D7, D10 tetap terbuka dengan kriteria seleksi.
> Perubahan v0.4: integrasi akuntansi **dibuang**; diganti ekspor Excel/CSV berpipa (7.18, `EXP-001` s.d. `EXP-006`); `ACC-001` s.d. `ACC-006` dihapus; D7 ditutup; bentuk fisik produk liquid, solid (dan semi-solid, perlu konfirmasi); rancangan tabel di `TECH_DESIGN.md`.
> Perubahan v0.5: **penamaan tabel berawalan modul** (`tb_<modul>_*`, `rf_<modul>_*`; bagian 5, `DB-001` s.d. `DB-005`); modul **HRIS** menggantikan modul pendukung (7.19, `HRS-001` s.d. `HRS-008`); pengeluaran operasional pindah ke Finance.
> Perubahan v0.6: perluasan awalan modul ke `rf_*` **disetujui**; keputusan HRIS: lembur dibayar lewat payroll, payroll hanya mencatat dan mengekspor (tanpa rumus pajak), absensi lewat impor berkas, kualifikasi personel menjadi syarat (`HRS-009` s.d. `HRS-011`); HRIS minimal masuk M2.
> Perubahan v0.7: keputusan lanjutan 24 Nov 2026 diterapkan (harga satuan `(18,4)`, saldo awal lewat ledger, bobot manual, nomor batch produk jadi turunan, penggabungan batch bersyarat, aturan persetujuan dan kualifikasi lewat menu, termin maklon, toleransi kelebihan kirim, PPN dicatat, IDR saja); bagian 7.20 baru (`MFG-`, `DLV-006/007`, `FIN-001..005`, `ADM-001..003`, `PRC-001`, `QLT-007`, `DOC-010`); bagian 4.2 dirampingkan.
> Perubahan v0.8: seluruh hal terbuka ditutup dengan keputusan sederhana untuk tahap pengembangan (hosting, skala, penyimpanan file, kategori produk, PO tanpa PR, label, PPN, default persetujuan, migrasi master); aturan `INF-009`, `LBL-005`, `FIN-006`, `PRC-002`, `ADM-004`, `MIG-001`; bagian 4.2 menjadi daftar tinjau ulang saat go-live.
> Perubahan v0.9: kontrak API di `API_CONTRACT.md` menjadi acuan endpoint (bagian 6).
> Perubahan v1.0: Penambahan arsitektur Workspace Carousel & Multi-Tab. Framework RyzCore dimodifikasi agar setelah login user masuk ke halaman Workspace (bukan langsung dashboard). Klik modul akan membuka tab browser baru. Penambahan skema RBAC Modul (um_module, um_group_module), dan pemisahan layout (WorkspaceLayout vs MainLayout).
> Bagian bertanda **[TERBUKA]** belum diputuskan: jangan diasumsikan, tanyakan.

## 0. Cara memakai file ini

1. Baca file ini sampai selesai.
2. Muat skill **`ryzcore-skill`** (`npm i ryzcore-skill`) dan baca `FRAMEWORK-REFERENCE.md` milik RyzCore untuk topik yang disentuh tugas.
3. Ikuti alur kerja di bagian 3 sebelum menulis kode.
4. Aturan bernomor (mis. `STK-003`) dirujuk oleh SRS, tes, dan code review. Jangan mengubah nomor; tambahkan nomor baru di akhir.

File ini **tidak menggantikan** skill RyzCore. Ia hanya menambahkan konteks Kulla dan aturan manufaktur yang tidak dicakup framework.

## 1. Konteks proyek

Kulla adalah ERP **web application** untuk perusahaan manufaktur produk **liquid dan semi-solid**, dipakai banyak departemen secara serentak.

Alur utama:

```text
Gudang bahan baku → Penimbangan → Mixing → WIP → Filling → Packing
→ Pemeriksaan mutu → Rilis QA → Pengiriman
```

Tujuan yang tidak boleh dikorbankan:

- **Ketertelusuran penuh** dari lot bahan baku sampai customer, termasuk saldo per batch dan per drum, pemakaian parsial, dan sisa.
- **Kepatuhan mutu:** tidak ada bahan terpakai tanpa status Lolos, dan tidak ada produk terkirim tanpa Rilis QA.
- **Satu sumber kebenaran:** setiap fakta disimpan satu kali; saldo adalah hasil hitung, bukan angka yang diketik.
- **Aplikasi aktif, bukan pencatat pasif:** sistem menolak operasi yang melanggar aturan *sebelum* data tersimpan.

Departemen pengguna: Sales, Procurement, Gudang, Produksi, Quality (QC dan QA terpisah), Delivery, Finance, HR, Manajemen, Administrator.

## 2. Hierarki sumber kebenaran

Jika dua sumber bertentangan, yang bernomor lebih kecil menang:

1. Instruksi eksplisit pengguna/supervisor pada tugas saat ini.
2. **File ini** (AGENTS.md).
3. **Skill RyzCore** dan `FRAMEWORK-REFERENCE.md` (konvensi kode, lapisan, UI, database).
4. Dokumen SRS Kulla (jika sudah ada).
5. **PhoenixERPWebApp** — hanya sebagai referensi *logika bisnis* (bagian 10).
6. Praktik .NET generik. Jangan menyimpulkan perilaku dari template umum.

Jika menemukan konflik antara file ini dan RyzCore, **berhenti dan laporkan**; jangan memilih sendiri.

## 3. Cara kerja wajib

Untuk setiap permintaan yang berarti mengimplementasi atau mengubah sesuatu, ikuti gerbang skill RyzCore (`change-workflow.md`):

1. **Analisis:** tulis ulang tujuan, ruang lingkup, kriteria penerimaan, dan lapisan yang tersentuh.
2. **Peta alur:** aksi pengguna → halaman Razor → service HTTP di Shared → controller → use-case service → repository/query service → DbContext/tabel/stored procedure. Sebut nama file dan route nyata.
3. **Inspeksi:** baca implementasi terdekat yang sudah ada. Jangan menebak endpoint, tabel, kolom, DTO, atau interface.
4. **Analisis dampak:** file yang ditambah/diubah, migration, indeks, stored procedure, menu dan izin, audit, konfigurasi/secrets, dan **dampak ke stok, mutu, dan ketertelusuran**.
5. **Usulan untuk ditinjau:** sajikan peta alur dan daftar perubahan per file, lalu **tunggu persetujuan eksplisit**.
6. **Implementasi hanya yang disetujui**, lalu build dan verifikasi. Jika lingkup berubah, ulangi analisis dampak.

"Menganalisis" bukan izin untuk mengedit. Pertanyaan murni dan eksplorasi baca-saja boleh langsung dijawab.

Pekerjaan berjalan per **milestone** (bagian 9), melalui **code review**, dan dikoordinasikan dengan technical supervisor. Satu PR memuat satu perubahan yang koheren.

## 4. Baseline teknis dan keputusan

### 4.1 Keputusan yang sudah diambil

| Area | Keputusan |
|---|---|
| Platform | Web application (Blazor WebAssembly + MudBlazor), desktop dan tablet/handheld. Hasil generate memakai `--no-maui` |
| Framework dasar | RyzCore (`create-ryzcore`), .NET 10, EF Core 10, SQL Server |
| Database | Dua database: utama dan audit/log (bawaan RyzCore) |
| Label | Sistem membuat **stiker QR** (drum, wadah, palet, karton). Kode hanya berisi **ID unik**; data ada di database |
| Pemindaian | Pemindai genggam bergaya keyboard sebagai alat utama; kamera sebagai cadangan; **input manual** hanya dengan alasan tercatat |
| Antrean job | **Hangfire dengan storage SQL Server** (bawaan RyzCore). Job dibuat lewat outbox, satu transaksi dengan data |
| Cache | **Redis** untuk cache dan rate limiting terdistribusi. Pengembangan: Redis di **Docker lokal** |
| PDF | **Playwright for .NET + Chromium** (Apache-2.0 dan BSD, gratis). **QuestPDF dihapus** dari solusi hasil generate di awal M1 (`DEP-002`); lisensinya berbasis pendapatan dan bukan open source OSI |
| Penyimpanan file | Sementara **folder lokal** di balik abstraksi `IFileStorage` (di luar `wwwroot`). Implementasi S3-compatible (mis. R2) menyusul lewat konfigurasi |
| Presisi angka | `decimal(18,4)` kuantitas/bobot/volume dan **harga satuan**; `decimal(18,6)` densitas; `decimal(18,2)` uang total |
| Industri dan produk | **Manufaktur barang konsumsi**; bentuk fisik liquid, semi-solid, dan solid. Kategori regulasi spesifik belum dikonfirmasi (4.2) |
| Skala | **Satu pabrik** (skala pabrik); angka lini dan pengguna serentak belum diberikan |
| Retensi | Default di 7.15 **disetujui** (10 tahun keuangan; 10 tahun batch/mutu dan tidak kurang dari kedaluwarsa + 1 tahun; dapat dikonfigurasi). Wajib dikonfirmasi QA sebelum go-live |
| Izin aksi sensitif | Desain 7.12b **disetujui**: tabel izin aksi terpisah, kode aksi disimpan sebagai teks, dibangun bertahap |
| Pembulatan | `MidpointRounding.AwayFromZero`, hanya di batas posting, dengan alokasi sisa (`UNT-007`, `UNT-008`) |
| Bahasa UI | **Bahasa Indonesia** default; semua teks di resource file sejak M1 (7.17) |
| Lingkungan | **Pengembangan lokal** saja saat ini, tetapi kode **wajib siap produksi** sejak awal (7.16). Hosting dan lokasi data **ditunda** |
| Akuntansi | **Tidak ada integrasi.** Data keuangan keluar lewat **ekspor Excel atau CSV berdelimiter pipa (`\|`)** (7.18). Integrasi dapat ditambahkan nanti bila software ditentukan |
| Referensi logika | PhoenixERPWebApp (bagian 10) |
| Navigasi Aplikasi | Alur: Login → Workspace (Carousel Modul) → Klik Modul → Buka Tab Browser Baru. Pemisahan layout: WorkspaceLayout (tanpa sidebar) dan MainLayout (dengan sidebar untuk di dalam modul). |
| Hak Akses Modul| Filtering modul di Workspace berdasarkan tabel um_group_module. Modul SET (Setting) dikunci secara eksklusif menggunakan user-user yang memiliki group_id = 00 pada table um_user_group. |

### 4.2 Tinjau ulang saat go-live

Tidak ada keputusan yang menghalangi pengembangan. Keputusan sederhana di bawah dipakai sekarang dan **ditinjau ulang** pada pemicu yang tertulis. Bila sebuah angka ternyata berbeda, cukup dikoreksi tanpa mengubah desain.

| # | Topik | Keputusan sekarang | Ditinjau ulang bila |
|---|---|---|---|
| K1 | Hosting dan lokasi data (D6) | **Satu server di jaringan pabrik (LAN)** dengan Docker Compose (aplikasi, SQL Server, Redis, worker PDF). Backup harian terenkripsi ke lokasi kedua di Indonesia. Internet hanya untuk backup dan pembaruan (`INF-009`) | Lebih dari satu pabrik, atau jaringan LAN tidak memadai |
| K2 | Skala (Q-04) | Asumsi: **1 pabrik, hingga 3 lini, 50 pengguna terdaftar, 25 serentak**. Tidak ada HA atau multi-instance | Angka sebenarnya melebihi asumsi |
| K3 | Penyimpanan file (D10) | **Folder lokal di server** di balik `IFileStorage`, ikut backup. Penyimpanan S3-compatible tidak dibutuhkan sekarang | Multi-lokasi atau kebutuhan retensi tak-terubah di level penyimpanan |
| K4 | Kategori regulasi (D4-K, Q-01) | **Barang konsumsi umum:** retensi default 7.15 berlaku; sampel pertinggal dan sertifikat analisis produk jadi opsional (`QLT-007`) | Ada izin edar atau sertifikasi spesifik (mis. kosmetik atau pangan) |
| K5 | PO tanpa PR dan diskon (TQ-23) | PO tanpa PR **diizinkan** dengan alasan dan persetujuan; dapat dimatikan lewat pengaturan (`PRC-002`). **Tanpa diskon** pada fase ini | Finance atau Sales membutuhkan diskon |
| K6 | Printer dan ukuran label (Q-19) | Printer thermal label biasa, **cetak dari PDF lewat browser** (tanpa driver khusus atau ZPL). Tiga ukuran (`LBL-005`) | Volume cetak menuntut cetak langsung |
| K7 | PPN | Dihitung otomatis dari tarif kode pajak per baris dan **dicatat**; tidak diedit manual (`FIN-006`) | Software akuntansi ditentukan |
| K8 | Default persetujuan | Satu tingkat per jenis dokumen ke grup "Manajer <departemen>" (`ADM-004`) | Angka ambang tersedia |
| K9 | Migrasi master dan formula (Q-21) | **Templat impor Excel** untuk master; formula diinput lewat UI; stok lewat opname penuh (`MIG-001`) | Jumlah data awal sangat besar |

**Sudah diputuskan sebelumnya:** D4 (default), D5, D7 (ekspor berkas), D8, D9, D11, dan seluruh keputusan 24 November 2026 yang tercatat di 4.1, 7.x, dan `TECH_DESIGN.md`.

## 5. Struktur solusi dan penamaan

Nama proyek: **Kulla**. Solusi hasil generate mengikuti RyzCore:

```text
Kulla.Domain          entity, enum, konstanta
Kulla.Application     DTO, interface, kontrak use case
Kulla.Infrastructure  EF Core, repository, query service, job, seeder
Kulla.Api             controller, auth, middleware, SignalR, Hangfire
Kulla.Shared          komponen Razor, halaman, service HTTP klien
Kulla.Web             host Blazor WebAssembly
```

Usulan nama database: `kulla_db` dan `kulla_log_audit` (dikonfirmasi saat generate). Perintah generate dibuat satu kali oleh supervisor, bukan oleh agent.

### Lingkungan pengembangan lokal

- SQL Server dan **Redis** dijalankan lewat `docker-compose.dev.yml` (hanya untuk pengembangan).
- Penyimpanan file lokal: `Storage:Local:RootPath` diisi di user-secrets atau `appsettings.Development.json` lokal.
- Playwright: Chromium dipasang lewat langkah instalasi browser Playwright setelah build (paket NuGet saja tidak membawanya).
- Kredensial lokal tidak di-commit. Aturan 7.16 berlaku sejak hari pertama walau belum ada server produksi.

### Penamaan tabel

Tabel Kulla memakai awalan **peran** lalu **kode modul pemilik**, sehingga asal dan tanggung jawab tabel terbaca dari namanya.

| Pola | Peran | Contoh |
|---|---|---|
| `tb_<modul>_<entitas>` | Transaksi dan dokumen | `tb_sls_order`, `tb_prc_stock_ledger`, `tb_hris_leave_request` |
| `rf_<modul>_<entitas>` | Master dan referensi (parameter maintenance) | `rf_prc_item`, `rf_sls_customer`, `rf_hris_shift` |
| `enum_<nama>` | Enumerasi referensi | `enum_quality_status` |
| `temp_<nama>_pending` | Staging maker-checker (pola bawaan) | mengikuti RyzCore |
| `um_*` | Pengguna dan akses (bawaan RyzCore; hanya ditambah `um_group_menu_action`, `um_group_data_scope`) | |

**Kode modul:**

| Kode | Modul | Kode | Modul |
|---|---|---|---|
| `adm` | Administrasi (persetujuan, tanda tangan, riwayat, idempotency, retensi) | `qms` | Quality |
| `doc` | Dokumen, file, label QR, ekspor | `dlv` | Delivery |
| `prc` | Procurement dan gudang (termasuk stok, lot, wadah, master item dan lokasi) | `fin` | Finance operasional |
| `mfg` | Produksi | `hris` | Sumber daya manusia |
| `sls` | Sales dan produk | | |

- `DB-001` Setiap tabel baru Kulla memakai pola di atas. Tabel bawaan RyzCore (`um_*`, `tb_audit_trail`, `tb_log`, `tb_notification`, `tb_parameter_system*`, `rf_default_value`, dan seterusnya) **tidak diganti nama**.
- `DB-002` Modul pemilik adalah **satu-satunya penulis** tabelnya. Modul lain membaca lewat layanan atau query service, tidak menulis langsung.
- `DB-003` Tabel stok (`tb_prc_stock_*`) hanya ditulis oleh `StockPostingService` (`STK-002`); tabel saldo cuti (`tb_hris_leave_*`) hanya oleh layanan posting cuti (`HRS-001`).
- `DB-004` Nama tabel dan kolom berbahasa Inggris, `lower_snake_case`. Nama tidak mengulang kode modul di tengah (mis. `tb_sls_order`, bukan `tb_sls_sales_order`).
- `DB-005` Master yang dipakai banyak modul (item, lokasi, satuan) dimiliki modul yang menulisnya (`prc`); modul lain merujuk dengan FK.

Rancangan tabel lengkap ada di `TECH_DESIGN.md`. Nama final tabel baru tetap diajukan lewat gerbang bagian 3.

### Modifikasi Framework
- um_module (Master data 10 modul Kulla: SLS, PRC, MFG, QMS, DLV, FIN, HRIS, DOC, ADM, SET).
- um_group_module (Tabel mapping hak akses Role ke Modul, menggunakan awalan um_ karena termasuk ranah akses pengguna bawaan RyzCore).
- Modifikasi tabel um_menu : Tambah kolom module_id (nvarchar,50) agar menu sidebar bisa difilter sesuai modul yang sedang dibuka.

## 6. Aturan RyzCore yang berlaku penuh

Ringkasan saja; sumbernya skill RyzCore. Jika berbeda, skill menang.

- Lapisan: Controller → Use-case service → Query service / Repository → DbContext. Repository **tidak pernah** memanggil `SaveChanges`; commit lewat `IUnitOfWork.SaveChangesAsync`.
- Satu kelas/interface publik per file, nama file = nama tipe. Dilarang membuat file gabungan seperti `XRepositories.cs`.
- Properti entity memakai **lower_snake_case**. Jangan diubah ke PascalCase.
- Entity baru mewarisi `BaseAuditEntity` atau `BaseEntity`; jangan menulis ulang kolom dasarnya.
- Perubahan skema selalu lewat **migration baru**. Migration yang sudah diterapkan tidak boleh diedit.
- Semua daftar: `POST` dengan `DataTableRequestDto`, dipaginasi di server (ukuran halaman dibatasi 200).
- Respons memakai `ApiResponseFactory` dan amplop bawaan (`ApiResponse<T>`, `BaseGeneralResponse`, `GeneralListResponseDto<T>`). Jangan mengembalikan entity EF.
- Otorisasi: `[Authorize]` + `[RequireMenuAccess(PermissionAction.X, "MENU-UNIK")]`. `[Authorize(Roles = "00")]` hanya untuk endpoint khusus super-admin.
- Menu **dari database** (seeder), tidak di-hardcode di layout.
- Tabel master `rf_*` dikelola lewat **parameter maintenance** (kartu di `ParameterSeeder`, daftar `AllowedTables`, stored procedure). Jangan membuat halaman CRUD khusus untuknya.
- Halaman data dan dialog mengikuti pola baku User/Group/Role (breadcrumb dan heading di luar kartu, kolom Actions di kiri, `PermissionGate` pada tiap aksi, dialog dua kolom, `MudSwitch` di bawah semua field).
- Jangan menelan exception. Jika ditangani, panggil `IErrorLogService.LogAsync`; jika tidak, biarkan naik ke `ApiExceptionMiddleware`. Jangan mencatat dua kali.
- Jangan menulis baris `tb_audit_trail` manual untuk CRUD biasa.
- Endpoint baru mengikuti **`API_CONTRACT.md`** (amplop, paginasi dengan daftar putih, izin menu dan aksi sensitif, `Idempotency-Key`, `rowVersion`, kode kesalahan bisnis). Perubahan kontrak tidak boleh memutus klien Blazor.
- Jangan mengklaim build, migration, login, atau tes berhasil jika tidak dijalankan.
- Aturan Layout & Routing: Rute /workspace wajib menggunakan WorkspaceLayout.razor (tanpa sidebar). Rute di dalam modul (misal /mfg/...) wajib menggunakan MainLayout.razor (dengan sidebar).
- Aturan Multi-Tab: Perpindahan dari Workspace ke Modul dilarang menggunakan navigasi internal Blazor (NavigationManager.NavigateTo). Wajib menggunakan interop JavaScript window.open(url, '_blank') agar terbuka di tab baru.
- Aturan Sesi Multi-Tab: Karena membuka tab baru, state autentikasi (JWT Token) wajib disimpan di LocalStorage atau Cookie (bukan SessionStorage), agar tab browser yang baru otomatis mengenali sesi user tanpa perlu login ulang.

## 7. Perluasan Kulla di atas RyzCore

RyzCore adalah kerangka administrasi dan CRUD. Ia **tidak** punya ledger stok, kontrol konkurensi, idempotency, atau konvensi kuantitas desimal. Semua yang di bawah ini dibangun baru dan menjadi **konvensi lintas modul**. Penyimpangan memerlukan persetujuan supervisor.

### 7.1 Angka dan satuan

- `UNT-001` Kuantitas, bobot, volume, densitas, dan uang disimpan sebagai **`decimal` presisi tetap**. `float` dan `double` dilarang untuk nilai bisnis.
- `UNT-002` Setiap item punya satu **satuan dasar** untuk penyimpanan. Satuan lain hanya untuk input dan tampilan, dikonversi lewat tabel konversi.
- `UNT-003` Konversi massa↔volume memakai **densitas per batch**, disimpan bersama batch dan ikut di snapshot dokumen.
- `UNT-004` Aturan pembulatan hanya ada di **satu tempat** (helper bersama), tidak tersebar di service.
- `UNT-005` **Presisi final:** kuantitas, bobot, dan volume `decimal(18,4)`; **harga satuan `decimal(18,4)`**; densitas `decimal(18,6)`; uang total `decimal(18,2)`.
- `UNT-006` Setiap properti `decimal` bisnis mendeklarasikan presisi **secara eksplisit** lewat konfigurasi terpusat (mapping EF dan kolom). Jangan mengandalkan presisi bawaan EF.
- `UNT-007` Perhitungan antara memakai presisi penuh. Pembulatan hanya di batas yang ditetapkan (saat **posting**) lewat helper tunggal dengan `MidpointRounding.AwayFromZero` (**disetujui**, D8). Pembulatan pajak mengikuti ketentuan pajak dan software akuntansi; konfirmasi bersama Finance saat D7 diputuskan.
- `UNT-008` Saat suatu nilai **dibagi** (invoice parsial, skala formula/BOM, alokasi biaya), gunakan **alokasi sisa** (largest remainder) agar jumlah bagian selalu sama dengan totalnya. Tidak boleh ada selisih pembulatan yang menggantung.

### 7.2 Buku besar stok dan saldo

- `STK-001` Semua mutasi stok (penerimaan, pemakaian, transfer, konsumsi produksi, sisa, penyesuaian, pengiriman) adalah baris **tak berubah** di buku besar stok. Dilarang `UPDATE` dan `DELETE` pada baris ledger.
- `STK-002` **Saldo = hasil dari ledger**, tidak pernah diedit langsung. Tabel saldo (proyeksi) hanya diperbarui oleh kode yang menulis ledger, **dalam transaksi yang sama**.
- `STK-003` Koreksi dilakukan dengan **transaksi balik** yang merujuk transaksi asal, disertai alasan.
- `STK-004` Saldo tidak boleh negatif. Ditegakkan **ganda**: di aplikasi dan di database (constraint).
- `STK-005` Saldo dibedakan: fisik, tersedia, tereservasi, dan karantina; dikunci per kombinasi item, lot/batch, drum/wadah, lokasi, status mutu, dan pemilik.
- `STK-006` Reservasi mengurangi saldo *tersedia* tanpa mengubah fisik; reservasi punya pemilik (perintah kerja/DO) dan dilepas otomatis saat selesai atau dibatalkan.
- `STK-007` Pengeluaran mengikuti **FEFO** (kedaluwarsa terdekat lebih dulu), kecuali ada alasan tercatat.
- `STK-008` Jangan menghitung saldo dengan menjumlahkan baris dokumen ad hoc di query tampilan. Gunakan proyeksi saldo atau ledger.
- `STK-009` **Saldo awal** masuk sebagai transaksi `OPENING_BALANCE` hasil **opname penuh** (`tb_prc_stock_count` bertipe `OPENING`), lewat `StockPostingService`. Tidak ada input langsung ke saldo.

### 7.3 Status mutu

- `QLT-001` Satu mesin status untuk bahan, WIP, dan produk jadi: **Karantina → Lolos / Ditolak / Ditahan (Hold) → Rilis** (Rilis khusus produk jadi). Transisi yang sah didefinisikan satu kali.
- `QLT-002` Hanya status **Lolos** yang boleh dialokasikan, ditimbang, atau dipakai produksi. Hanya **Rilis** yang boleh dikirim.
- `QLT-003` Persetujuan **QC dan QA terpisah**; pembuat dan penyetuju tidak boleh orang yang sama untuk dokumen yang sama.
- `QLT-004` Hasil uji di luar spesifikasi (OOS) otomatis menahan batch dan membuat investigasi.
- `QLT-005` Status mutu **tidak di-cache**. Perubahan Hold dari QA berlaku seketika.
- `QLT-006` Spesifikasi dan formula **berversi**; hanya versi yang disetujui yang dapat dipakai SPK baru.
- `QLT-007` Sampel pertinggal dan sertifikat analisis produk jadi bersifat **opsional lewat flag** (`rf_prc_item.requires_retain_sample`, `rf_sls_customer.requires_fg_coa`) sampai kategori regulasi spesifik dikonfirmasi; default tidak wajib.

### 7.4 WIP, drum, dan pemakaian parsial

- `WIP-001` Setiap drum/wadah WIP punya **ID unik** (label QR), nomor batch, produk bulk, dan status mutu.
- `WIP-002` Saldo dicatat **per batch dan per drum**. Pemakaian parsial oleh beberapa perintah filling mengurangi saldo drum dan tercatat: siapa, kapan, untuk perintah apa.
- `WIP-003` WIP punya **daftar kompatibilitas** proyek/merek. Alokasi ke produk yang tidak kompatibel **ditolak** sistem.
- `WIP-004` Sisa bahan dan WIP adalah stok sah dengan alur jelas (pakai ulang, buang, musnahkan dengan persetujuan), bukan angka yang hilang.
- `WIP-005` Penggabungan batch mencatat relasi **induk-anak** agar ketertelusuran tidak putus.
- `WIP-006` Ada batas waktu simpan (hold time). Peringatan sebelum habis; setelahnya terblokir kecuali keputusan QA tercatat.
- `WIP-007` Rekonsiliasi per tahap: masuk = terpakai + reject + sisa. Selisih di atas ambang memicu investigasi.
- `WIP-008` **Penggabungan batch atau drum** hanya untuk produk bulk yang sama, berstatus Lolos, dan dengan persetujuan QA; relasi induk-anak tercatat (`WIP-005`).

### 7.5 Ketertelusuran

- `TRC-001` Dua arah wajib: **mundur** (produk terkirim → batch filling → drum/batch WIP → batch mixing → lot bahan → pemasok) dan **maju** (lot bahan → semua batch → semua customer).
- `TRC-002` Kemasan (botol, tutup, label, karton) ikut ditelusuri, bukan hanya bahan formula.
- `TRC-003` Relasi ketertelusuran **tidak boleh putus** oleh pemakaian parsial, penggabungan, atau rework.
- `TRC-004` Satu pencarian harus menghasilkan simulasi recall (batch, kuantitas, customer) yang dapat diekspor, dan harus selesai dalam hitungan detik hingga menit pada volume data target.

### 7.6 Transaksi, konkurensi, idempotency

- `TRX-001` Operasi berikut harus **atomik** dalam satu transaksi database: perubahan ledger + proyeksi saldo + perubahan status + catatan riwayat kritis.
- `TRX-002` Setiap aksi yang mengubah stok atau uang membawa **kunci idempotency**. Pengiriman ulang dengan kunci sama menghasilkan hasil yang sama, bukan transaksi kedua. Dilindungi **constraint unik di database**, bukan hanya cache.
- `TRX-003` Dokumen yang sudah *posted* tidak dapat di-post lagi.
- `TRX-004` Setiap baris saldo punya **token konkurensi** (rowversion) atau strategi penguncian yang terdokumentasi. Konflik menghasilkan respons jelas dan aman diulang, bukan data tertimpa diam-diam.
- `TRX-005` Penguncian Redis **tidak cukup** untuk menjaga stok. Kontrol konkurensi stok berada di database.
- `TRX-006` Transaksi eksplisit memakai `IUnitOfWork.BeginTransactionAsync` dan dijelaskan di PR (alasan dan batas atomik).
- `TRX-007` Waktu bisnis diambil dari **server**, disimpan dalam **UTC**, dan ditampilkan dalam zona waktu yang dikonfigurasi (default WIB/Asia-Jakarta). Jangan memercayai jam klien. Tanggal bisnis (tanggal faktur, periode) dipisahkan dari timestamp.

### 7.7 Audit dan tanda tangan elektronik

- `AUD-001` Audit otomatis RyzCore **non-blocking** dan kegagalannya diabaikan; SQL mentah dan stored procedure tidak diaudit otomatis. Ini **tidak cukup** untuk operasi kritis.
- `AUD-002` Operasi kritis (posting stok, perubahan status mutu, rilis QA, persetujuan deviasi, penerbitan dokumen) menulis riwayatnya **di database utama dalam transaksi yang sama**. Audit terpisah tetap berjalan sebagai pelengkap.
- `AUD-003` Langkah kritis memerlukan **tanda tangan elektronik** (identitas, waktu server, makna tanda tangan, dan hash dokumen yang ditandatangani).
- `AUD-004` Data yang sudah final tidak dihapus. Koreksi melalui catatan koreksi yang bisa ditelusuri.
- `AUD-005` Soft delete (`isDeleted`) hanya untuk master/konfigurasi; **tidak** untuk ledger, dokumen terbit, atau catatan batch.

### 7.8 Dokumen, snapshot, dan PDF

- `DOC-001` Saat dokumen **diterbitkan** (SO, DO, invoice, catatan batch), sistem menyimpan **snapshot** data pada saat itu (nama dan alamat customer, harga, versi formula, nomor lot, densitas).
- `DOC-002` Cetak ulang dokumen lama menghasilkan isi yang sama persis. Koreksi = dokumen revisi, bukan menimpa.
- `DOC-003` PDF dirender dari **snapshot** dan **versi template** yang tercatat, bukan dari master data hidup.
- `DOC-004` Render PDF memakai **Playwright for .NET + Chromium** (gratis, Apache-2.0/BSD), berjalan di **worker terpisah** lewat job Hangfire (bukan di request web), dengan konkurensi terbatas dan timeout. Chromium dipasang lewat langkah instalasi browser Playwright dan ikut di artefak deploy. Versi Playwright/Chromium dan font **dikunci**.
- `DOC-009` API PDF Playwright hanya merender. Kebutuhan lain (gabung, tanda air, ekstraksi teks untuk tes) memakai pustaka terpisah yang lolos `DEP-001`. Jangan memakai QuestPDF atau pustaka berlisensi berbayar.
- `DOC-005` Aturan multi-halaman dinyatakan eksplisit: header/footer berulang, nomor halaman "x dari y", header tabel berulang, baris tidak terpotong.
- `DOC-006` Pratinjau diberi tanda air "DRAFT"; hanya dokumen terbit yang bersih dan tersimpan permanen.
- `DOC-007` Data pengguna di-**escape** sebelum masuk HTML, dan renderer **tidak boleh mengakses jaringan** selain aset lokal yang diizinkan.
- `DOC-008` Pengujian PDF membandingkan hasil dengan formulir referensi per halaman (gambar) dan teks. Jangan membandingkan byte PDF.

### 7.9 Label QR

- `LBL-001` Kode QR hanya berisi ID unik. Saldo dan status selalu dibaca dari database sehingga label tidak dicetak ulang saat saldo berubah.
- `LBL-002` Cetak ulang label **tercatat** (siapa, kapan, alasan). Label rusak dinonaktifkan, bukan dihapus.
- `LBL-003` Setiap pemindaian divalidasi server terhadap aturan (status mutu, saldo, masa simpan, kompatibilitas) dan menjawab diterima/ditolak beserta alasan.
- `LBL-004` Input manual pengganti pemindaian hanya dengan alasan tercatat.

### 7.10 File dan penyimpanan dokumen

Saat ini penyimpanan berupa **folder lokal**. Kode harus siap berpindah ke penyimpanan S3-compatible tanpa mengubah logika bisnis.

- `FIL-001` Semua akses file lewat abstraksi `IFileStorage` (kontrak di Application). Tidak ada kode yang menulis langsung ke disk atau ke S3. Implementasi dipilih lewat `Storage:Provider` (`Local` sekarang; S3-compatible kemudian).
- `FIL-002` Implementasi **Local:** root dari konfigurasi (`Storage:Local:RootPath`), **di luar `wwwroot`, di luar repositori, dan masuk `.gitignore`**. Penulisan atomik (tulis ke berkas sementara lalu rename). Izin OS minimum untuk akun layanan.
- `FIL-003` Unduhan **hanya** lewat endpoint API terotorisasi yang memeriksa hak akses ke entitas pemilik lalu men-stream berkas. Tidak ada URL statis publik. Bila penyimpanan S3 dipakai, endpoint yang sama dapat mengembalikan URL bertanda tangan berumur pendek.
- `FIL-004` Nama berkas di penyimpanan berupa ID acak; nama asli disimpan sebagai metadata. Kunci berkas divalidasi dan tidak pernah dirangkai dari input pengguna mentah (cegah path traversal).
- `FIL-005` Metadata di database: kunci, SHA-256, ukuran, tipe konten, pengunggah, entitas pemilik, versi, status pemindaian. Checksum diverifikasi saat unduh dan audit.
- `FIL-006` Dokumen terbit **tidak pernah ditimpa**; revisi = berkas dan versi baru. Berkas terbit dibuat read-only di level penyimpanan bila memungkinkan.
- `FIL-007` Upload: validasi tipe dari isi, batas ukuran, masuk area karantina dan dipindai sebelum dipakai.
- `FIL-008` Operasi lantai produksi (pindai, timbang, posting stok) **tidak bergantung** pada ketersediaan penyimpanan dokumen.
- `FIL-009` Folder penyimpanan masuk rencana backup bersama database; retensi backup mengikuti 7.15. Backup tidak memuat secrets.

### 7.11 Queue dan cache

- `INF-001` Redis **bukan sumber kebenaran**. Hilangnya Redis tidak boleh mengubah data stok, status, atau nomor dokumen.
- `INF-002` Job dibuat melalui **outbox** setelah transaksi commit; semua job **idempoten** (antrean bersifat at-least-once). Job yang menangkap exception wajib memanggil `IErrorLogService` sendiri.
- `INF-003` **Dilarang di-cache:** saldo stok, status mutu, reservasi.
- `INF-004` Jika Redis mati, transaksi inti tetap berjalan dari database; hanya pekerjaan tertunda (PDF, sinkronisasi) yang menumpuk.
- `INF-005` Job tidak bergantung pada Redis: antrean memakai **Hangfire-SQL**, sehingga job commit bersama data (outbox sederhana). Redis hanya untuk cache dan rate limiting; kebijakan eviction cache tidak boleh membuang data yang masih dibutuhkan job.
- `INF-006` Dasbor Hangfire hanya untuk super-admin dan tidak terbuka publik di produksi.
- `INF-007` Cache dan rate limiting bawaan RyzCore bersifat **in-memory**. Sebelum deployment lebih dari satu instance API, pindahkan ke Redis lewat konfigurasi. Saat pengembangan Redis boleh dimatikan (fallback ke memori) tanpa mengubah perilaku bisnis.
- `INF-008` Redis dan SQL Server lokal dijalankan lewat `docker-compose.dev.yml`; kredensial lokal tidak di-commit.

### 7.12 Hak akses dan pemisahan tugas

- `SEC-001` Menu + 3 flag RyzCore tetap dipakai untuk CRUD biasa. **Catatan penting:** `PermissionRules.Can` memetakan semua aksi selain Load dan Delete ke flag `can_add_edit`, sehingga aksi baru yang hanya ditambahkan ke enum otomatis ikut flag itu (grup yang boleh mengubah juga boleh menyetujui). Aksi sensitif karenanya **tidak boleh** hanya menambah enum; ikuti desain 7.12b. [D5]
- `SEC-002` Otorisasi selalu diperiksa **di server**. Menyembunyikan tombol bukan kontrol keamanan.
- `SEC-003` Pemisahan tugas ditegakkan di **service**: pembuat ≠ penyetuju, penimbang ≠ verifikator, produksi ≠ rilis QA, QC ≠ QA.
- `SEC-004` Pembatasan **lingkup data** (mis. formula maklon hanya untuk role tertentu, laporan per unit bisnis) ditegakkan di query service, bukan di UI.
- `SEC-005` Akun individual; tidak ada akun bersama. Aksi kritis tercatat atas nama satu orang.
- `SEC-006` Grup `00` (super-admin) **tidak** mem-bypass pemisahan tugas dan tanda tangan elektronik. Aksi sensitif oleh super-admin tetap tunduk pada `SEC-003` dan tercatat.

#### 7.12b Aksi sensitif (disetujui — D5)

Desain tiga lapis:

1. **Menu terpisah** untuk keputusan penting, memakai pola maker/approver bawaan (mis. `MNT-PARAM-MKR` dan `MNT-PARAM-APR`). QC dan QA memiliki menu persetujuan masing-masing.
2. **`PermissionAction`** (tambahkan kolom action_code pada table `um_group_menu`: grup × menu × **kode aksi sebagai teks**) yang diperiksa `IPermissionService`, tidak bergantung pada tiga flag. Enum di kode menjadi daftar aksi yang valid, sehingga menambah aksi baru **tidak membutuhkan migration**. Ini menyentuh service izin dan migration framework, jadi wajib melalui gerbang bagian 3; `PermissionService` dibaca dahulu sebelum desain final. **Dibangun bertahap:** M1 cukup `Post`, `Reverse`, `Adjust`, `Reprint`, `ManualEntry`; `Verify`, `Release`, `Sign`, dan `ViewConfidential` menyusul saat modulnya ada.
3. **Pemisahan tugas di service** (`SEC-003`) berdasarkan identitas pengguna pada dokumen yang sama.

| Aksi | Arti | Fase |
|---|---|---|
| `Post` | Mengonfirmasi transaksi yang menggerakkan stok atau uang (penerimaan, transfer, DO, invoice) | M1–M2 |
| `Reverse` | Membuat transaksi balik/koreksi | M1 |
| `Adjust` | Penyesuaian stok dan hasil opname | M1 |
| `Reprint` | Cetak ulang label atau dokumen terbit (tercatat) | M1 |
| `ManualEntry` | Input manual pengganti pindai (tercatat, beralasan) | M1 |
| `Verify` | Verifikasi kedua (timbang, line clearance) | M2 |
| `ViewConfidential` | Melihat data rahasia (formula maklon, gaji) | M2 / M6 |
| `Release` | Keputusan mutu: Lolos, Tolak, Hold, dan Rilis QA (QC dan QA punya grant terpisah) | M3 |
| `Sign` | Tanda tangan elektronik; wajib **autentikasi ulang** (step-up), bukan sekadar izin | M3 |

`Approve`, `Reject`, `Submit`, dan aksi bawaan lain tetap seperti RyzCore. Pasangan yang **tidak boleh dilakukan pengguna yang sama pada dokumen yang sama:**

- buat ≠ setujui;
- timbang ≠ `Verify`;
- produksi/filling ≠ `Release`;
- persetujuan QC ≠ rilis QA;
- `Adjust` selalu membutuhkan persetujuan kedua;
- `Reverse` atas transaksi yang diposting sendiri membutuhkan persetujuan orang lain.

### 7.13 Delivery, Sales Order, dan Invoice

- `DLV-001` Pengurangan stok hanya terjadi **sekali**, saat **DO** dikonfirmasi. Mengaitkan DO ke SO bukan transaksi stok.
- `DLV-002` DO dapat dibuat **sebelum SO**. DO berstatus "belum terkait SO" muncul di daftar kerja sampai dikaitkan. Pengaitan memeriksa produk, customer, dan kuantitas tidak melebihi pesanan.
- `DLV-003` Pada tiap baris SO: dipesan, terkirim, tertagih, dan sisa adalah **hasil hitung** dari DO dan invoice yang terkait.
- `DLV-004` Invoice parsial mengacu ke baris DO/SO sehingga satu pengiriman tidak dapat ditagih dua kali.
- `DLV-005` Hanya stok berstatus **Rilis** yang dapat dialokasikan dan dikirim.

### 7.14 Maklon vs produk sendiri

- `MKL-001` Stok punya atribut **kepemilikan**. Bahan milik customer maklon tidak boleh dipakai untuk order lain.
- `MKL-002` Alur dan dokumen SO maklon (jasa) berbeda dari produk sendiri (barang); dampak akuntansi dan pajak dipisahkan.
- `MKL-003` Akses formula customer maklon dibatasi (lihat `SEC-004`).

### 7.15 Retensi data

Default ini **disetujui** (D4) tetapi **wajib dikonfirmasi QA/regulatory dan Finance sebelum go-live**; ini bukan nasihat hukum. Dasar yang sudah diverifikasi: UU KUP Pasal 28 ayat (11) dan UU 8/1997 tentang Dokumen Perusahaan Pasal 11 mewajibkan penyimpanan buku, catatan, dan dokumen dasar pembukuan (termasuk data elektronik) selama **10 tahun**, dihitung dari akhir tahun buku untuk dokumen perusahaan. UU KUP juga menyebut penyimpanan di Indonesia. Aturan retensi **catatan batch** menurut kategori produk (kosmetik, obat, pangan) **belum diverifikasi**; konfirmasikan ke QA/regulatory (D4).

| Kelas | Contoh | Retensi default (usulan) | Pemicu |
|---|---|---|---|
| 1. Keuangan dan bukti pembukuan | Invoice, AR/AP, pembayaran, jurnal, PO dan penerimaan sebagai bukti, payroll sebagai bukti pembukuan | **10 tahun** | Akhir tahun buku |
| 2. Catatan batch dan mutu | Catatan batch, timbang, mixing, filling, packing, hasil QC, rilis QA, deviasi, CAPA, komplain, tanda tangan elektronik | **10 tahun**, dan tidak kurang dari **tanggal kedaluwarsa produk + 1 tahun** | Rilis atau penutupan batch |
| 3. Ledger stok dan ketertelusuran | Ledger, relasi induk-anak, label | Sama dengan kelas 2; ledger juga mendasari nilai persediaan (kelas 1) | Rilis batch |
| 4. Lampiran | CoA, sertifikat, foto | Mengikuti rekaman induknya | Induk |
| 5. Audit trail dan riwayat kritis | Audit data, riwayat status | Mengikuti rekaman yang diaudit (≥ 10 tahun) | Induk |
| 6. Log operasional | Log error, log aktivitas API | 12 bulan | Tanggal log |
| 7. Master data | Pelanggan, pemasok, item, versi formula | Selama masih dirujuk transaksi; versi formula yang pernah dipakai mengikuti kelas 2 | Referensi terakhir |
| 8. Data karyawan (HR) | Profil, absensi | **Belum ditetapkan**; konfirmasi bersama konsultan hukum (termasuk perlindungan data pribadi) | — |
| 9. Data sementara | Pratinjau/DRAFT PDF, ekspor sementara, berkas karantina yang ditolak | 30 hari | Tanggal dibuat |
| 10. Riwayat job dan cache | Riwayat job Hangfire; Redis | Job 30 hari; Redis sementara (tidak dihitung retensi) | — |

- `RET-001` Retensi dikonfigurasi **per kelas lewat parameter maintenance** (usulan tabel `rf_adm_retention_policy`; nama final di SRS), bukan angka di kode.
- `RET-002` Dilarang menghapus fisik data sebelum masa retensi berakhir. Setelah berakhir, penghapusan atau anonimisasi hanya lewat job terjadwal yang disetujui, tercatat, dan dapat diaudit.
- `RET-003` **Legal hold:** data yang terkait investigasi, recall, komplain terbuka, pemeriksaan pajak, atau sengketa tidak boleh dihapus walau masa retensinya habis.
- `RET-004` Usulan hot/cold: data aktif 2 tahun di database utama, selebihnya diarsipkan. Arsip tetap dapat dicari dan dicetak ulang identik (snapshot), dan tidak boleh memutus ketertelusuran (`TRC-003`).
- `RET-005` Backup berretensi sendiri (usulan: harian 35 hari, bulanan 12 bulan, tahunan sesuai kelas 1–2) dan **uji pemulihan berkala**.
- `RET-006` Catatan keuangan wajib disimpan di Indonesia. Ini memengaruhi keputusan hosting (D6) dan penyimpanan objek (D10).
- `RET-007` Perubahan angka retensi memerlukan persetujuan QA/Finance dan supervisor, serta tercatat.
- `RET-008` Data karyawan (kelas 8) **tidak dihapus otomatis** sampai aturannya ditetapkan bersama konsultan hukum.

### 7.16 Kesiapan produksi dan dependensi

Pengembangan saat ini hanya lokal, tetapi kode harus bisa di-hosting ke produksi tanpa penulisan ulang.

- `PRD-001` Konfigurasi berlapis: `appsettings.json` (tanpa secrets) → `appsettings.{Environment}.json` → variabel lingkungan/secrets. Tidak ada nilai produksi di repositori.
- `PRD-002` Migration dan seed otomatis saat startup hanya di Development. Produksi memakai langkah migrasi yang dijalankan sengaja dan terkontrol.
- `PRD-003` Validasi konfigurasi saat startup (**fail fast**): tolak placeholder (`__JWT_SECRET__`), secret terlalu pendek, connection string kosong, dan CORS wildcard di produksi.
- `PRD-004` Siap di belakang reverse proxy: forwarded headers, HTTPS/HSTS, CORS dari `Cors:AllowedOrigins`.
- `PRD-005` Health check (liveness dan readiness: database, Redis, storage, Hangfire) dan logging terstruktur tanpa data sensitif.
- `PRD-006` Dockerfile untuk API dan Web; `docker-compose.dev.yml` hanya untuk pengembangan. Image produksi menyertakan Chromium Playwright (`DOC-004`).
- `PRD-007` Semua nilai lingkungan (SQL, Redis, storage, URL publik, zona waktu, retensi) lewat konfigurasi. Tidak ada hardcode host, port, atau path.
- `PRD-008` Fasilitas khusus pengembangan (bypass sertifikat, Swagger terbuka, dasbor Hangfire, CORS longgar) hanya aktif di Development.
- `PRD-009` Runbook disiapkan sebelum M1 selesai: deploy, migrasi, rollback, backup/restore, rotasi secrets.
- `DEP-001` Dependensi baru wajib dicek **lisensinya**. Utamakan lisensi permisif (MIT, Apache-2.0, BSD). Hindari lisensi berbayar atau berbasis pendapatan/jenis perusahaan. Catat di `docs/dependencies.md` (nama, versi, lisensi, alasan); versi dikunci.
- `DEP-002` **Awal M1:** satu PR terkontrol menghapus QuestPDF dari solusi hasil generate (setelah dipastikan tidak ada fitur yang bergantung padanya) dan mengganti ekspor PDF generik dengan template HTML via Playwright. Fitur baru tidak boleh memakainya sebelum itu.
- `DEP-003` **Sebelum M1 selesai:** audit lisensi **seluruh paket** hasil generate (termasuk Hangfire, ekspor Excel, MudBlazor, dan paket transitif utama) dan catat hasilnya di `docs/dependencies.md`.

### 7.17 Bahasa dan lokalisasi

- `I18N-001` Bahasa UI default **Bahasa Indonesia** (D9).
- `I18N-002` Semua teks yang tampil ke pengguna (label, pesan, tombol, judul) berada di **resource file**; tidak ada string yang ditulis langsung di halaman Razor atau service. Teks bawaan RyzCore diperiksa dan diterjemahkan sebagai bagian dari M1. **Catatan RyzCore 0.1.4:** UI menyediakan `LanguageService` (default `en`, tombol EN/ID) dan katalog `UiStrings`; teks Kulla ditambahkan ke katalog itu dan bahasa default diubah ke `id` lewat proposal (`TASKS.md` P2-01), bukan memakai resource file terpisah.
- `I18N-003` Respons API yang bisa ditindaklanjuti klien membawa **kode kesalahan yang stabil**; pesan ditampilkan dari resource sesuai bahasa.
- `I18N-004` Template PDF memiliki pengaturan **bahasa per dokumen/customer** (customer maklon luar negeri dapat membutuhkan bahasa Inggris). Bahasa dokumen tercatat di snapshot (`DOC-001`).
- `I18N-005` Format angka dan tanggal mengikuti budaya yang dikonfigurasi (default `id-ID`); **penyimpanan dan API tetap invariant** (angka desimal berformat baku, waktu UTC).

### 7.18 Ekspor data keuangan (pengganti integrasi akuntansi)

Software akuntansi belum ditentukan, sehingga **tidak ada integrasi**. Data keuangan keluar dari Kulla lewat ekspor berkas.

- `EXP-001` Format ekspor: **Excel (XLSX)** atau **CSV berdelimiter pipa (`|`)**, UTF-8, dengan pengaturan header, pemisah desimal, dan format tanggal per templat.
- `EXP-002` Templat ekspor **dikonfigurasi** (`rf_doc_export_template`): urutan kolom, sumber field, dan judul dapat diubah tanpa perubahan kode.
- `EXP-003` Setiap ekspor tercatat (`tb_doc_export`): periode, jumlah baris, **total kontrol**, checksum berkas, pelaku, dan waktu. Ekspor ulang menggantikan ekspor sebelumnya dan terlihat sebagai pengganti.
- `EXP-004` Setiap dokumen yang diekspor ditandai (`tb_doc_export_item`) sehingga dapat dijawab "sudah diekspor atau belum".
- `EXP-005` Ekspor tidak mengubah dokumen dan tidak membatalkan transaksi operasional bila gagal; ekspor dapat diulang tanpa duplikasi.
- `EXP-006` Pengganti rekonsiliasi: laporan **status ekspor dan total kontrol** per periode. Dokumen yang sudah diekspor dikoreksi lewat dokumen koreksi (nota kredit/debit), bukan dengan mengubah dokumen asal.
- `EXP-007` Satu pemilik per data: Kulla memegang dokumen operasional (PO, penerimaan, stok, SO, DO, invoice, pembayaran). Kulla tidak membangun buku besar, COA, atau pelaporan pajak.
- `EXP-008` Penguncian periode dikelola lokal (`tb_fin_period`) karena tidak ada sumber status periode dari akuntansi.

### 7.19 Aturan HRIS

Berlaku untuk modul HRIS (M6). Logika bisnis diambil dari modul HRIS PhoenixERP dan disesuaikan; kode Phoenix tidak disalin (bagian 10).

- `HRS-001` Saldo cuti adalah **hasil hitung dari buku besar cuti** yang tidak dapat diubah. Tabel saldo adalah proyeksi yang hanya diubah oleh layanan posting cuti dalam transaksi yang sama (`DB-003`).
- `HRS-002` Saldo cuti **tidak boleh negatif** untuk jenis cuti yang mengurangi saldo. Kekurangan saldo berarti pengajuan ditolak, bukan sisa hari yang diabaikan.
- `HRS-003` Payroll berstatus **Disetujui** tidak dapat diubah. Koreksi lewat penyesuaian di periode berikutnya.
- `HRS-004` Profil gaji **berversi menurut tanggal efektif** dan tidak boleh tumpang tindih. Payroll memakai profil yang berlaku pada periode tersebut.
- `HRS-005` Data pribadi dan gaji hanya terlihat oleh `VIEW_CONFIDENTIAL`, dibatasi di server (`SEC-004`). Daftar hanya menampilkan data minimal. Perlindungan: **enkripsi database dan masking di aplikasi**; tidak ada enkripsi kolom.
- `HRS-006` Karyawan **tidak dihapus**. Terminasi menonaktifkan karyawan dan akun penggunanya (`RET-008`).
- `HRS-007` Hasil payroll disimpan sebagai **baris komponen**, bukan kolom tetap per komponen.
- `HRS-008` Log absensi mentah **tidak diubah**. Koreksi berupa log manual beralasan lalu rekap dihitung ulang; rekap terkunci setelah payroll periode itu diproses. Sumber log hanya **impor berkas** dan input manual beralasan; tidak ada perangkat atau aplikasi mobile pada tahap ini.
- `HRS-009` **Pajak penghasilan tidak dihitung** di Kulla. Payroll hanya mencatat dan mengekspor; nilai pajak dimasukkan atau diimpor sebagai komponen manual dan ikut diekspor (`EXP-001`). Potongan jaminan sosial hanya memakai aturan persentase berbatas yang dikonfigurasi, bila dipakai.
- `HRS-010` **Kualifikasi personel adalah syarat.** Aksi produksi dan mutu yang tercantum di `rf_hris_qualification_requirement` (timbang, verifikasi, langkah mixing, filling, packing, input dan approval hasil uji, Rilis QA, verifikasi line clearance) ditolak **di server** bila personel tidak memiliki kualifikasi aktif. Tidak ada bypass, termasuk super-admin (`SEC-006`). Setiap penolakan tercatat. Pemeriksaan hanya lewat `QualificationService.Require`.
- `HRS-011` **Lembur dibayar lewat payroll** dan hanya diproses sekali. Tidak ada konversi menjadi hari libur pengganti.

### 7.20 Aturan operasional hasil keputusan

Aturan berikut berasal dari keputusan 24 November 2026 dan berlaku bersama aturan modul lain.

**Produksi**
- `MFG-001` **Start** terjadi pada tindakan sah pertama setelah line clearance terverifikasi; **Finish** pada konfirmasi hasil aktual. Waktu dari server (`TRX-007`).
- `MFG-002` Input bobot **manual adalah jalur normal**; alasan per input tidak wajib. Bahan kritis (`is_critical`) **wajib diverifikasi orang kedua**. Integrasi timbangan adalah fase lanjut.
- `MFG-003` Batch produk jadi memiliki **nomor sendiri yang diturunkan dari nomor batch bulk** (bulk utama + urutan filling). Satu bulk dapat menghasilkan banyak batch produk jadi, dan hubungannya tercatat di `tb_mfg_batch_consumption`.

**Pengadaan dan gudang**
- `PRC-001` Pemasok berstatus `BLOCKED` tidak dapat dipakai pada PO; `CONDITIONAL` memberi peringatan.

**Delivery**
- `DLV-006` DO tanpa SO memiliki batas waktu pengaitan **default 14 hari**, dapat dikonfigurasi lewat `rf_adm_setting`. Satu DO boleh dikaitkan ke beberapa SO **dengan persetujuan**.
- `DLV-007` Toleransi kelebihan kirim ditetapkan **per customer**, default 0 (`rf_sls_customer.over_delivery_tolerance_pct`).

**Finance**
- `FIN-001` Produk sendiri ditagih **per pengiriman**; maklon **per termin** (`tb_sls_order_termin`), dan uang muka berupa termin tipe `ADVANCE`. **Faktur pajak berada di luar Kulla.**
- `FIN-002` **IDR saja.** PPN **dicatat** per baris dengan kode pajak dan tarif; Kulla tidak menerbitkan faktur pajak atau melapor pajak. Diskon penjualan di luar lingkup awal.
- `FIN-003` **Clearance** pembayaran ditandai **manual** oleh Finance dengan tanggal clear.
- `FIN-004` Batas kredit customer hanya **peringatan** pada SO dan DO, bukan blokir.
- `FIN-005` Templat ekspor bersifat generik; kolomnya disusun Finance lewat menu (`rf_doc_export_template`).

**Administrasi dan dokumen**
- `ADM-001` Aturan persetujuan (`rf_adm_approval_rule`) dan pemetaan kualifikasi (`rf_hris_qualification_requirement`) **diisi lewat menu** oleh pengguna yang diberi hak akses menu itu (maker-checker). Tanpa aturan persetujuan berlaku **default satu tingkat** ke grup penyetuju yang ditetapkan per jenis dokumen; dokumen tanpa grup penyetuju tidak dapat diajukan.
- `ADM-002` Penomoran **tanpa celah** untuk `INV`, `DO`, `SPK`, dan `GRN` (`rf_doc_type.allow_gap = 0`).
- `ADM-003` M1 memakai kata sandi dengan kebijakan dan **autentikasi ulang saat tanda tangan**; MFA ditunda.
- `INF-009` **Baseline deployment:** satu server dengan Docker Compose (aplikasi API, Blazor, SQL Server, Redis, worker PDF), backup harian terenkripsi ke lokasi kedua di Indonesia, pemulihan diuji berkala. Tidak ada multi-instance pada fase ini. `PRD-001` s.d. `PRD-009` tetap berlaku.
- `LBL-005` Label dicetak dari **PDF lewat browser** ke printer thermal biasa. Tiga ukuran: **Besar 100×150 mm** (drum, IBC, palet), **Sedang 100×70 mm** (karton, wadah tertimbang), **Kecil 60×40 mm** (lokasi, wadah kecil). Label memuat QR (`LBL-001`) dan data statis (item, lot atau batch, nominal, kedaluwarsa); **status mutu tidak dicetak di label QR** karena berubah. Status ditandai **stiker status berwarna terpisah** yang dicetak saat keputusan mutu.
- `FIN-006` PPN dihitung otomatis dari tarif `rf_fin_tax_code` per baris, dibulatkan per baris (`UNT-007`), dicatat, dan tidak diedit manual. Tidak ada tarif yang ditulis di kode.
- `PRC-002` PO tanpa PR **diizinkan** dengan alasan tercatat dan persetujuan; dapat dimatikan lewat `rf_adm_setting` (`PRC.ALLOW_PO_WITHOUT_PR`, default 1).
- `ADM-004` Seed awal aturan persetujuan: **satu tingkat** per jenis dokumen ke grup "Manajer <departemen>" (Sales untuk SO, Purchasing untuk PR dan PO, Produksi untuk SPK, Gudang untuk penyesuaian stok, QA untuk Rilis, Finance untuk invoice dan pembayaran). Anggota grup ditetapkan admin; ambang diisi kemudian lewat menu (`ADM-001`).
- `MIG-001` Data awal masuk lewat **templat impor Excel** (item, pemasok, customer, lokasi, daftar harga, karyawan) dengan alat impor generik: validasi baris, penolakan baris yang dapat diunduh, checksum berkas, idempoten. Formula diinput lewat UI. Stok lewat opname penuh (`STK-009`).
- `DOC-010` Selama formulir resmi belum ada, dokumen memakai **formulir sederhana bertata letak standar** (templat berversi). Formulir resmi menggantikannya lewat versi templat baru tanpa mengubah data. Rancangan 15 dokumen ada di `DOCUMENT_FORMS.md`.

### 7.21 Workspace, Carousel, dan Multi-Tab
- WSP-001 Halaman Workspace menampilkan modul berbentuk Carousel (icon dan label) dengan animasi transisi yang halus.
- WSP-002 Modul yang ditampilkan hanya modul yang terdaftar di um_group_module untuk group id user tersebut. Bila user tidak memiliki satu modul pun, Workspace menampilkan **empty state** «Belum ada modul yang ditugaskan», bukan carousel kosong.
- WSP-003 Modul SET (Setting) dilarang dimasukkan ke dalam mapping um_group_module. Akses ke modul SET hanya diizinkan jika user memiliki group_id = 00 di database.
- WSP-004 Keamanan API (Direct URL): Meskipun icon disembunyikan di UI, jika user mengetik URL modul secara manual (misal: /finance/dashboard) dan ia tidak punya hak akses, API wajib mengembalikan 403 Forbidden dengan kode kesalahan stabil (`MODULE_ACCESS_DENIED`, `MODULE_ACCESS_REVOKED`, `MODULE_NOT_FOUND`). Frontend menampilkan dialog «Akses ditolak» lalu mengarahkan user kembali ke /workspace; dilarang halaman putih atau galat mentah.
- WSP-005 State Sesi: Saat login, token disimpan agar bisa dibaca lintas tab. Saat user menekan "Log Out" di tab mana pun, semua tab harus mendeteksi logout tersebut (misalnya melalui event storage pada LocalStorage) dan menghapus sesi. Log Out wajib lewat **dialog konfirmasi** yang menyatakan sesi berakhir di semua tab.
- WSP-006 Filter Sidebar: Sidebar di dalam modul hanya boleh menampilkan menu yang memiliki module_id yang sesuai dengan modul yang sedang aktif, dengan indikator modul aktif pada header sidebar.
- WSP-007 Kartu modul adalah **tautan** (`<a href="/{moduleCode}/dashboard" target="_blank" rel="noopener">`) yang dapat difokuskan dan diakses papan ketik, bukan `div onclick` dan bukan `NavigationManager`. Selama daftar modul memuat, tampilkan skeleton dengan `aria-live="polite"`.
- WSP-008 Status mutu memakai **lima lencana berbeda** (Karantina, Lolos, Ditahan, Ditolak, Rilis); **Hold dan Ditolak wajib berbeda warna dan ikon**; warna harus sama dengan stiker status fisik (`LBL-005`).
- WSP-009 Seluruh token visual, komponen Workspace, dan aturan aksesibilitas mengikuti `DESIGN_SYSTEM.md`: palet tunggal `kulla` dengan dua mode lewat `data-theme-mode`, tanpa palet per halaman.



## 8. Modul dan urutan milestone

| Milestone | Isi | Catatan |
|---|---|---|
| **M1 Fondasi** | Administrasi, master data, buku besar stok, label QR, mesin dokumen, `IFileStorage` (Local), konfigurasi retensi, izin aksi sensitif (D5), baseline kesiapan produksi (7.16), resource bahasa (7.17), penghapusan QuestPDF dan audit lisensi (`DEP-002`, `DEP-003`) | Semua modul bersandar di sini; jangan membangun modul bisnis sebelum konvensi bagian 7 siap |
| **M2 Bahan & produksi inti** | Procurement dan gudang (PR, PO, penerimaan parsial, karantina), formula/BOM berversi, SPK, timbang, mixing, WIP, QC bahan masuk (minimal), **HRIS minimal: karyawan, pelatihan, dan kualifikasi personel sebagai syarat aksi (`HRS-010`)** | Sumber risiko terbesar |
| **M3 Mutu & penyelesaian produk** | Quality (QC/QA, Deviasi, CAPA, komplain), filling, packing, rilis QA | |
| **M4 Komersial** | Sales Order, Delivery (parsial, DO sebelum SO), invoice parsial | |
| **M5 Keuangan & ekspor** | Invoice parsial, AR/AP, pembayaran, clearance, ekspor Excel/CSV berpipa, penguncian periode, pengeluaran operasional | Tidak bergantung software akuntansi |
| **M6 HRIS** | Data karyawan lengkap dan kontrak, jadwal dan impor absensi, cuti, lembur, payroll (catat dan ekspor), pinjaman, sanksi, terminasi | Bisa menyusul |

Agent tidak mengerjakan milestone di luar yang sedang disetujui.

## 9. Menyusun fitur baru

Gunakan urutan `adding-a-feature.md` dari skill RyzCore. Tambahan Kulla untuk fitur yang menyentuh stok, mutu, atau uang:

1. Nyatakan **batas atomik** transaksi dan strategi konkurensi di usulan.
2. Nyatakan **kunci idempotency** aksi tersebut.
3. Nyatakan **efek pada ledger, saldo, status mutu, dan ketertelusuran**.
4. Daftarkan aturan yang ditegakkan dengan ID (mis. `STK-004`, `QLT-002`).
5. Sertakan **skenario uji wajib** (bagian 11).
6. Jika fitur menghasilkan dokumen: nyatakan snapshot, template, dan versinya.

## 10. PhoenixERPWebApp sebagai referensi logika

Repositori: `https://github.com/rayzaisra/PhoenixERPWebApp` — **hanya baca**.

Phoenix adalah ERP Finance, HRIS, dan Project Management berbasis **.NET Core 2.x**. Ia **bukan ERP manufaktur** dan **bukan basis kode**. Fungsinya: bila ada tugas yang mirip dan belum dicakup RyzCore, agent mengambil **logika bisnis**-nya, lalu mengimplementasikannya ulang dengan konvensi RyzCore dan aturan bagian 7.

### 10.1 Kapan dipakai

Gunakan saat tugas menyangkut proses yang sudah ada di Phoenix, dan tidak ada padanannya di RyzCore. Jangan dipakai untuk proses manufaktur inti (formula, timbang, mixing, WIP, QC/QA, rilis, ketertelusuran): di sana Phoenix tidak punya apa-apa.

### 10.2 Peta referensi

Jalur relatif terhadap repositori Phoenix.

| Kebutuhan Kulla | Lihat di Phoenix |
|---|---|
| PR → RFQ → PO → penerimaan → retur | `Phoenix.Data/Services/Finance/Transaction/` (`PurchaseRequestService`, `RequestForQuotationService`, `PurchaseOrderService`, `InventoryGoodsReceiptService`, `InventoryGoodsReturnServices`) |
| Invoice, AR/AP, aging | `.../Transaction/` (`InvoiceClientService`, `AccountReceiveableService`, `AccountPayableAgingService`) |
| Kas, bank, petty cash, rekonsiliasi | `.../Transaction/` (`BankPaymentService`, `BankReceivedService`, `PettyCashService`, `ReconcileService`) |
| Jurnal dan pemetaan akun | `.../Transaction/JournalEntryService`, `.../MasterData/` (`MappingJurnalService`, `MapCoaTransaksiService`, `ChartOfAccountService`, `FinancePeriodService`) |
| Alur persetujuan bertingkat, delegasi | `Phoenix.Data/Services/Um/` (`ManageTemplateApprovalService`, `ManageConditionalApprovalService`, `DoaService`) dan `PrivilegeAttributes/GlobalFunctionApproval.cs` |
| Aturan akses data (unit bisnis, atasan langsung) | `Dokumentasi/NAVA.txt` |
| HR: absensi, cuti, lembur, payroll | `Phoenix.Data/Services/HrisNew/Transaction/` (`Attendance`, `Leave`, `OverTime`, `Payroll`) |
| COA dan proses bisnis | `Dokumentasi/` (`COA 2017.xlsx`, diagram arsitektur dan proses) |

### 10.2b Prosedur memakai referensi

1. **Minta dan baca** file yang relevan; jangan menebak isinya dari nama.
2. Tulis **ringkasan aturan bisnis**: masukan, status dan transisi, validasi, efek jurnal/stok, siapa menyetujui.
3. Pisahkan: *dipertahankan*, *diubah*, dan *tidak dipakai* (beserta alasan).
4. Terjemahkan ke lapisan RyzCore dan aturan bagian 7, lalu ajukan lewat gerbang bagian 3.
5. Cantumkan **jalur file Phoenix** yang dijadikan acuan di deskripsi PR.

### 10.3 Yang tidak boleh dibawa dari Phoenix

- **Kode apa adanya.** Targetnya .NET Core 2.x, EF Core 2.1, Kendo/Telerik, jQuery; tidak kompatibel dengan arsitektur .NET 10 dan Blazor.
- **Kredensial, string koneksi, alamat server.** Repositori itu memuat konfigurasi sensitif di `appsettings*.json`. Jangan disalin, jangan dikutip, dan laporkan ke supervisor jika masih aktif.
- **Pola yang bertentangan dengan bagian 7:**
  - saldo stok dihitung dengan menjumlahkan baris detail, tanpa ledger;
  - tanpa rowversion atau idempotency;
  - transaksi dan `SaveChanges` tersebar tanpa batas atomik yang seragam;
  - logika di stored procedure yang tidak diaudit atau tidak diuji;
  - CORS longgar (`AllowAll`);
  - upload ke `wwwroot`;
  - soft delete sebagai satu-satunya jejak.
- **Konvensi penamaan Phoenix** (PascalCase, skema `fn`, dan sebagainya). Kulla memakai konvensi RyzCore.

## 11. Pengujian dan Definition of Done

### 11.1 Skenario uji wajib (fitur yang menyentuh stok/mutu/uang)

- Pemakaian parsial berulang dari satu drum, dan saldo akhir tepat.
- **Dua pengguna serentak** memakai stok yang sama; tidak ada stok negatif atau pemakaian ganda.
- **Pengiriman ulang** request yang sama (kunci idempotency sama) tidak membuat transaksi kedua.
- Operasi ditolak untuk bahan non-Lolos, WIP tidak kompatibel, WIP/bahan kedaluwarsa, dan produk tanpa Rilis QA.
- Pemisahan tugas: penyetuju yang sama dengan pembuat ditolak.
- Konversi satuan dan densitas, termasuk pembulatan di batas.
- Ketertelusuran maju dan mundur tidak putus setelah parsial, penggabungan, dan rework.
- Dokumen lama dicetak ulang identik setelah master data berubah.
- Kegagalan di tengah transaksi: tidak ada ledger setengah jadi.
- Pengguna dengan `can_add_edit` **tidak** dapat melakukan `Release`, `Post`, atau `Sign` tanpa grant aksi; super-admin tidak mem-bypass pemisahan tugas (`SEC-006`).
- Job yang dijalankan dua kali (retry) tidak menggandakan efek (`INF-002`).
- `IFileStorage`: path traversal ditolak, berkas terbit tidak dapat ditimpa, checksum diverifikasi, unduhan tanpa hak akses ditolak.
- Data di dalam masa retensi atau legal hold tidak dapat dihapus fisik oleh job apa pun (`RET-002`, `RET-003`).
- Startup produksi **gagal** bila konfigurasi memuat placeholder, secret pendek, atau CORS wildcard (`PRD-003`).
- Pembagian nilai (invoice parsial, skala formula) selalu berjumlah sama dengan total; pembulatan `AwayFromZero` benar di batas (`UNT-007`, `UNT-008`).
- Pemeriksaan resource bahasa: tidak ada teks UI yang ditulis langsung, dan kunci yang hilang terdeteksi (`I18N-002`).
- Pemindaian dependensi: tidak ada QuestPDF atau paket berlisensi terlarang di solusi (`DEP-001`, `DEP-002`).
- Login berhasil diarahkan ke /workspace, bukan /dashboard.
- User biasa tidak melihat icon modul SET di carousel, dan mendapatkan error 403 jika memaksa akses via URL.
- User hanya melihat modul yang di-assign ke group_id-nya di tabel um_group_module.
- Klik modul di carousel membuka tab browser baru dan langsung masuk ke dashboard modul tanpa diminta login ulang.
- Logout di satu tab, menghapus sesi di tab browser lainnya dan kembali ke halaman login. Contoh case lainnya yang harus diuji yaitu tentang single sign on : dimana jika user membuka halaman login pada browser atau tab baru, kemudian memasukkan user name dan password yang sudah digunakan sebelumnya, maka halaman workspace yang lama akan terlogout kembali lagi ke halaman login awal, dan workspace akan terbentuk pada browser atau tab yang baru. 

### 11.2 Definition of Done

Sebuah tugas selesai bila **semuanya** terpenuhi:

- [ ] Usulan disetujui dan implementasi sesuai usulan.
- [ ] Build seluruh solusi berhasil (dijalankan, bukan diasumsikan).
- [ ] Migration baru diterapkan pada database sekali pakai; database utama dan audit diperiksa terpisah.
- [ ] Tes otomatis ditambahkan; perbaikan bug **disertai tes regresi**.
- [ ] Aturan bernomor yang relevan tercantum di PR dan tertutup oleh tes.
- [ ] Otorisasi server dan `PermissionGate` di UI terpasang.
- [ ] Tidak ada secrets, `bin/`, `obj/`, database, atau log pada commit.
- [ ] Dependensi baru (jika ada) sudah dicek lisensinya dan dicatat di `docs/dependencies.md`.
- [ ] Teks UI baru ada di resource file.
- [ ] Dokumentasi diperbarui (SRS, catatan perubahan, dan AGENTS.md bila aturan berubah).
- [ ] Review kode oleh supervisor/reviewer.

Jika tidak dapat menjalankan build, database, atau tes (kunci proses, perangkat, akses), **katakan secara eksplisit**. Jangan mengklaim berhasil.

## 12. Keamanan dan secrets

- `SEC-101` Tidak ada secrets di kode sumber atau `appsettings` yang ter-commit. Gunakan user-secrets, variabel lingkungan, atau pengelola secrets.
- `SEC-102` `Jwt:Secret` minimal 64 byte acak. Jangan membiarkan placeholder `__JWT_SECRET__`.
- `SEC-103` Kata sandi admin awal diganti pada login pertama. Gunakan SQL login dengan hak minimum.
- `SEC-104` Kredensial penyimpanan berhak minimum dan dirotasi: akun layanan dengan izin folder minimum untuk `Local`; token satu bucket dengan fungsi minimum bila S3-compatible dipakai.
- `SEC-105` CORS produksi hanya `Cors:AllowedOrigins` yang dikonfigurasi.
- `SEC-106` Jangan mencatat atau mengaudit password, token, secret, dan isi email.
- `SEC-107` Endpoint lookup/dropdown tidak boleh membuka data admin atau data lintas lingkup akses.

## 13. Git, review, dan dokumentasi

- Satu PR = satu perubahan koheren, mengacu milestone dan nomor aturan.
- Deskripsi PR memuat: tujuan, peta alur, file berubah, migration, dampak stok/mutu, bukti tes, dan jalur referensi Phoenix (jika ada).
- Jangan meng-commit `bin/`, `obj/`, hasil build, database, log, laporan bug, atau berkas kredensial.
- Perubahan aturan di file ini lewat PR tersendiri dan persetujuan supervisor.
- Identifier kode dan pesan commit dalam bahasa Inggris. Dokumen kebutuhan dalam bahasa Indonesia dengan istilah teknis dipertahankan.

## 14. Berhenti dan tanyakan jika

- Tugas bertentangan dengan file ini atau skill RyzCore.
- Perubahan akan mengubah route publik, bentuk JSON, skema yang sudah diterapkan, semantik persetujuan, atau transaksi yang sudah ada.
- Menyentuh keputusan **[TERBUKA]** (bagian 4.2).
- Ada ambiguitas pada aturan stok, mutu, atau uang.
- Perlu membuat tabel/kolom/endpoint yang tidak ada padanannya di kode yang ada.
- Menemukan secrets atau data sensitif di repositori.
- Build, migration, atau tes tidak dapat dijalankan.

## 15. Glosarium

| Istilah | Arti di Kulla |
|---|---|
| **Lot** | Kelompok bahan baku dari pemasok dengan nomor lot yang sama |
| **Batch** | Hasil satu proses produksi (mixing/filling) dengan nomor batch sendiri |
| **WIP** | Bahan setengah jadi (bulk) yang dapat disimpan dan dipakai lintas proyek/merek yang kompatibel |
| **Drum / wadah** | Unit fisik penyimpan bahan atau WIP, berlabel QR unik |
| **Karantina** | Status awal bahan/WIP/produk sebelum keputusan mutu |
| **Hold** | Penahanan oleh QC/QA; tidak boleh dipakai atau dikirim |
| **Rilis** | Keputusan QA bahwa produk jadi boleh dikirim |
| **Reservasi** | Pencadangan stok untuk perintah kerja atau DO tanpa mengubah stok fisik |
| **Ledger stok** | Catatan mutasi stok yang tak berubah; sumber semua saldo |
| **Snapshot** | Salinan data pada saat dokumen terbit; menjamin cetak ulang identik |
| **Maker-checker** | Pola persetujuan dua pihak bawaan RyzCore |
| **SPK** | Surat perintah kerja produksi |
| **DO / SO** | Delivery Order / Sales Order |
| **Maklon** | Produksi atas nama dan/atau bahan milik customer |
| **OOS** | Out of Specification: hasil uji di luar batas spesifikasi |
| **CAPA** | Corrective and Preventive Action |
| **FEFO** | First Expired, First Out |
| **ALCOA+** | Prinsip integritas data: attributable, legible, contemporaneous, original, accurate, plus complete, consistent, enduring, available |
