# SRS M1 — Fondasi (DRAFT v0.2 untuk ditinjau)

> Status: **DRAFT v0.2** (3 Desember 2026). **Ini rekomendasi, belum disetujui.** Tidak ada implementasi sebelum ditinjau.
> Dasar: PRD v0.4 (M1), `TECH_DESIGN.md` v0.5, `API_CONTRACT.md`, `DOCUMENT_FORMS.md`, `DESIGN_SYSTEM.md` v0.4, `WORKSPACE_SPEC.md`, AGENTS.md **v1.0**, `TASKS.md` grup M1-A s.d. M1-G.
> Pendamping: `PERMISSION_MATRIX.md` v0.1 (menu, grup, izin), `BASELINE.md` (hasil verifikasi framework), `DATABASE_SCHEMA.md` (ERD).
> **Cara meninjau:** setiap kebutuhan punya ID `SRS-M1-xxx`. Beri tanda **Setuju**, **Ubah** (dengan catatan), atau **Hapus**. Keputusan yang perlu jawaban dikumpulkan di bagian 11.
>
> **Perubahan v0.2** (3 Des 2026): (1) `um_group_menu_action` → kolom **`action_code` pada `um_group_menu`**, sinkron dengan AGENTS.md 7.12b, `TECH_DESIGN.md` §2.2/§4.1, dan ERD; (2) kode grup disatukan dengan `PERMISSION_MATRIX.md` §2 (satu sumber, tidak didefinisikan ulang di sini); (3) kode menu disatukan dengan `PERMISSION_MATRIX.md` §4, termasuk 3 menu baru (`MST-IMPORT-LST`, `PRC-SCAN-RES`, `ADM-APPR-INBOX`); (4) status mutu menjadi **lima lencana** (Hold ≠ Ditolak) sesuai `WSP-008`; (5) rujukan dokumen diperbaiki (`DESIGN_SYSTEM.md` v0.4, AGENTS.md v1.0); (6) scope bahasa/tema dipisahkan dari M1 (P2-01/P2-02); (7) lisensi font masuk SRS-M1-005; (8) skenario uji T-24 s.d. T-28 ditambahkan; (9) §12 riwayat revisi ditambahkan.

---

## 1. Tujuan dan ruang lingkup

### 1.1 Tujuan M1

Meletakkan **fondasi yang tidak boleh keliru**: administrasi dan persetujuan independen, master data, ledger stok dengan saldo yang benar, mesin dokumen dan label QR, serta kesiapan produksi. Semua modul berikutnya bergantung pada ini.

### 1.2 Dalam lingkup M1

| Area | Isi |
|---|---|
| Administrasi | Izin aksi sensitif, lingkup data, aturan persetujuan independen, tanda tangan elektronik (autentikasi ulang), riwayat status, pengaturan, retensi dan legal hold |
| Master data | Satuan, kondisi simpan, plant, gudang, lokasi, **item**, pemasok, **customer**, merek, syarat pembayaran, mata uang, kode pajak, rekening bank, kode alasan |
| Stok | Lot, wadah, **ledger** tak berubah, saldo, reservasi, **saldo awal lewat opname**, kartu stok, cek label |
| Dokumen | Penomoran, penyimpanan file lokal, penerbitan dokumen (snapshot, PDF), cetak ulang tercatat |
| Label | Label QR tiga ukuran dan **stiker status mutu lima status** |
| Kesiapan produksi | Konfigurasi berlapis, fail-fast, health check, Docker, audit lisensi paket dan font |
| Tema | **Hanya penerapan token** bila P2-02 sudah disetujui; bukan pengembangan design system |

### 1.3 Di luar M1 (tidak dibangun)

**Modul bisnis:** PR, PO, penerimaan barang, formula, SPK, penimbangan, mixing, QC, deviasi, SO, DO, invoice, HRIS, ekspor keuangan. Tabel dan menu modul tersebut **tidak dibuat** pada M1, kecuali yang tercantum di 1.2.

**Pekerjaan P2 yang mendahului M1** (jangan dihitung sebagai M1):
- **P2-01** — bahasa default Indonesia di katalog `UiStrings` (`I18N-001`). M1 hanya **menambah** teks Kulla ke katalog (M1-G04).
- **P2-02** — tema Kulla (`DESIGN_SYSTEM.md` §8) beserta palet, tipografi, dan gaya `neo`.
- **P2-06 s.d. P2-09** — skema `um_module`/`um_group_module`, Workspace Carousel, RBAC modul, penguncian SET.
- **`[RequireModuleAccess]`** dan 403 per-modul (`WORKSPACE_SPEC.md` §b) — atribut framework, dibangun di P2-08. M1 **tidak** menutup semua kode kesalahan modul.

### 1.4 Hasil yang didemonstrasikan (gerbang penutupan)

Login individual dengan persetujuan independen; master item dan customer terdaftar lewat maker-checker; saldo awal masuk lewat opname dan ledger; label QR tercetak di tiga ukuran dan terbaca; stiker kelima status mutu tercetak; dokumen contoh terbit, dicetak ulang identik setelah master berubah; ledger menolak stok negatif dan menolak UPDATE atau DELETE.

---

## 2. Aktor dan grup

**Kode grup tidak didefinisikan ulang di dokumen ini.** Satu-satunya sumber adalah **`PERMISSION_MATRIX.md` §2** (katalog grup) dan **§3** (pemetaan modul→grup). Kode pendek seperti `ADM` atau `PRC` **tidak dipakai** karena berisiko tertukar dengan kode modul (`adm`, `prc`).

