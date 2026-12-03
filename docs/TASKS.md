# TASKS — Rencana Kerja Bertahap Kulla ERP Manufacturing

> Status: **DRAFT v0.2** (1 Desember 2026). Dasar: PRD v0.4, `TECH_DESIGN.md` v0.5, `API_CONTRACT.md`, `DOCUMENT_FORMS.md`, AGENTS.md v1.0, FRAMEWORK_MODIFICATION.md
> Prinsip: **task kecil, satu PR per task, dikerjakan berurutan.** Task yang mengubah kode framework atau skema melewati gerbang analisis → usulan → persetujuan (AGENTS.md bagian 3) sebelum implementasi.

## 0. Cara memakai

| Hal | Aturan |
|---|---|
| Ukuran | **XS** kurang dari 1 jam, **S** 1–2 jam, **M** 2–4 jam. Lebih dari M harus dipecah |
| Jenis | `Setup`, `Backend`, `UI`, `Test`, `Doc` |
| Selesai berarti | Kriteria selesai terpenuhi, build hijau, tes yang relevan hijau, PR direview, dan tidak ada secrets di commit (AGENTS.md 11.2) |
| Urutan | Task dengan dependensi tidak dimulai sebelum dependensinya selesai. Milestone berikutnya tidak dimulai sebelum gerbang penutupan milestone sebelumnya lulus |
| Rincian | Fase P0, P1, P2, dan M1 dirinci di sini. M2–M6 berupa **epik** dan dipecah menjadi task kecil saat milestone-nya dimulai |

## 1. Peta fase

| Fase | Isi | Kode |
|---|---|---|
| **P0** | Persiapan lingkungan dan repositori | Tanpa kode aplikasi |
| **P1** | **Inisialisasi RyzCore versi terbaru dari npm dan setup** | Baseline tanpa perubahan |
| **P2** | Adaptasi dasar Kulla (bahasa, tema, struktur, CI) | Perubahan kecil |
| **M1** | Fondasi: administrasi, master, ledger stok, dokumen, label | Domain inti |
| **M2–M6** | Bahan dan produksi, mutu, komersial, keuangan, HRIS | Epik (bagian 6) |

## 2. Fase P0 — Persiapan

| ID | Task | Ukuran | Dependensi | Kriteria selesai |
|---|---|---|---|---|
| P0-01 | **Cek prasyarat:** Node.js ≥ 20, npm, .NET SDK 10, Git, Docker Desktop. Jalankan `node --version`, `npm --version`, `dotnet --version`, `git --version`, `docker --version` | XS | — | Semua versi memenuhi; hasil dicatat |
| P0-02 | **Siapkan SQL Server lokal** (container Docker, port 1433) dan uji `sqlcmd -S localhost,1433 -U sa -Q "SELECT 1"`. Login harus berhak membuat database (`dbcreator`) | S | P0-01 | Query berhasil; kredensial hanya di berkas lokal di luar repo |
| P0-03 | **Buat repositori Git** `kulla` dengan cabang `main`, `.gitignore` .NET dan Node, dan konvensi commit (satu perubahan koheren per PR) | XS | P0-01 | Repo kosong siap, `main` terlindungi bila memungkinkan |
| P0-04 | **Simpan dokumen proyek** di `docs/`: ekspor PRD dari Claude Doc ke Markdown (`docs/PRD.md`), salin `TECH_DESIGN.md`, `API_CONTRACT.md`, `DOCUMENT_FORMS.md`, `TASKS.md`; letakkan `AGENTS.md` di akar repo | S | P0-03 | Dokumen ada di repo dan dapat dibuka |
| P0-05 | **Pasang skill:** `npm i ryzcore-skill` (saat ini 0.1.1) dan pastikan agent AI memuatnya | XS | P0-01 | Agent merespons memakai alur analisis-usulan dari skill |
| P0-06 | **Siapkan konfigurasi generate** `kulla.scaffold.json` **di luar repo** (berisi kata sandi): nama `Kulla`, `kulla_db`, `kulla_log_audit`, `localhost,1433`, `includeMaui: false`, `includeTests: true`, `includeDocker: true`, **`agentDocs: false`** (kita memakai AGENTS.md sendiri) | S | P0-02 | Berkas siap; tidak ada di repo |