| Peran dalam M1 | Grup (rujuk `PERMISSION_MATRIX.md` §2) |
|---|---|
| Mengelola sistem, aturan, dan izin | `IT-ADMIN` (maker), `MGMT` (penyetuju konfigurasi) |
| Master item | `PRC-STAFF` (maker), `PRC-MGR` + `QC-SUP` (penyetuju — lihat R2) |
| Master customer | `SLS-STAFF` (maker), `SLS-MGR` (penyetuju) |
| Stok dan opname | `GUD-STAFF` (maker), `GUD-SUP` (penyetuju) |
| Retensi dan legal hold | `QA-MGR`, `FIN-MGR` (penyetuju) |
| Pembaca | `MGMT`, `FIN-AR`, `FIN-AP`, `FIN-MGR`, `QC-STAFF`, `PPIC-PLANNER` |

---

## 3. Kebutuhan fungsional

Notasi: **Rujukan** memuat ID PRD (`FR-`), aturan AGENTS.md, dan tabel; **Task** merujuk `TASKS.md`; **Kriteria penerimaan** adalah syarat lulus.

### 3.1 Kesiapan produksi dan konfigurasi (grup A)

| ID | Kebutuhan | Rujukan / Task | Kriteria penerimaan |
|---|---|---|---|
| SRS-M1-001 | Konfigurasi berlapis (`appsettings` → per lingkungan → variabel lingkungan atau secrets). Startup produksi **gagal** bila ada placeholder (`__JWT_SECRET__`), secret pendek, connection string kosong, atau CORS wildcard | `PRD-001`, `PRD-003` / M1-A01 | Tes: tiap konfigurasi tidak aman menggagalkan startup dengan pesan jelas |
| SRS-M1-002 | Endpoint **health** (liveness dan readiness: database, Hangfire, penyimpanan file) | `PRD-005` / M1-A02 | `/health` menampilkan status komponen; gagal bila database tidak terjangkau |
| SRS-M1-003 | `docker-compose.dev.yml` menjalankan SQL Server dan Redis; Dockerfile API dan Web terverifikasi | `INF-008`, `PRD-006` / M1-A03 | `docker compose up` menjalankan dependensi; image dapat dibangun |
| SRS-M1-004 | CORS, HTTPS, dan forwarded headers sepenuhnya dari konfigurasi | `PRD-004` / M1-A04 | Origin tidak terdaftar ditolak |
| SRS-M1-005 | Audit lisensi seluruh paket NuGet **dan berkas font** (Schibsted Grotesk, Plus Jakarta Sans, JetBrains Mono); **QuestPDF dihapus**; hasil di `docs/dependencies.md` dengan versi terkunci | `DEP-001`–`DEP-003`, `DESIGN_SYSTEM.md` §3 / M1-A05 | Tidak ada paket berlisensi terlarang; tiap font tercatat nama, versi, lisensi (OFL 1.1), alasan |
| SRS-M1-006 | Fasilitas pengembangan (Swagger terbuka, dasbor Hangfire, CORS longgar) hanya di Development; dasbor Hangfire hanya grup `00` | `PRD-008`, `INF-006` | Tes konfigurasi produksi |

### 3.2 Konvensi data dan infrastruktur domain (grup B)

| ID | Kebutuhan | Rujukan / Task | Kriteria penerimaan |
|---|---|---|---|
| SRS-M1-010 | Semua properti `decimal` bisnis memiliki **presisi eksplisit** terpusat: kuantitas `(18,4)`, harga satuan `(18,4)`, densitas `(18,6)`, uang `(18,2)`, persen `(9,4)`; pembulatan hanya lewat satu helper | `UNT-005`–`UNT-008` / M1-B01 | Tes batas pembulatan; tes pembagian berjumlah tepat |
| SRS-M1-011 | Waktu kejadian bisnis dari `IClock` dalam UTC | `TRX-007` / M1-B02 | Tidak ada `DateTime.Now` pada kode Kulla |
| SRS-M1-012 | Seluruh `enum_*` dan seed tersedia (status mutu **dan transisinya**, tipe ledger, jenis item, bentuk fisik, tipe lokasi, pemilik, tipe wadah, **aksi izin**) | `QLT-001` / M1-B03 | Migration diterapkan; seed lengkap |
| SRS-M1-013 | **Idempotency:** `Idempotency-Key` pada aksi yang mengubah stok atau uang; hasil disimpan; kunci sama dengan isi berbeda → 409 | `TRX-002` / M1-B04 | Tes: ulang tidak menggandakan; isi beda → 409; berjalan serentak → 409 |
| SRS-M1-014 | **Outbox:** pekerjaan dibuat setelah transaksi commit | `INF-002` / M1-B05 | Tes: transaksi gagal tidak menghasilkan job |
| SRS-M1-015 | `rf_adm_setting` dapat diubah lewat menu (maker-checker) dengan seed awal | `FR-ADM-010` / M1-B06 | Perubahan nilai tercatat dan berlaku |
| SRS-M1-016 | Amplop API: `ApiError.Code`, pemetaan 409 dan 202 | `API_CONTRACT` §6 / M1-B07 | Bentuk amplop lama tidak berubah |

### 3.3 Izin, persetujuan, tanda tangan (grup C)