## 3. Fase P1 — Inisialisasi RyzCore

Tujuan: mendapatkan **baseline bersih** dari generator versi terbaru, berjalan lokal, **tanpa perubahan apa pun** pada kode hasil generate.

| ID | Task | Ukuran | Dependensi | Kriteria selesai |
|---|---|---|---|---|
| P1-01 | **Pasang generator terbaru:** `npm install -g create-ryzcore@latest`, lalu `create-ryzcore --help`. Catat versi (saat dokumen ini ditulis: **0.1.4**) | XS | P0-01 | Bantuan tampil; versi tercatat |
| P1-02 | **Verifikasi baseline terhadap yang dipelajari (0.1.2):** baca README dan INSTALL versi terpasang; catat perubahan di `docs/BASELINE.md`. Temuan awal: lapisan Domain, Application, Infrastructure, dan Api sama; **lapisan UI berubah** (layanan bahasa `LanguageService` dan `UiStrings`, perubahan tema dan motion, dialog dan halaman) | S | P1-01 | `docs/BASELINE.md` memuat daftar perubahan dan dampaknya ke dokumen |
| P1-03 | **Dry run:** `create-ryzcore --config kulla.scaffold.json --dry-run` | XS | P0-06, P1-01 | Rencana tampil tanpa galat |
| P1-04 | **Generate ke direktori kosong:** `create-ryzcore --config kulla.scaffold.json --output ./Kulla`. Gaya dan palet awal: `default` (diganti di P2-02) | M | P1-03 | Solusi `Kulla.sln` dengan proyek Domain, Application, Infrastructure, Api, Shared, Web (+ tes) terbentuk |
| P1-05 | **Build seluruh solusi:** `dotnet build`; catat peringatan | S | P1-04 | Build hijau |
| P1-06 | **Periksa database dan seed:** `kulla_db` dan `kulla_log_audit` terbentuk, tabel bawaan ada, admin awal ada | S | P1-04 | Query kontrol berhasil |
| P1-07 | **Jalankan Api dan Web**, login admin, buka halaman User, Group, Menu, Parameter, dan Swagger (Development) | S | P1-05, P1-06 | Semua halaman terbuka tanpa galat |
| P1-08 | **Jalankan tes bawaan** (`dotnet test`) | XS | P1-05 | Hijau |
| P1-09 | **Commit baseline murni:** `chore: generate baseline RyzCore 0.1.4`; beri tag `baseline-ryzcore-0.1.4` | XS | P1-07, P1-08 | Tag ada; tidak ada perubahan manual di commit ini |
| P1-10 | **Rotasi kredensial dev:** pindahkan kata sandi ke user-secrets, ganti kata sandi admin awal, pastikan `Jwt:Secret` acak ≥ 64 byte dan tidak ada secrets di berkas yang ter-commit (`SEC-101`, `SEC-102`, `SEC-103`) | S | P1-09 | Pemeriksaan git menunjukkan tidak ada secrets |
| P1-11 | **Tambahkan dokumen proyek ke repo** (hasil P0-04) dan commit: `docs: add Kulla project docs and AGENTS.md` | XS | P1-09 | Commit terpisah dari baseline |
| P1-12 | **Catat hasil** di `docs/BASELINE.md`: versi, struktur proyek, port, perintah run, hasil build dan tes | S | P1-07 | Berkas lengkap |

**Gerbang P1:** baseline berjalan lokal, tag tersedia, tidak ada secrets di repo. Hanya setelah ini kode diubah.

## 4. Fase P2 — Adaptasi dasar