| ID | Kebutuhan | Rujukan / Task | Kriteria penerimaan |
|---|---|---|---|
| SRS-M1-020 | **Izin aksi sensitif lewat kolom `action_code` pada `um_group_menu`** (UQ `(group_id, menu_id, action_code)`), bukan tabel terpisah. Aksi M1 yang **di-grant**: `Post`, `Reverse`, `Adjust`, `Reprint`, `ManualEntry`. `Verify`, `ViewConfidential`, `Release`, `Sign` **hanya di-seed di `enum_permission_action`** (agar kode valid) dan **belum di-grant** sampai modulnya ada (M2–M6) | `SEC-001`, 7.12b, `TECH_DESIGN` §4.1, `PERMISSION_MATRIX` §5 / M1-C02 | Pengguna dengan flag tambah/ubah saja ditolak 403 pada aksi sensitif M1; grant aksi yang belum waktunya tidak ada di seed |
| SRS-M1-021 | Halaman **pemetaan aksi per grup** dengan maker-checker; termasuk pemetaan **Modul↔Grup** untuk carousel (dikerjakan di P2-08, halaman disiapkan di sini) | `FR-ADM-004` / M1-C03 | Admin memberi aksi; perubahan perlu persetujuan penyetuju berbeda |
| SRS-M1-022 | **Lingkup data** per grup (`CUSTOMER`, `PLANT`) diterapkan di query service | `SEC-004` / M1-C04 | Data di luar lingkup tidak terlihat dan menghasilkan 404 |
| SRS-M1-023 | **Aturan persetujuan** diisi lewat menu; tanpa aturan berlaku **default satu tingkat** ke grup penyetuju; dokumen tanpa grup penyetuju tidak dapat diajukan. Grup penyetuju awal mengikuti `PERMISSION_MATRIX.md` §6 | `ADM-001`, `ADM-004` / M1-C05 | Tes `APPROVAL_NO_RULE`; pembuat tidak dapat menyetujui sendiri (`SOD_SAME_USER`) di service **dan** `CHECK` database |
| SRS-M1-024 | **Tanda tangan elektronik:** `POST Auth/reauth` mengembalikan token sekali pakai 5 menit; tanda tangan menyimpan makna, waktu server, dan hash isi | `AUD-003`, `ADM-003` / M1-C06 | Token tidak dapat dipakai ulang; tanda tangan tak dapat diubah |
| SRS-M1-025 | **Riwayat status atomik** (`tb_adm_status_history`) pada perubahan status kritis | `AUD-002` / M1-C07 | Kegagalan menulis riwayat membatalkan seluruh operasi |
| SRS-M1-026 | **Super-admin tidak mem-bypass** pemisahan tugas dan tanda tangan | `SEC-006` / M1-C08 | Tes dengan akun grup `00` |
| SRS-M1-027 | Penerapan data sensitif: log tidak memuat kata sandi, token, atau `reauthToken` | `SEC-106` | Tes pada log aktivitas |
| SRS-M1-028 | **Kotak masuk persetujuan** (`ADM-APPR-INBOX`) menampilkan baris `tb_adm_document_approval` yang ditujukan ke grup pengguna; kewenangan menyetujui tetap dari `rf_adm_approval_rule`, tidak dapat dilimpahkan lewat menu ini | `PERMISSION_MATRIX` §4, `FR-ADM-006` | Pengguna yang bukan penyetuju tidak melihat dokumen itu; penyetuju hanya melihat dokumen dalam lingkupnya |

### 3.4 Master data (grup D)

| ID | Kebutuhan | Rujukan / Task | Kriteria penerimaan |
|---|---|---|---|
| SRS-M1-030 | Master sederhana lewat **parameter maintenance** (maker-checker): `rf_prc_uom`, `rf_prc_uom_conversion`, `rf_prc_storage_condition`, `rf_prc_plant`, `rf_prc_warehouse`, `rf_prc_location`, `rf_prc_supplier`, `rf_sls_brand`, `rf_fin_payment_term`, `rf_fin_currency`, `rf_fin_tax_code`, `rf_fin_bank_account`, `rf_adm_reason_code`, `rf_adm_setting`, `rf_doc_type`, `rf_doc_label_template`, **`rf_adm_approval_rule`**, **`rf_adm_retention_policy`** (keduanya **parameter maintenance** — keputusan R1) | `FR-PRC-001`–`004`, `FR-SLS-001`, `ADM-001`, `RET-001` / M1-D01, D06 | Setiap kartu parameter muncul dan bekerja; perubahan melalui persetujuan |
| SRS-M1-031 | **Item** (halaman khusus, maker-checker): jenis, bentuk fisik (liquid, semi-solid, solid), satuan dasar, densitas default (wajib bila memakai massa-volume), umur simpan dan retest, kondisi simpan, wajib QC, pelabelan wadah, stok minimum, flag sampel pertinggal; atribut produk jadi (merek, ukuran kemasan, isi karton dan palet) | `FR-PRC-001`, `FR-SLS-002` / M1-D02, D03 | Item hanya aktif setelah disetujui; item yang dirujuk tidak dapat dihapus fisik |
| SRS-M1-032 | **Customer** (halaman khusus, maker-checker): hubungan (produk sendiri, maklon, keduanya), syarat pembayaran, batas kredit (peringatan), toleransi kelebihan kirim (default 0), flag CoA produk jadi; beberapa alamat tagih dan kirim | `FR-SLS-001` / M1-D04, D05 | Sama seperti item |
| SRS-M1-033 | **Lokasi** bertingkat (gudang → zona → rak → bin) dengan tipe (bahan, kemasan, WIP, barang jadi, karantina, reject, staging, produksi) | `FR-PRC-003` | Lokasi anak tidak dapat membentuk siklus; status mutu bukan atribut lokasi |
| SRS-M1-034 | **Konversi satuan** (umum dan per item); konversi massa-volume **tidak** disimpan di master (memakai densitas batch) | `UNT-002`, `UNT-003` | Tes konversi dan pembulatan |
| SRS-M1-035 | **Impor Excel** master (item, pemasok, customer, lokasi) lewat `MST-IMPORT-LST`: validasi baris, penolakan baris dengan berkas yang dapat diunduh, checksum berkas, idempoten | `MIG-001` / M1-D07 | Impor ulang berkas sama tidak menggandakan; baris ditolak dapat diunduh |

### 3.5 Ledger dan saldo stok (grup E)