| ID | Task | Ukuran | Dependensi | Kriteria selesai |
|---|---|---|---|---|
| P2-01 | **Bahasa default Indonesia:** versi 0.1.4 menyertakan `LanguageService` (default `en`, tombol EN/ID) dan katalog `UiStrings`. Usulkan perubahan default ke `id` dan cara menambah teks Kulla ke katalog (menggantikan rencana resource file, `I18N-002`). **Gerbang bagian 3** | M | P1-12 | Proposal disetujui; aplikasi tampil dalam Bahasa Indonesia secara default |
| P2-02 | **Tema Kulla:** pilih gaya dan palet (`default` atau `neo`; palet bawaan `default`, `fintech`, `monochrome`, `creative`, `wellness`) lalu terapkan token Kulla. **Menunggu keputusan design system** (bagian 7) | M | Design system | Tema tampil sesuai keputusan |
| P2-03 | **Konvensi struktur modul:** usulan penempatan file per modul (folder `Prc`, `Mfg`, dan seterusnya di Application dan Infrastructure) agar selaras dengan awalan tabel | S | P1-12 | Proposal disetujui; dicatat di AGENTS.md |
| P2-04 | **CI sederhana:** build dan tes pada setiap push (mis. GitHub Actions) | M | P1-09 | Pipeline hijau di `main` |
| P2-05 | **README pengembang:** cara menjalankan lokal, perintah penting, struktur repo | S | P1-12 | Pengembang baru dapat menjalankan proyek dari README |
| P2-06 | Penambahan Skema Database Modul: Buat migration untuk tabel um_module, um_group_module, dan kolom module_id di tabel um_menu. Gerbang bagian 3 | M | P2-03 | Migration diterapkan; data 10 modul (SLS, PRC, MFG, QMS, DLV, FIN, HRIS, DOC, ADM, SET) ter-seed di tabel um_module |
| P2-07 | Workspace Layout & Carousel UI: Buat WorkspaceLayout.razor (tanpa sidebar) dengan komponen Carousel (https://animejs.com/ ) untuk menampilkan icon & label modul. | M | P2-06 | UI Carousel tampil responsif dengan animasi geser; Header Welcome Text & Profile tampil sesuai mockup |
| P2-08 | Logika RBAC Workspace & Multi-Tab: Buat endpoint GET /api/auth/my-modules (filter berdasarkan Role). Ubah redirect setelah login (dari /dashboard ke /workspace). Implementasi window.open(url, '_blank') saat modul diklik. | M | P2-07 | User hanya melihat modul sesuai hak aksesnya; Klik modul membuka tab baru dengan sesi yang tetap aktif (menggunakan LocalStorage/Cookie) |
| P2-09 | Modul Setting Khusus user dengan group_id = 00: Pastikan icon modul SET hanya muncul jika user memiliki group_id = 00. Validasi juga di level API (return 403 jika diakses manual via URL). | S | P2-08 | User biasa tidak bisa melihat atau mengakses URL /setting/dashboard |

## 5. Milestone M1 — Fondasi

Setiap grup dikerjakan berurutan; **grup A, B, dan C dapat berjalan sebelum master (D)**. Migration baru untuk setiap perubahan skema; migration yang sudah diterapkan tidak diedit.

### M1-A Konfigurasi dan kesiapan produksi

| ID | Task | Jenis | Ukuran | Dependensi | Kriteria selesai |
|---|---|---|---|---|---|
| M1-A01 | Konfigurasi berlapis dan **validasi startup fail-fast** (tolak placeholder, secret pendek, CORS wildcard di produksi) (`PRD-001`, `PRD-003`) | Backend | M | P2-03 | Startup produksi gagal untuk konfigurasi tidak aman; tes ada |
| M1-A02 | **Health check** (liveness dan readiness: database, Hangfire; Redis menyusul) (`PRD-005`) | Backend | S | M1-A01 | `/health` merespons |
| M1-A03 | Verifikasi **Dockerfile** hasil generate dan `docker-compose.dev.yml` (SQL Server + Redis) | Setup | S | P1-12 | `docker compose up` menjalankan dependensi |
| M1-A04 | **CORS, HTTPS, forwarded headers** dari konfigurasi (`PRD-004`) | Backend | S | M1-A01 | Origin tidak terdaftar ditolak |
| M1-A05 | **Audit lisensi paket** (`DEP-003`) dan **hapus QuestPDF** dari ekspor PDF generik (`DEP-002`); catat `docs/dependencies.md` | Backend | M | P1-12 | Tidak ada paket berlisensi terlarang; ekspor generik tetap berjalan atau dinonaktifkan dengan catatan |

### M1-B Konvensi data dan infrastruktur domain

| ID | Task | Jenis | Ukuran | Dependensi | Kriteria selesai |
|---|---|---|---|---|---|
| M1-B01 | **Presisi `decimal` terpusat** di `KullaDbContext` (`UNT-005`, `UNT-006`) dan helper pembulatan tunggal (`UNT-007`, `UNT-008`) | Backend | M | P2-03 | Tes pembulatan dan alokasi sisa hijau |
| M1-B02 | **`IClock` UTC** untuk kolom `*_at` (TQ-04) | Backend | S | M1-B01 | Tidak ada `DateTime.Now` pada kode Kulla |
| M1-B03 | **Migration `enum_*` dan seed** (status mutu dan transisi, tipe transaksi ledger, jenis item, bentuk fisik, lokasi, pemilik, wadah, aksi izin) | Backend | M | M1-B01 | Migration diterapkan; seed lengkap |
| M1-B04 | **`tb_adm_idempotency_key`** dan filter `[RequireIdempotency]` (`TRX-002`) | Backend | M | M1-B03 | Tes: kunci sama tidak menggandakan, isi beda → 409 |
| M1-B05 | **`tb_adm_outbox_message`** dan serah-terima ke Hangfire (`INF-002`) | Backend | M | M1-B03 | Job dibuat hanya setelah commit |
| M1-B06 | **`rf_adm_setting`** + kartu parameter + seed (`DLV.UNLINKED_DO_MAX_DAYS`, `PRC.ALLOW_PO_WITHOUT_PR`, dan seterusnya) | Backend | S | M1-B03 | Nilai dapat diubah lewat menu |
| M1-B07 | **`ApiError.Code`** dan pemetaan 409 dan 202 pada middleware (`API_CONTRACT.md` bagian 6, butir 1, 5, 8). **Gerbang bagian 3** | Backend | M | M1-B04 | Bentuk amplop lama tidak berubah; tes kontrak hijau |

### M1-C Izin, persetujuan, tanda tangan (D5)

| ID | Task | Jenis | Ukuran | Dependensi | Kriteria selesai |
|---|---|---|---|---|---|
| M1-C01 | **Baca `PermissionService` dan alur `um_group_menu`** (TQ-05, TQ-14); tulis usulan desain final | Doc | S | P1-12 | Usulan disetujui |
| M1-C02 | **`um_group_menu`**, `enum_permission_action`, dan perluasan `RequireMenuAccess` untuk `Post`, `Reverse`, `Adjust`, `Reprint`, `ManualEntry` | Backend | M | M1-C01, M1-B03 | Pengguna dengan flag tambah/ubah saja ditolak pada aksi sensitif |
| M1-C03 | **Halaman pemetaan aksi per grup dan pemetaan Modul ke Role** (maker-checker, mengikuti pola grup yang ada). Termasuk UI untuk memilih modul mana saja yang bisa diakses oleh grup tersebut di Workspace Carousel. | UI | M | M1-C02 | Admin dapat memberi aksi ke grup dan memapping modul yang tampil di carousel user |
| M1-C04 | **`um_group_data_scope`** dan penerapan di query service contoh | Backend | S | M1-C02 | Data di luar lingkup tidak terlihat |
| M1-C05 | **`rf_adm_approval_rule`**, **`tb_adm_document_approval`** dengan `CHECK` pembuat ≠ penyetuju, dan seed default satu tingkat (`ADM-001`, `ADM-004`) | Backend | M | M1-B03 | Tes `SOD_SAME_USER` hijau; dokumen tanpa grup penyetuju tidak dapat diajukan |
| M1-C06 | **`tb_adm_esignature`** dan **`POST Auth/reauth`** (`ADM-003`) | Backend | M | M1-B07 | `reauthToken` sekali pakai; tanda tangan tersimpan dengan hash |
| M1-C07 | **`tb_adm_status_history`** dan penulisan atomik (`AUD-002`) | Backend | S | M1-B03 | Kegagalan menulis riwayat membatalkan transaksi |
| M1-C08 | **Super-admin tidak mem-bypass pemisahan tugas dan tanda tangan** (`SEC-006`) | Test | S | M1-C05, M1-C06 | Tes membuktikan |

### M1-D Master data

| ID | Task | Jenis | Ukuran | Dependensi | Kriteria selesai |
|---|---|---|---|---|---|
| M1-D01 | **Master sederhana lewat parameter maintenance:** `rf_prc_uom`, `rf_prc_uom_conversion`, `rf_prc_storage_condition`, `rf_prc_plant`, `rf_prc_warehouse`, `rf_prc_location` | Backend | M | M1-B03 | Kartu parameter muncul; maker-checker bekerja |
| M1-D02 | **`rf_prc_item`** (halaman khusus, pengecualian TQ-02) dan `rf_prc_item_fg`, termasuk bentuk fisik, densitas, flag sampel pertinggal | Backend | M | M1-D01 | CRUD dengan persetujuan |
| M1-D03 | **Halaman `rf_prc_item`** | UI | M | M1-D02 | Mengikuti pola halaman baku |
| M1-D04 | **`rf_sls_customer`** dan alamat (halaman khusus), toleransi kirim, flag CoA | Backend | M | M1-D01 | CRUD dengan persetujuan |
| M1-D05 | **Halaman `rf_sls_customer`** | UI | M | M1-D04 | Mengikuti pola halaman baku |
| M1-D06 | **Master lain** lewat parameter maintenance: `rf_prc_supplier`, `rf_sls_brand`, `rf_fin_payment_term`, `rf_fin_currency`, `rf_fin_tax_code`, `rf_fin_bank_account`, `rf_adm_reason_code` | Backend | M | M1-D01 | Kartu parameter muncul |
| M1-D07 | **Templat impor Excel** untuk master (`MIG-001`): item, pemasok, customer, lokasi; validasi, penolakan baris, checksum, idempoten | Backend | M | M1-D02, M1-D04 | Impor ulang tidak menggandakan |

### M1-E Ledger dan saldo stok

| ID | Task | Jenis | Ukuran | Dependensi | Kriteria selesai |
|---|---|---|---|---|---|
| M1-E01 | **Migration `tb_prc_lot`, `tb_prc_container`** dengan `CHECK` lot atau batch | Backend | M | M1-D02 | Migration diterapkan |
| M1-E02 | **`tb_prc_stock_ledger`** (append-only, trigger `INSTEAD OF UPDATE, DELETE`) dan **`tb_prc_stock_balance`** (`CHECK` tidak negatif, `balance_key` unik, `rowversion`) | Backend | M | M1-E01 | Tes: UPDATE dan DELETE ledger ditolak |
| M1-E03 | **`StockPostingService` dasar:** satu pernyataan atomik `UPDATE … WHERE qty+delta >= 0`, penulisan ledger, urutan kunci | Backend | M | M1-E02, M1-B04 | Posting masuk dan keluar benar |
| M1-E04 | **Tes konkurensi** posting (dua pengguna serentak, saldo tepat, tidak negatif) dan idempotency (`AC-PRC-02`, `AC-PRC-05`) | Test | M | M1-E03 | Hijau berulang kali |
| M1-E05 | **`tb_prc_stock_reservation`** dan proyeksi `qty_reserved` | Backend | S | M1-E03 | `CHECK` reservasi tidak melebihi fisik |
| M1-E06 | **Opname saldo awal** (`tb_prc_stock_count` tipe `OPENING` → ledger `OPENING_BALANCE`, `STK-009`) | Backend | M | M1-E03 | Saldo awal hanya lewat ledger |
| M1-E07 | **Query saldo dan kartu stok** + endpoint baca | Backend | S | M1-E03 | Kartu stok per wadah menjumlah ke saldo |
| M1-E08 | **`ProjectionVerifier`** (job) membandingkan proyeksi dengan sumber | Backend | S | M1-E03 | Selisih memicu alarm |

### M1-F Dokumen, file, label

| ID | Task | Jenis | Ukuran | Dependensi | Kriteria selesai |
|---|---|---|---|---|---|
| M1-F01 | **`IFileStorage` (Local)** dan `tb_doc_file` (di luar `wwwroot`, penulisan atomik, SHA-256) (`FIL-001`, `FIL-002`) | Backend | M | M1-A01 | Berkas tersimpan dan terverifikasi |
| M1-F02 | **Unggah dan unduh terotorisasi** (validasi tipe dari isi, batas ukuran, nama acak) (`FIL-003`, `FIL-004`, `FIL-007`) | Backend | M | M1-F01 | Tes keamanan berkas hijau |
| M1-F03 | **`rf_doc_type`** dan `DocumentNumberService` (tanpa celah untuk `INV`, `DO`, `SPK`, `GRN`) | Backend | M | M1-B03 | Tes nomor serentak tanpa duplikat |
| M1-F04 | **Worker PDF Playwright** (Chromium, versi terkunci, konkurensi terbatas) (`DOC-004`) | Backend | M | M1-A03 | PDF contoh terbentuk di worker |
| M1-F05 | **Templat dasar:** header, footer, blok info, tabel baris, blok tanda tangan (`DOCUMENT_FORMS.md` bagian 2 dan 5), penanda DRAFT | Backend | M | M1-F04 | Pengujian visual contoh hijau |
| M1-F06 | **Penerbitan dokumen:** `tb_doc_document`, snapshot, log cetak, cetak ulang tercatat (`DOC-001`, `DOC-002`) | Backend | M | M1-F03, M1-F05 | Cetak ulang identik setelah master berubah |
| M1-F07 | **Label QR:** `tb_doc_label`, `rf_doc_label_template`, tiga ukuran, cetak dari PDF (`LBL-005`) | Backend | M | M1-F05 | QR terbaca pada ketiga ukuran |
| M1-F08 | **Stiker status mutu** | Backend | S | M1-F07 | Contoh keempat status tercetak |

### M1-G Retensi dan penutupan

| ID | Task | Jenis | Ukuran | Dependensi | Kriteria selesai |
|---|---|---|---|---|---|
| M1-G01 | **`rf_adm_retention_policy`** + `tb_adm_legal_hold` + seed kelas K1–K9 (`RET-001` s.d. `RET-003`) | Backend | S | M1-B03 | Job penghapusan menghormati legal hold |
| M1-G02 | **Menu dan navigasi Kulla** Seeder menu untuk sidebar di dalam modul (memfilter berdasarkan module_code). Pastikan layout modul menggunakan MainLayout (dengan sidebar), bukan WorkspaceLayout. | UI | M | M1-C03, P2-06 | Menu tampil sesuai izin. Menu sidebar hanya menampilkan fitur modul yang sedang dibuka (misal: di modul PRC hanya tampil menu Purchasing) |
| M1-G03 | **Komponen input pemindaian** (fokus otomatis untuk pemindai bergaya keyboard) dan `PrcScan.resolve` | UI | M | M1-E07, mockup layar scan | Pemindaian label menampilkan ringkasan atau alasan penolakan |
| M1-G04 | **Teks Kulla ke katalog bahasa** (Indonesia) untuk layar M1 | UI | S | P2-01 | Tidak ada teks tertanam |
| M1-G05 | **Tes kontrak** (bentuk, izin, idempotency, keamanan masukan) untuk endpoint M1 | Test | M | M1-F06 | Hijau |
| M1-G06 | **Gerbang penutupan M1** dan demo: login individual, master, opname saldo awal, label QR tercetak, dokumen PDF dengan snapshot, ledger menolak stok negatif | Doc | S | seluruh M1 | Ceklis M1 lulus |

## 6. Epik M2–M6 (dipecah saat dimulai)

| Milestone | Epik | Perkiraan task kecil |
|---|---|---|
| **M2 Bahan dan produksi inti** | PR, PO, penerimaan parsial dan karantina; QC bahan masuk minimal; formula dan BOM berversi; SPK dan reservasi; penimbangan manual dengan verifikasi; mixing dan hasil; WIP per batch dan drum; **HRIS minimal dan kualifikasi sebagai syarat aksi**; formulir D01, D02, D03, D04, D05, D06 | 50–60 |
| **M3 Mutu dan penyelesaian produk** | IPC; QC WIP dan produk jadi; OOS; deviasi, CAPA, komplain; tinjauan batch dan Rilis QA dengan tanda tangan elektronik; filling dan packing; rekonsiliasi; catatan batch terkompilasi; simulasi recall; D06–D10 | 45–55 |
| **M4 Komersial** | Sales Order, termin maklon, daftar harga; Delivery (alokasi, pick, konfirmasi); DO sebelum SO dan pengaitan; retur; D11, D12 | 30–35 |
| **M5 Keuangan dan ekspor** | Invoice parsial, AR, AP, pembayaran, clearance manual; periode; pengeluaran operasional; ekspor Excel dan CSV berpipa; D13, D14 | 30–35 |
| **M6 HRIS** | Karyawan lengkap dan kontrak; shift dan impor absensi; cuti dan buku besar cuti; lembur; payroll catat dan ekspor; pinjaman; sanksi dan terminasi; D15 | 35–40 |

## 7. Dokumen pendukung yang masih perlu disiapkan

| Dokumen | Untuk apa | Dibutuhkan sebelum | Rekomendasi |
|---|---|---|---|
| **Design system Kulla** | Satu gaya visual: pilihan gaya dan palet RyzCore (`default`/`neo`; palet bawaan `default`, `fintech`, `monochrome`, `creative`, `wellness`) atau token Kulla sendiri (Forest, Oat, Tomato), tipografi, ukuran sentuh untuk tablet lantai produksi, badge status mutu, komponen input pemindaian | P2-02, M1-G02 | **Buat sekarang, ringkas** (satu halaman). Pilih satu palet; jangan mengembangkan sistem komponen baru di atas MudBlazor |
| **Mockup layar kunci** (6–8) | Menyamakan pemahaman tampilan dan alur sebelum UI yang kompleks | M1-G03 (scan), tugas UI M2 | Sebagian sudah ada: `Mockup Home Login.png`, `Mockup Modul Carousel.png`, `Mockup Dashboard.png` dan eksplorasi palet (`Forest-*.dc.html`). **Kurang** 4: (1) pemindaian dan penimbangan di tablet, (2) detail drum WIP dan saldo, (3) keputusan QC dan Rilis QA dengan tanda tangan, (4) DO dan pengaitan SO. Layar master dan daftar cukup memakai pola RyzCore, tanpa mockup |
| **SRS M1** dan **matriks izin dan menu** | Daftar menu, grup, dan izin per endpoint M1 | M1-C, M1-D | SRS M1 disusun sambil P1 berjalan. **Matriks izin: `PERMISSION_MATRIX.md` (draft v0.1)** — menunggu jawaban §9 sebelum di-seed |
| **Rencana dan data uji** | Skenario wajib (konkurensi, idempotency, kualifikasi, snapshot) dan data uji | M1-E04 | Disusun saat M1-E dimulai |
| **Spesifikasi templat impor Excel** | Kolom, aturan validasi, dan contoh berkas master | M1-D07 | Disusun saat M1-D dimulai |
| **Prosedur opname awal** | Langkah lapangan untuk saldo awal | Go-live | Disusun bersama Gudang menjelang go-live |
| ~~FRAMEWORK_MODIFICATION.md~~ | ✅ **Selesai** — sudah ada di `docs/` | — | — |
| **DESIGN_SYSTEM.md** | Token warna/tipografi, neo brutalism, komponen Workspace, status mutu | P2-02, P2-07, P2-08 | ✅ **Draft v0.4 ada** — `DESIGN_SYSTEM.md`. Menunggu persetujuan sebelum P2-02 |
| **BASELINE.md** | Hasil verifikasi RyzCore 0.1.4 (nama tabel menu, token storage, signature `PermissionService`) | P2-06, M1-C01 | ✅ **Kerangka ada** — masih `TBD`, diisi saat P1-02 |
| **WORKSPACE_SPEC.md** | Kontrak `my-modules`, atribut 403, sinkronisasi logout, refresh token, kode kesalahan modul | P2-08, P2-09 | ✅ **Ada** — kode kesalahan ditambahkan |

Dokumen yang **sudah siap:** PRD, `TECH_DESIGN.md`, `DOCUMENT_FORMS.md`, `API_CONTRACT.md`, AGENTS.md.

## 8. Urutan kerja yang disarankan

1. **P0** lalu **P1** (inisialisasi RyzCore) segera.
2. Selama P1 berjalan, siapkan **design system ringkas**, **SRS M1**, dan **matriks izin**.
3. **P2** (bahasa Indonesia, tema, struktur, CI, Skema Database Modul, dan UI Workspace Carousel) setelah baseline dikunci.
4. **M1** per grup A → B → C → D → E → F → G, dengan gerbang penutupan.
5. **Mockup layar kunci** disiapkan sebelum UI M2 dimulai (bukan syarat M1).