| ID | Kebutuhan | Rujukan / Task | Kriteria penerimaan |
|---|---|---|---|
| SRS-M1-040 | **Lot** dan **wadah** (drum, IBC, kantong, dan seterusnya); satu wadah milik tepat satu lot **atau** satu batch | `FR-PRC-030`, `TECH_DESIGN` §4.3 / M1-E01 | `CHECK` database menolak pelanggaran |
| SRS-M1-041 | **Ledger stok tak berubah:** UPDATE dan DELETE ditolak trigger; koreksi hanya transaksi balik | `STK-001`, `STK-003` / M1-E02 | Tes UPDATE/DELETE → error |
| SRS-M1-042 | **Saldo** per item, lot atau batch, wadah, lokasi, status mutu, dan pemilik; fisik, tersedia, tereservasi, karantina; **tidak negatif** | `STK-002`, `STK-004`, `STK-005` | `CHECK` database + tes posting menolak saldo negatif |
| SRS-M1-043 | **Posting atomik:** satu pernyataan `UPDATE … WHERE saldo + delta ≥ 0`; urutan kunci konsisten; ulang otomatis saat deadlock | `TRX-001`, `TRX-004` / M1-E03 | Tes dua pengguna serentak: tidak ada saldo negatif atau pemakaian ganda |
| SRS-M1-044 | **Reservasi** mengurangi saldo tersedia, bukan fisik; hanya wadah berstatus **Lolos** atau **Rilis** yang dapat direservasi. **Catatan M1:** karena keputusan mutu baru ada di M2, pengujian reservasi di M1 memakai data yang di-seed `LOLOS`; alur keputusan mutu penuh diuji di M2 | `STK-006`, `QLT-002` / M1-E05 | `CHECK`: reservasi ≤ fisik; wadah `QUARANTINE`/`HOLD`/`REJECTED` ditolak `STK_STATUS_NOT_PASSED` |
| SRS-M1-045 | **Saldo awal** lewat opname penuh → ledger `OPENING_BALANCE`; tidak ada input langsung ke saldo; lot dan wadah baru dibuat saat opname beserta label QR. **Status awal default `QUARANTINE`**; hanya dapat diisi `LOLOS` bila ada bukti pendukung (mis. CoA pemasok) **dan** disetujui grup QC (`QC-SUP`) | `STK-009`, `QLT-002` / M1-E06 | Saldo awal hanya dapat dibuat lewat dokumen opname bertipe `OPENING` yang disetujui; tanpa persetujuan QC, status tetap `QUARANTINE` |
| SRS-M1-046 | **Kartu stok** per lot atau wadah dan **saldo** dapat difilter; kartu menjumlah tepat ke saldo | `AC-PRC-04` / M1-E07 | Tes konsistensi |
| SRS-M1-047 | **Verifikasi proyeksi** terjadwal membandingkan saldo dan reservasi dengan ledger | `TECH_DESIGN` §2.5 / M1-E08 | Selisih memicu alarm |
| SRS-M1-048 | **Cek label** (`PrcScan.resolve`) lewat layar `PRC-SCAN-RES`: memindai kode label menampilkan ringkasan entitas atau alasan penolakan berkode | `LBL-003` / M1-G03 | Pemindaian wadah Karantina untuk aksi yang mensyaratkan Lolos ditolak `STK_STATUS_NOT_PASSED` |
| SRS-M1-049 | **Cek konfigurasi saldo awal:** opname tidak boleh menyentuh saldo yang sudah memiliki transaksi ledger selain `OPENING_BALANCE` | `STK-009`, `TRX-003` | Opname ditolak bila item/lot sudah bergerak |

### 3.6 Dokumen, file, label (grup F)

| ID | Kebutuhan | Rujukan / Task | Kriteria penerimaan |
|---|---|---|---|
| SRS-M1-050 | **Penyimpanan file lokal** di balik `IFileStorage`: folder di luar `wwwroot` dan repositori, penulisan atomik, SHA-256, nama acak | `FIL-001`, `FIL-002`, `FIL-004`, `FIL-005` / M1-F01 | Berkas tersimpan dan checksum cocok |
| SRS-M1-051 | **Unggah dan unduh terotorisasi:** tipe dari isi, batas ukuran, pindai dan karantina, unduh hanya setelah izin | `FIL-003`, `FIL-007` / M1-F02 | Tes: tipe palsu ditolak; path traversal ditolak; unduh tanpa izin 403 atau 404 |
| SRS-M1-052 | **Penomoran dokumen:** `rf_doc_type` dengan format `{prefix}/{yyyy}/{urutan}`; **tanpa celah untuk `INV`, `DO`, `SPK`, `GRN`**, sisanya boleh bercelah | `ADM-002` / M1-F03 | Tes 100 permintaan serentak: nomor unik dan berurutan tanpa celah |
| SRS-M1-053 | **Worker PDF** (Playwright + Chromium, versi terkunci, konkurensi terbatas, batas waktu); render dari snapshot | `DOC-004` / M1-F04 | PDF contoh terbentuk di worker, bukan di request web |
| SRS-M1-054 | **Templat dasar** (header, footer, blok info, tabel baris, tanda tangan, tanda air DRAFT); multi-halaman dengan header tabel berulang dan nomor "x dari y" | `DOCUMENT_FORMS` §2, §5, `DOC-005`, `DOC-006` / M1-F05 | Pengujian visual per halaman hijau; baris tidak terpotong |
| SRS-M1-055 | **Penerbitan dokumen:** snapshot, PDF terbit tersimpan dan tidak ditimpa, **cetak ulang tercatat** (siapa, kapan, alasan) | `DOC-001`, `DOC-002`, `FIL-006` / M1-F06 | Cetak ulang identik setelah master berubah |
| SRS-M1-056 | **Label QR** dalam tiga ukuran (Besar 100×150, Sedang 100×70, Kecil 60×40 mm); QR hanya berisi kode label; cetak ulang dan penonaktifan tercatat | `LBL-001`, `LBL-002`, `LBL-005` / M1-F07 | QR terbaca pada hasil cetak ketiga ukuran |
| SRS-M1-057 | **Stiker status mutu — LIMA status** (Karantina, Lolos, **Ditahan/Hold**, Ditolak, Rilis). **Hold dan Ditolak wajib berbeda warna dan ikon** (Hold oranye, Ditolak merah) sesuai `WSP-008` dan `DESIGN_SYSTEM.md` §5.3; warna sama dengan lencana di layar | `LBL-005`, `WSP-008` / M1-F08 | Kelima status tercetak dan terbedakan tanpa membaca teks |
| SRS-M1-058 | **Pratinjau dokumen** diberi tanda air DRAFT dan tidak tersimpan sebagai dokumen terbit | `DOC-006` | Pratinjau tidak muncul di daftar dokumen terbit |

### 3.7 Retensi, navigasi, bahasa, penutupan (grup G)

| ID | Kebutuhan | Rujukan / Task | Kriteria penerimaan |
|---|---|---|---|
| SRS-M1-060 | **Kebijakan retensi** per kelas (K1–K9) dan **legal hold**; job penghapusan menghormati keduanya; tidak ada hapus fisik sebelum masa berakhir | `RET-001`–`RET-003` / M1-G01 | Tes: data dalam retensi atau legal hold tidak dapat dihapus |
| SRS-M1-061 | **Menu dan navigasi** Kulla (seeder menu) sesuai `PERMISSION_MATRIX.md` §4, termasuk `MNT-MENU-KULLA-LST`. Menu sidebar difilter `module_id` sesuai modul aktif (`WSP-006`) | `WSP-006` / M1-G02 | Menu tampil sesuai izin grup; di modul PRC hanya menu PRC yang tampil |
| SRS-M1-062 | **Komponen input pindai** (fokus otomatis, kosong otomatis, umpan balik diterima atau ditolak dengan alasan berkode) sesuai `DESIGN_SYSTEM.md` §5.4 | `DESIGN_SYSTEM.md` §5.4 / M1-G03 | Berfungsi dengan pemindai bergaya keyboard; tinggi 56 px; mode sentuh |
| SRS-M1-063 | **Teks Kulla ditambahkan ke katalog `UiStrings`** (Indonesia); tidak ada teks tertanam di halaman atau service | `I18N-001`, `I18N-002`, P2-01 / M1-G04 | Pemeriksaan tidak menemukan teks tertanam; kunci yang hilang terdeteksi |
| SRS-M1-064 | **Penerapan token tema Kulla** (terang dan gelap) sesuai `DESIGN_SYSTEM.md` §2 dan §8 — **hanya bila P2-02 sudah disetujui**; task ini tidak merancang tema | `DESIGN_SYSTEM.md` §8, P2-02 | Token dan palet `kulla` aktif pada kedua mode |
| SRS-M1-065 | **Tes kontrak** untuk setiap endpoint M1: bentuk, izin, idempotency, keamanan masukan | `API_CONTRACT` §5 / M1-G05 | Hijau |

---

## 4. Kebutuhan non-fungsional M1

Angka **(usulan)** dapat diubah. Satu angka hanya boleh punya satu sumber; bila berbeda, `PRD` NFR yang menang.

| ID | Kebutuhan | Target | Sumber angka |
|---|---|---|---|
| SRS-M1-N01 | Respons cek label (`PrcScan.resolve`) | Di bawah 1 detik pada kondisi normal (usulan) | `PRD` NFR-03 |
| SRS-M1-N02 | Posting satu dokumen hingga 100 baris | Di bawah 2 detik (usulan) | SRS (baru) |
| SRS-M1-N03 | Daftar dipaginasi di server, ukuran halaman maksimum 200 | Selalu | AGENTS.md bagian 6 |
| SRS-M1-N04 | Keamanan | Otorisasi di server; tanpa secrets di repositori; log tanpa data sensitif | `SEC-101`–`SEC-107` |
| SRS-M1-N05 | Ketersediaan | Satu server; backup harian terenkripsi; uji pemulihan sebelum go-live | `INF-009` |
| SRS-M1-N06 | Kegunaan | Layar pindai dapat dipakai dengan tablet dan pemindai bergaya keyboard; target sentuh 48 px, teks 16 px | `DESIGN_SYSTEM.md` §4 |
| SRS-M1-N07 | Aksesibilitas | Kontras teks isi ≥4,5:1; tidak bergantung warna; dapat dioperasikan papan ketik | `DESIGN_SYSTEM.md` §2.4, §9 |

---

## 5. Data M1

### 5.1 Tabel (urutan migration)

| Migration | Tabel |
|---|---|
| `Kulla_M1_Foundation` bagian 1: enumerasi | `enum_*` (status mutu dan transisi, tipe ledger, jenis item, bentuk fisik, tipe lokasi, pemilik, tipe wadah, **`enum_permission_action`**) |
| bagian 2: administrasi | **kolom `action_code` pada `um_group_menu`** (bukan tabel baru), `um_group_data_scope`, `rf_adm_approval_rule`, `tb_adm_document_approval`, `tb_adm_esignature`, `tb_adm_status_history`, `tb_adm_idempotency_key`, `tb_adm_outbox_message`, `rf_adm_reason_code`, `rf_adm_setting`, `rf_adm_retention_policy`, `tb_adm_legal_hold` |
| bagian 3: master | `rf_prc_uom`, `rf_prc_uom_conversion`, `rf_prc_storage_condition`, `rf_prc_plant`, `rf_prc_warehouse`, `rf_prc_location`, `rf_prc_item`, `rf_prc_item_fg`, `rf_prc_supplier`, `rf_sls_brand`, `rf_sls_customer`, `rf_sls_customer_address`, `rf_fin_payment_term`, `rf_fin_currency`, `rf_fin_tax_code`, `rf_fin_bank_account`, `temp_*_pending` untuk item dan customer |
| bagian 4: stok | `tb_prc_lot`, `tb_prc_container`, `tb_prc_stock_ledger`, `tb_prc_stock_balance`, `tb_prc_stock_reservation`, `tb_prc_stock_count`, `tb_prc_stock_count_line` |
| bagian 5: dokumen | `rf_doc_type`, `tb_doc_sequence`, `rf_doc_template`, `tb_doc_document`, `tb_doc_snapshot`, `tb_doc_print_log`, `tb_doc_file`, `tb_doc_label`, `tb_doc_label_print_log`, `rf_doc_label_template` |

Tabel modul lain (PO, formula, SPK, dan seterusnya) **tidak** dibuat pada M1. Tabel `tb_hris_*` dan sejenisnya menyusul pada milestone masing-masing.

> **Catatan migrations:** kolom `action_code` ditambahkan lewat migration baru; `um_group_menu` bawaan tidak diganti nama (`DB-001`). Bila `BASELINE.md` §2 menemukan nama tabel menu berbeda, tabel itu yang dipakai.

### 5.2 Data seed

| Seed | Isi |
|---|---|
| `enum_*` | Nilai lengkap `TECH_DESIGN` bagian 9 |
| `enum_permission_action` | `POST`, `REVERSE`, `ADJUST`, `REPRINT`, `MANUAL_ENTRY`, `VERIFY`, `VIEW_CONFIDENTIAL`, `RELEASE`, `SIGN` — semuanya di-seed agar kode valid; **hanya lima yang di-grant di M1** |
| `rf_doc_type` | Seluruh jenis dokumen (`PR`, `PO`, `GRN`, `BAS`, `BAR`, `BAM`, `SPK`, `BCR`, `QCR`, `COA`, `DEV`, `CPA`, `KLM`, `RLS`, `SO`, `DO`, `INV`, `CN`, `DN`, `PAY`, `VCH`, `SLP`, `EXP`) dengan `allow_gap = 0` untuk `INV`, `DO`, `SPK`, `GRN` |
| `rf_adm_retention_policy` | K1–K9 sesuai AGENTS.md 7.15 (belum terkonfirmasi QA) |
| `rf_adm_setting` | `DLV.UNLINKED_DO_MAX_DAYS = 14`, `PRC.ALLOW_PO_WITHOUT_PR = 1`, `QMS.RETAIN_SAMPLE_DEFAULT = 0` |
| `rf_adm_reason_code` | Lihat 5.3 |
| `rf_adm_approval_rule` | Satu tingkat per jenis dokumen sesuai `PERMISSION_MATRIX.md` §6 |
| Grup, menu, pemetaan | Sesuai `PERMISSION_MATRIX.md` §2, §3, §4 |
| `rf_prc_uom` | `KG`, `G`, `L`, `ML`, `PCS`, `BTL`, `KRT`, `PLT`, `DRM` dan konversi umumnya |
| `rf_prc_storage_condition` | `AMBIENT`, `COOL`, `COLD` (diisi tim gudang) |

### 5.3 Kode alasan awal (usulan)

| Kategori | Kode |
|---|---|
| `ADJUST` | `STOCK_COUNT_VARIANCE`, `DAMAGED`, `EXPIRED`, `DATA_ENTRY_ERROR`, `OPENING_BALANCE` |
| `MANUAL_ENTRY` | `SCANNER_DAMAGED`, `LABEL_UNREADABLE`, `LABEL_MISSING` |
| `REPRINT` | `LABEL_DAMAGED`, `LABEL_LOST`, `DOCUMENT_LOST`, `COPY_REQUESTED` |
| `CANCEL` | `ENTRY_ERROR`, `CUSTOMER_REQUEST`, `SUPPLIER_REQUEST` |
| `HOLD` | `QUALITY_CONCERN`, `INVESTIGATION` |
| `OTHER` | `OTHER` (wajib teks) |

### 5.4 Templat impor Excel (kolom usulan)

| Templat | Kolom |
|---|---|
| **Item** | `item_code`, `item_name`, `item_type`, `physical_form`, `base_uom`, `uses_density`, `default_density`, `shelf_life_months`, `retest_months`, `storage_condition`, `is_qc_required`, `is_container_tracked`, `min_stock_qty`, `requires_retain_sample`; produk jadi: `brand_code`, `pack_size`, `pack_size_uom`, `pack_variant`, `units_per_carton`, `cartons_per_pallet` |
| **Pemasok** | `supplier_code`, `supplier_name`, `address`, `contact`, `payment_term`, `tax_id`, `qualification_status` |
| **Customer** | `customer_code`, `customer_name`, `relation_type`, `payment_term`, `tax_id`, `credit_limit`, `over_delivery_tolerance_pct`, `requires_fg_coa`, `bill_address`, `ship_address` |
| **Lokasi** | `location_code`, `warehouse_code`, `parent_location_code`, `location_name`, `location_type`, `storage_condition`, `is_pickable` |
| **Lembar opname saldo awal** | `location_code`, `item_code`, `lot_no` atau `supplier_lot_no`, `expiry_date`, `container_count`, `qty_per_container`, `qty_total`, `uom`, `owner_type`, `owner_customer_code`, `initial_quality_status` (default `QUARANTINE`) |

---

## 6. API M1

Rinci di `API_CONTRACT.md` §3.

| Controller | Fungsi pada M1 |
|---|---|
| `Auth` (`reauth`) | Autentikasi ulang |
| `AdmDocumentApproval`, `AdmStatusHistory`, `AdmLegalHold` | Kotak masuk persetujuan (`ADM-APPR-INBOX`), riwayat, legal hold |
| `GroupMenuAction`, `GroupDataScope` | Pemetaan izin aksi (kolom `action_code`) dan lingkup data |
| `AdmImport` (**baru**, ditambahkan ke kontrak) | Impor Excel master: `upload`, `validate`, `commit`, `rejected` |
| `Parameter` (bawaan) | Master `rf_*` sederhana |
| `PrcItem`, `SlsCustomer` | Master khusus |
| `PrcLot`, `PrcContainer`, `PrcStockBalance`, `PrcStockLedger`, `PrcStockReservation`, `PrcStockCount`, `PrcScan` | Stok |
| `DocDocument`, `DocFile`, `DocLabel`, `DocJob` | Dokumen, berkas, label |

> `AdmImport` dan `GroupMenuAction` adalah **penambahan kontrak**; keduanya diajukan lewat gerbang bagian 3 dan dicatat di `API_CONTRACT.md` §6 sebelum implementasi.

---

## 7. Halaman (UI) M1

Kode menu merujuk **`PERMISSION_MATRIX.md` §4** — satu sumber, tidak didefinisikan ulang di sini.

| Halaman | Pola | Menu (`PERMISSION_MATRIX` §4) |
|---|---|---|
| Daftar dan persetujuan **Item** | Halaman khusus mengikuti pola daftar dan persetujuan RyzCore | `PRC-ITEM-LST` |
| Daftar dan persetujuan **Customer** | Sama | `SLS-CUST-LST` |
| **Impor master** | Unggah → validasi → hasil → komit | `MST-IMPORT-LST` |
| **Saldo stok** dan **Kartu stok** | Daftar dengan filter | `PRC-STOCK-LST` |
| **Lot dan wadah** | Daftar dengan filter dan detail wadah (kartu drum) | `PRC-STOCK-LST` (tab) |
| **Opname** (daftar, form baris, persetujuan) | Form dengan baris dan input pindai | `PRC-COUNT-LST` |
| **Cek label** | Input pindai besar (mode sentuh), `DESIGN_SYSTEM.md` §5.4 | `PRC-SCAN-RES` |
| **Label** (cari, cetak, cetak ulang, nonaktifkan) | Daftar + dialog alasan | `DOC-LABEL-LST` |
| **Stiker status mutu** (lima status) | Daftar + cetak | `DOC-STATUS-LBL-LST` |
| **Dokumen terbit** (cari, cetak ulang) | Daftar + dialog alasan | `DOC-DOC-LST` |
| **Tugas persetujuan saya** | Daftar | `ADM-APPR-INBOX` |
| **Izin aksi grup**, **Lingkup data**, **Pemetaan Modul↔Grup** | Daftar dan persetujuan | `ADM-ACTION-LST`, `ADM-MODULE-MAP-LST` |
| **Pengaturan**, **Riwayat status**, **Legal hold** | Daftar dan persetujuan | `MNT-MENU-KULLA-LST` / `ADM-*` |
| Master sederhana `rf_*` | **Parameter maintenance bawaan** (tanpa halaman baru) | `MNT-PARAM-*` |
| **Aturan persetujuan** dan **Retensi** | **Parameter maintenance bawaan** (keputusan R1) | `MNT-PARAM-*` |

Mockup layar: hanya **Cek label** dan **Opname** yang butuh mockup sebelum dibangun; sisanya memakai pola bawaan. `TASKS.md` §7 mencatat 4 mockup lain sebagai kebutuhan M2–M3.

---

## 8. Skenario uji wajib M1

| ID | Skenario | Hasil yang diharapkan |
|---|---|---|
| T-01 | UPDATE atau DELETE pada ledger | Ditolak trigger |
| T-02 | Posting yang membuat saldo negatif | Ditolak (`STK_INSUFFICIENT_BALANCE`); saldo tidak berubah |
| T-03 | Dua pengguna serentak mengeluarkan dari wadah yang sama | Total tidak melebihi saldo; tidak ada saldo negatif |
| T-04 | Posting ulang dengan `Idempotency-Key` sama | Hasil sama; tidak ada transaksi kedua |
| T-05 | Kunci sama, isi berbeda | 409 `IDEMPOTENCY_KEY_REUSED` |
| T-06 | Saldo awal lewat opname `OPENING` yang disetujui | Ledger `OPENING_BALANCE`; saldo sama dengan jumlah opname |
| T-07 | Mencoba mengubah saldo langsung | Tidak ada jalur; hanya lewat posting |
| T-08 | Proyeksi saldo dibanding jumlah ledger | Selisih nol; pengujian memicu alarm bila sengaja dirusak |
| T-09 | Pembuat menyetujui dokumennya sendiri | Ditolak di service dan constraint |
| T-10 | Super-admin menyetujui dokumen yang dibuatnya | Tetap ditolak |
| T-11 | Pengguna hanya dengan flag tambah/ubah memanggil aksi sensitif | 403 |
| T-12 | Dokumen diajukan tanpa grup penyetuju | Ditolak `APPROVAL_NO_RULE` |
| T-13 | Reauth: token dipakai dua kali | Kedua kali ditolak |
| T-14 | Nomor dokumen `DO` dari 100 permintaan serentak | Unik, berurutan, tanpa celah |
| T-15 | Dokumen terbit dicetak ulang setelah master berubah | Isi identik |
| T-16 | Unggah berkas bertipe palsu dan path traversal | Ditolak |
| T-17 | Unduh berkas tanpa izin pada entitas pemilik | 403 atau 404 |
| T-18 | QR label tercetak pada tiga ukuran | Terbaca pemindai |
| T-19 | Startup produksi dengan placeholder secret | Gagal |
| T-20 | `sortColumn` di luar daftar putih; `pageSize` 1000 | 400; dibatasi 200 |
| T-21 | Impor master berkas yang sama dua kali | Tidak menggandakan |
| T-22 | Data dalam retensi atau legal hold dihapus job | Tidak terhapus |
| T-23 | Pencarian teks tertanam di UI | Tidak ada; semua dari katalog bahasa |
| **T-24** | **`Adjust` oleh grup `GUD-STAFF` tanpa persetujuan kedua** | **Ditolak; persetujuan `GUD-SUP` wajib (`ADJ-001`)** |
| **T-25** | **`Reverse` atas transaksi yang diposting sendiri** | **Ditolak; butuh persetujuan orang lain (`SEC-003`)** |
| **T-26** | **Reservasi pada wadah `QUARANTINE` dan `HOLD`** | **Ditolak `STK_STATUS_NOT_PASSED` (`QLT-002`)** |
| **T-27** | **Opname `OPENING` menetapkan status `LOLOS` tanpa persetujuan QC** | **Ditolak; status tetap `QUARANTINE` (SRS-M1-045)** |
| **T-28** | **Penyetuju membuka `ADM-APPR-INBOX` untuk dokumen di luar lingkupnya** | **Tidak tampil; akses langsung 404 (`SEC-004`)** |

---

## 9. Risiko dan asumsi M1

| # | Risiko atau asumsi | Penanganan |
|---|---|---|
| A1 | Asumsi skala 1 pabrik, 25 pengguna serentak (K2) | Angka dikoreksi tanpa mengubah desain |
| A2 | Perubahan pada berkas framework (izin, idempotency, amplop, bahasa, tema) | Setiap perubahan lewat gerbang bagian 3 dan tercatat di `API_CONTRACT` bagian 6 |
| A3 | Trigger dan constraint belum diuji di SQL Server yang dipakai | Uji pada database sekali pakai sejak M1-E02 |
| A4 | Tidak tersedia contoh formulir resmi | Formulir sederhana; versi templat baru menggantikan nanti |
| A5 | Kategori regulasi spesifik belum jelas | Retensi default; flag opsional |
| A6 | Parameter Engine mungkin belum mendukung kebutuhan tertentu (kunci komposit, menu terpisah) | Semua master memakai kunci tunggal; periksa pada M1-C01 |
| A7 | Nama tabel menu dan signature `PermissionService` masih `TBD` | `BASELINE.md` §2 dan §4 wajib diisi pada P1-02 sebelum M1-C01/C02 |
| A8 | ✅ **Selesai** — keputusan R1: `rf_adm_approval_rule` dan `rf_adm_retention_policy` adalah parameter maintenance | — |

---

## 10. Definisi selesai M1

Semua kebutuhan `SRS-M1-*` berstatus **Setuju** lulus kriteria penerimaannya; semua tes bagian 8 hijau; build dan migration terverifikasi pada database sekali pakai; dokumentasi diperbarui; tidak ada secrets di repositori; review supervisor selesai; demo 1.4 berjalan.

---

## 11. Keputusan untuk ditinjau (rekomendasi ★)

| # | Pertanyaan | Opsi | Rekomendasi |
|---|---|---|---|
| R1 | ✅ **DIPUTUSKAN:** `rf_adm_approval_rule` dan `rf_adm_retention_policy` masuk **parameter maintenance** | — | Diterapkan di SRS-M1-030, §5.1, dan §7 |
| R2 | Siapa penyetuju **master item** | (a) `PRC-MGR`; (b) `QC-SUP`; (c) keduanya (salah satu cukup) | ★ (c) |
| R3 | Siapa penyetuju **konfigurasi sistem** (aturan, izin, pengaturan) | `MGMT` atau `IT-ADMIN` lain | ★ `MGMT`, agar pembuat dan penyetuju berbeda |
| R4 | Penyetuju **opname saldo awal** | `GUD-SUP`, atau `GUD-SUP` + `FIN-MGR` | ★ `GUD-SUP` untuk operasional, `FIN-MGR` untuk opname `OPENING` karena berdampak nilai |
| R5 | Apakah **Sales** boleh melihat saldo stok | Ya (informasi ketersediaan) atau tidak | ★ Ya, hanya baca |
| R6 | Pemisahan **QC dan QA** sejak M1 pada grup | Dua kelompok terpisah sejak awal atau digabung sementara | ★ Terpisah (`QC-STAFF`/`QC-SUP` dan `QA-REV`/`QA-MGR`) agar pemisahan tugas diuji sejak awal |
| R7 | Kode alasan awal (5.3) | Setuju atau ubah | ★ Setuju sebagai titik awal |
| R8 | Kolom templat impor (5.4) | Setuju atau ubah | ★ Setuju sebagai titik awal |
| R9 | Satuan awal `rf_prc_uom` (5.2) | Setuju atau tambah | ★ Setuju; tambah sesuai kebutuhan |
| R10 | Target performa N01 dan N02 | Setuju atau ubah | ★ Setuju sebagai usulan |
| **R11** | ✅ **DIPUTUSKAN:** penyetuju SPK dan penyesuaian stok adalah **Supervisor** (`MFG-SUP`, `GUD-SUP`), bukan Manajer | — | Diterapkan di `PERMISSION_MATRIX` §6; `ADM-004` di AGENTS.md perlu dikoreksi lewat PR tersendiri |
| **R12** | ✅ **DIPUTUSKAN:** satu pengguna **hanya satu `group_id`** — dua grup operasional **tidak diizinkan** | — | Diterapkan sebagai constraint di `um_user_group`; dibutuhkan oleh T-24/T-25 |
| **R13** | **Cakupan modul DOC** untuk semua grup operasional | (a) Semua; (b) hanya `IT-ADMIN` + grup berkebutuhan cetak | ★ **(b)**, mempersempit permukaan akses berkas (`PERMISSION_MATRIX.md` §9 butir 4) — **belum diputuskan** |

---

## 12. Riwayat revisi

| Versi | Tanggal | Catatan |
|---|---|---|
| 0.1 | 2026-11-24 | Draft awal: ruang lingkup M1, 44 kebutuhan `SRS-M1-*`, tabel migration, seed, kode alasan, templat impor, katalog API dan halaman, 23 skenario uji, risiko, definisi selesai, 10 keputusan |
| 0.2 | 2026-12-03 | Sinkronisasi dengan `PERMISSION_MATRIX.md` v0.1, `DESIGN_SYSTEM.md` v0.4, `WORKSPACE_SPEC.md`, AGENTS.md v1.0: `um_group_menu_action` → kolom `action_code` pada `um_group_menu`; kode grup dan menu memakai satu sumber (matriks); status mutu menjadi lima lencana (Hold ≠ Ditolak); scope P2-01/P2-02 dan `[RequireModuleAccess]` dikeluarkan dari M1; lisensi font masuk SRS-M1-005; kebutuhan baru SRS-M1-028, -049, -058, N07; skenario T-24 s.d. T-28; asumsi A7–A8; keputusan R11–R13 |
