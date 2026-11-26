# TECH_DESIGN — Kulla ERP Manufacturing

> Status: **DRAFT v0.1** (24 Nov 2026) — rancangan database untuk ditinjau technical supervisor.
> Dasar: PRD Kulla v0.1, AGENTS.md v0.3, skill `ryzcore-skill`, dan `FRAMEWORK-REFERENCE.md` RyzCore.
> Cakupan dokumen ini: **rancangan tabel**. Belum ada kode, migration, atau stored procedure yang dibuat atau dijalankan.

## 0. Perubahan dari PRD v0.1 dan keputusan terbaru

| # | Perubahan | Dampak di dokumen ini |
|---|---|---|
| 1 | **Software akuntansi belum ditentukan, integrasi dibuang.** Diganti dengan **ekspor Excel atau CSV berdelimiter pipa (`\|`)** | Tidak ada `IAccountingGateway`, outbox akuntansi, atau tabel pemetaan akun. Diganti `rf_export_template`, `tb_data_export`, `tb_data_export_item` (4.1). Rekonsiliasi menjadi laporan status ekspor dan total kontrol |
| 2 | **Bentuk fisik produk: solid dan liquid** (PRD awal menyebut liquid dan semi-solid) | `rf_item.physical_form` mendukung `LIQUID`, `SEMI_SOLID`, `SOLID`. Densitas wajib hanya bila item dihitung massa-volume. **Perlu konfirmasi:** apakah semi-solid tetap ada (TQ-01) |
| 3 | Kategori regulasi (kosmetik, obat, pangan) **belum dijawab** | Tidak mengubah struktur tabel. Retensi memakai default 7.15 AGENTS.md, dikonfigurasi di `rf_retention_policy` |

Dua pembaruan terkait (PRD bagian FIN dan AGENTS.md 7.18) mengikuti perubahan nomor 1 dan dicatat di bagian 8.

## 1. Tujuan dan batas dokumen

- Menerjemahkan kebutuhan PRD menjadi **struktur tabel SQL Server** yang konsisten dengan RyzCore.
- Menetapkan konvensi data lintas modul (kunci, tipe, status, proyeksi, konkurensi, idempotency).
- Memetakan setiap kebutuhan PRD ke tabel yang memenuhinya (bagian 6).
- **Di luar cakupan:** desain API, halaman Blazor, stored procedure terperinci, dan rencana migrasi data awal (dokumen turunan).

Rancangan ini mengikuti aturan skill RyzCore: nama tabel dan kelas entity `lower_snake_case`, master `rf_*` lewat parameter maintenance, migration baru untuk setiap perubahan skema, dan tidak ada perubahan pada migration yang sudah diterapkan.

## 2. Konvensi database

### 2.1 Dua database

| Database | Isi | Catatan |
|---|---|---|
| Utama (`DefaultConnection`) | Semua tabel bisnis Kulla di dokumen ini | `KullaDbContext` |
| Audit/log (`AuditLogConnection`) | `tb_audit_trail`, `tb_audit_trail_detail`, `tb_log`, `tb_log_activity` | Tidak diubah |

Tabel baru Kulla semuanya masuk database **utama**. Riwayat kritis (ledger, status mutu, tanda tangan) **tidak** ditaruh di database audit karena harus atomik dengan transaksi (`AUD-002`).

### 2.2 Prefix dan pewarisan kelas

| Prefix | Dipakai untuk | Pewarisan entity | Cara dikelola |
|---|---|---|---|
| `rf_` | Master dan referensi sederhana | `BaseEntity` | **Parameter maintenance** (maker dan approval) lewat `ParameterSeeder.Cards`; tidak ada halaman CRUD |
| `rf_` (kompleks) | Master dengan anak atau aturan khusus (mis. `rf_customer` dengan alamat) | `BaseEntity` | Halaman khusus dengan maker-checker `temp_<nama>_pending`; **pengecualian yang diajukan** (TQ-02) |
| `tb_` dokumen | SO, PO, SPK, DO, invoice, dan sebagainya | `BaseEntity` (butuh persetujuan) atau `BaseAuditEntity` | Layanan dan halaman bisnis |
| `tb_` immutable | Ledger stok, riwayat status, tanda tangan, snapshot, log cetak | **Tanpa kelas dasar** | Hanya insert. `isDeleted` tidak dipakai (`AUD-005`) |
| `enum_` | Nilai enumerasi referensi | Mengikuti pola `enum_*` bawaan | Seeder |
| `temp_*_pending` | Staging maker-checker | Pola bawaan | Hanya untuk fitur CRUD yang memakainya |
| `um_` | Pengguna dan akses | Bawaan RyzCore | Hanya penambahan `um_group_menu_action` dan `um_group_data_scope` |

Aturan RyzCore yang tetap berlaku: properti entity turunan `lower_snake_case`, kolom dasar (`isActive`, `createdBy`, dan seterusnya) tidak diulang, kolom dasar nullable, satu kelas per file, kelas dan file bernama sama dengan tabel.

### 2.3 Kunci primer

| Jenis tabel | Kunci | Alasan |
|---|---|---|
| `rf_*` | `<entitas>_code varchar(50)` huruf besar | Aturan skill: master memakai kode string; FK memakai tipe dan nilai yang sama |
| Dokumen (`tb_*`) | `id bigint identity` + **nomor bisnis unik** (`xxx_no varchar(50)`) | ID stabil untuk relasi, nomor terbaca manusia untuk dokumen |
| Baris (`*_line`) | `id bigint identity` + `<header>_id` dan `line_no` unik per header | |
| Ledger | `id bigint identity` | Urutan penulisan |
| Tabel penghubung | `id bigint identity` + indeks unik pada pasangan kunci | |

### 2.4 Tipe data standar

| Kebutuhan | Tipe | Aturan |
|---|---|---|
| Kuantitas, bobot, volume | `decimal(18,4)` | `UNT-005`; deklarasi eksplisit lewat `[Column(TypeName="decimal(18,4)")]` (`UNT-006`) |
| Densitas | `decimal(18,6)` | Per batch/lot; ikut di snapshot |
| Uang | `decimal(18,2)` | Harga satuan juga `decimal(18,2)` (TQ-03) |
| Persentase (toleransi, yield) | `decimal(9,4)` | Usulan, konvensi tambahan |
| Faktor konversi satuan | `decimal(18,8)` | Usulan, konvensi tambahan |
| Hitungan unit (botol, karton) | `bigint` | Bilangan bulat |
| Waktu kejadian bisnis | `datetime2(3)`, **UTC**, diisi server | `TRX-007`; kolom bernama `*_at` |
| Tanggal bisnis | `date` | Tanggal faktur, kedaluwarsa, periode |
| Kode status | `varchar(30)` dengan FK ke `enum_*` | |
| Teks pendek | `varchar(n)` untuk kode, `nvarchar(n)` untuk teks bebas | Panjang eksplisit |
| Snapshot dan JSON | `nvarchar(max)` dengan `CHECK (ISJSON(...)=1)` | Hanya untuk snapshot dokumen (`DOC-001`) |
| Token konkurensi | `rowversion` (`[Timestamp] byte[] row_version`) | Header dokumen dan baris saldo |

**Catatan penting:** audit bawaan RyzCore mengisi `createdDate` dan `modifiedDate` dengan `DateTime.Now` (waktu lokal server), bukan UTC. Karena itu setiap kejadian bisnis di Kulla memakai kolom `*_at` UTC sendiri. Kolom dasar tetap dipakai apa adanya untuk audit umum (TQ-04).

### 2.5 Kolom proyeksi (P)

Beberapa angka adalah **hasil hitung** menurut PRD (mis. kuantitas terkirim SO, saldo). Rancangan ini menyimpannya sebagai **kolom proyeksi** agar cepat dibaca, dengan aturan:

1. Ditandai **(P)** di spesifikasi tabel.
2. Hanya diubah oleh kode yang menulis transaksi sumbernya, **dalam transaksi yang sama**.
3. Tidak pernah diisi dari input pengguna atau API.
4. Ada **job verifikasi** yang membandingkan proyeksi dengan penjumlahan sumber, dan hasil selisih menjadi alarm.
5. Constraint `CHECK` menjaga invarian dasar (tidak negatif, tidak melebihi pesanan).

### 2.6 Status dan enumerasi

Status memakai kode string dengan FK ke tabel `enum_*`. Satu tabel `enum_doc_status` bersama dengan kunci `(status_group, status_code)` melayani semua status dokumen agar tidak membuat puluhan tabel; enumerasi yang dipakai lintas modul punya tabel sendiri (daftar di bagian 9).

### 2.7 Proteksi di level database

| Mekanisme | Diterapkan pada |
|---|---|
| Trigger `INSTEAD OF UPDATE, DELETE` yang melempar error | `tb_stock_ledger`, `tb_status_history`, `tb_esignature`, `tb_document_snapshot`, `tb_document_print_log`, `tb_label_print_log`, `tb_quality_decision` |
| `CHECK (qty_on_hand >= 0)`, `CHECK (qty_reserved >= 0 AND qty_reserved <= qty_on_hand)` | `tb_stock_balance` (`STK-004`, `STK-006`) |
| `CHECK (qty_invoiced <= qty)` | `tb_delivery_order_line` (`DLV-004`) |
| `UNIQUE` | Nomor dokumen, label, kunci idempotency, pasangan penghubung |
| Hak akses akun aplikasi | Tidak diberi `UPDATE/DELETE` langsung pada tabel immutable (di luar migration) |

### 2.8 Konkurensi dan posting stok

Semua pergerakan stok melewati **satu layanan posting** (usulan `StockPostingService` di Application, implementasi di Infrastructure). Algoritma:

```text
1. Mulai transaksi (IUnitOfWork.BeginTransactionAsync).
2. Periksa tb_idempotency_key (scope, key). Jika sudah sukses: kembalikan hasil lama.
3. Urutkan baris posting menurut balance_key (mencegah deadlock).
4. Untuk tiap baris:
   a. UPDATE tb_stock_balance
        SET qty_on_hand = qty_on_hand + @delta, ...
      WHERE balance_key = @key AND qty_on_hand + @delta >= 0;
      -- satu pernyataan atomik; 0 baris terpengaruh = saldo tidak cukup -> tolak
   b. Jika baris saldo belum ada dan delta positif: INSERT dengan penanganan
      duplikat (UNIQUE balance_key), lalu ulangi 4a.
   c. INSERT tb_stock_ledger (baris tak berubah) dengan balance_after.
5. Perbarui proyeksi terkait (mis. qty_received, qty_consumed) dan tb_status_history.
6. Simpan hasil idempotency, commit.
7. Jika error 1205 (deadlock) atau konflik rowversion: ulangi dengan batas percobaan.
```

Dasar keputusan: `UPDATE ... WHERE qty_on_hand + @delta >= 0` adalah satu pernyataan atomik sehingga dua pengguna serentak tidak dapat melewati batas saldo, dan constraint `CHECK` menjadi pengaman kedua (`TRX-004`, `TRX-005`). Header dokumen yang diedit banyak orang memakai `row_version`.

### 2.9 Idempotency

`tb_idempotency_key(scope, idem_key, user_id)` unik. Klien membawa kunci pada setiap aksi yang mengubah stok atau uang; kunci dibuat di sisi klien per niat pengguna (bukan per percobaan). Constraint unik di database yang menjadi jaminan, bukan cache (`TRX-002`). Kunci kedaluwarsa dibersihkan oleh job, bukan dihapus saat transaksi.

### 2.10 Migration dan seeding

- Migration baru di `Infrastructure/Migrations/Main`, satu per kelompok milestone (daftar 3.2). Tidak ada penyuntingan migration yang sudah diterapkan.
- Trigger, constraint `CHECK`, dan indeks yang tidak dapat diungkapkan di EF ditulis sebagai SQL di dalam migration (`migrationBuilder.Sql`).
- Seed: `enum_*`, `rf_reason_code`, `rf_document_type`, `rf_retention_policy`, `enum_permission_action`, dan kartu parameter lewat `ParameterSeeder`.
- Daftar kartu parameter harus sinkron di tiga tempat sesuai skill: `ParameterSeeder.Cards`, `ParameterEngineService.AllowedTables`, dan stored procedure `usp_parameter_sytem_save` dan `usp_parameter_sytem_approval`.

Ceklis untuk setiap tabel baru: file entity di `Domain/Entities/<nama>.cs`, `DbSet` dan `HasKey`/`HasIndex` di `KullaDbContext`, migration, kartu parameter (untuk `rf_*` sederhana), dan pengujian.

## 3. Peta tabel

### 3.1 Inventaris per modul

Jumlah tabel baru sekitar **160**. Tabel bertanda ★ dirinci kolomnya di bagian 4; sisanya diberi daftar kolom ringkas.

| Modul | Tabel |
|---|---|
| **Fondasi dan ADM** | `um_group_menu_action`★, `um_group_data_scope`, `enum_permission_action`, `rf_approval_rule`, `tb_document_approval`★, `tb_esignature`★, `tb_status_history`★, `tb_idempotency_key`★, `tb_outbox_message`, `rf_reason_code`, `rf_retention_policy`★, `tb_legal_hold` |
| **Dokumen, label, file, ekspor** | `rf_document_type`★, `tb_document_sequence`★, `rf_document_template`, `tb_document`★, `tb_document_snapshot`★, `tb_document_print_log`, `tb_file`★, `tb_label`★, `tb_label_print_log`, `rf_label_template`, `rf_export_template`, `tb_data_export`★, `tb_data_export_item` |
| **Master** | `rf_uom`, `rf_uom_conversion`, `rf_storage_condition`, `rf_item`★, `rf_item_fg`, `rf_brand`, `rf_supplier`, `rf_customer`★, `rf_customer_address`, `rf_payment_term`, `rf_currency`, `rf_tax_code`, `rf_plant`, `rf_warehouse`, `rf_location`★, `rf_equipment`, `rf_wip_compatibility`★, `rf_receiving_check`, `rf_line_clearance_check`, `rf_test_parameter`, `rf_test_method`, `rf_batch_review_check`, `rf_deviation_class`, `rf_complaint_category`, `rf_bank_account`, `rf_sampling_plan` |
| **PRC dan stok** | `tb_purchase_request`, `tb_purchase_request_line`, `tb_purchase_order`★, `tb_purchase_order_line`★, `tb_po_line_pr_line`, `tb_goods_receipt`★, `tb_goods_receipt_line`★, `tb_goods_receipt_inspection`, `tb_lot`★, `tb_container`★, **`tb_stock_ledger`★**, **`tb_stock_balance`★**, `tb_stock_reservation`★, `tb_stock_transfer`, `tb_stock_transfer_line`, `tb_stock_adjustment`, `tb_stock_adjustment_line`, `tb_stock_count`, `tb_stock_count_line`, `tb_disposal`, `tb_disposal_line`, `tb_supplier_return`, `tb_supplier_return_line` |
| **MFG** | `tb_formula`, `tb_formula_version`★, `tb_formula_ingredient`★, `tb_formula_process_step`, `tb_formula_version_spec`, `tb_bom_version`★, `tb_bom_component`, `tb_production_order`★, `tb_production_order_material`, `tb_line_clearance`, `tb_line_clearance_item`, `tb_batch`★, **`tb_batch_consumption`★**, `tb_batch_relation`★, `tb_weighing_record`★, `tb_process_step_record`, `tb_process_parameter_record`, `tb_production_output`★, `tb_wip_merge`, `tb_wip_merge_source`, `tb_filling_record`, `tb_packaging_reconciliation`, `tb_label_verification`, `tb_carton`, `tb_pallet`★, `tb_stage_reconciliation`★, `tb_equipment_cleaning_status` |
| **QMS** | `tb_specification`, `tb_specification_version`★, `tb_specification_parameter`★, `tb_qc_sample`★, `tb_qc_inspection`★, `tb_qc_result`★, `tb_oos_investigation`, **`tb_quality_decision`★**, `tb_batch_review`★, `tb_batch_review_item`, `tb_deviation`★, `tb_deviation_impact`, `tb_capa`, `tb_capa_action`, `tb_capa_effectiveness_check`, `tb_complaint`, `tb_quality_link`, `tb_recall`, `tb_recall_item` |
| **SLS dan DLV** | `tb_sales_order`★, `tb_sales_order_line`★, `tb_sales_order_toll_material`, `tb_delivery_order`★, `tb_delivery_order_line`★, `tb_delivery_pick`, **`tb_do_so_link`★**, `tb_delivery_return`, `tb_delivery_return_line` |
| **FIN** | `tb_finance_period`, `tb_sales_invoice`★, `tb_sales_invoice_line`, `tb_ar_receipt`★, `tb_ar_receipt_allocation`, `tb_supplier_bill`★, `tb_supplier_bill_line`, `tb_ap_payment`, `tb_ap_payment_allocation` |
| **SUP (M6)** | `rf_department`, `rf_position`, `tb_employee`, `rf_shift`, `tb_attendance_daily`, `rf_leave_type`, `tb_leave_request`, `tb_overtime_request`, `rf_payroll_component`, `tb_salary_profile`, `tb_payroll_run`, `tb_payroll_item`, `rf_expense_category`, `tb_expense_claim`, `tb_expense_claim_line`, `tb_petty_cash_transaction`, `rf_training_course`, `tb_training_record` |

### 3.2 Tabel per milestone (migration)

| Migration | Milestone | Isi |
|---|---|---|
| `Kulla_M1_Foundation` | M1 | Enum, ADM tambahan, dokumen, file, label, ekspor, retensi, idempotency, master inti (`rf_uom`, `rf_item`, `rf_location`, dan seterusnya), `tb_lot`, `tb_container`, ledger, saldo, reservasi |
| `Kulla_M2_Procurement_Production` | M2 | PR, PO, penerimaan, stok (transfer, penyesuaian, opname, pemusnahan, retur), spesifikasi dan QC bahan masuk, formula, BOM, SPK, batch, penimbangan, mixing, WIP |
| `Kulla_M3_Quality_Fill_Pack` | M3 | IPC, QC WIP dan FG, OOS, deviasi, CAPA, komplain, tinjauan batch dan Rilis QA, filling, packing, rekonsiliasi, recall |
| `Kulla_M4_Commercial` | M4 | SO, DO, penghubung DO-SO, retur customer |
| `Kulla_M5_Finance` | M5 | Invoice, AR, AP, pembayaran, periode |
| `Kulla_M6_Support` | M6 | HR, absensi, payroll, pengeluaran operasional, pelatihan |

Catatan: master dan stok dibutuhkan sejak M1 karena ledger adalah fondasi. Ledger, saldo, dan label **tidak boleh** menunggu modul bisnis.

### 3.3 Kelas retensi per kelompok tabel

Mengikuti 7.15 AGENTS.md. Kolom ini menjadi acuan isi `rf_retention_policy`.

| Kelas | Tabel |
|---|---|
| K1 Keuangan | `tb_sales_invoice*`, `tb_ar_*`, `tb_supplier_bill*`, `tb_ap_*`, `tb_purchase_order*`, `tb_goods_receipt*`, `tb_payroll_*`, `tb_data_export*` |
| K2 Batch dan mutu | `tb_batch*`, `tb_production_order*`, `tb_weighing_record`, `tb_process_*`, `tb_filling_record`, `tb_qc_*`, `tb_quality_decision`, `tb_batch_review*`, `tb_deviation*`, `tb_capa*`, `tb_complaint`, `tb_recall*`, `tb_esignature` |
| K3 Ledger dan ketertelusuran | `tb_stock_ledger`, `tb_lot`, `tb_container`, `tb_batch_consumption`, `tb_batch_relation`, `tb_label*`, `tb_carton`, `tb_pallet`, `tb_delivery_order*`, `tb_do_so_link` |
| K4 Lampiran | `tb_file` (mengikuti pemilik) |
| K5 Audit | `tb_status_history`, `tb_document_approval`, audit bawaan |
| K6 Log | `tb_log`, `tb_log_activity`, `tb_outbox_message` |
| K7 Master | `rf_*` (selama masih dirujuk) |
| K8 HR | `tb_employee`, `tb_attendance_daily`, `tb_leave_request` (tidak dihapus otomatis, `RET-008`) |
| K9 Sementara | pratinjau dokumen, berkas karantina ditolak, `tb_idempotency_key` kedaluwarsa |

## 4. Rancangan tabel

**Catatan notasi.** `PK` kunci primer, `FK` kunci asing, `UQ` unik, `(P)` kolom proyeksi (2.5), `BaseEntity` dan `BaseAuditEntity` berarti kolom dasar RyzCore **tidak ditulis ulang**. Kolom `row_version` ditulis sebagai `rowversion`. Tabel yang ditandai *immutable* tidak mewarisi kelas dasar dan hanya menerima `INSERT`.

### 4.1 Fondasi, administrasi, dokumen, label, file, dan ekspor

#### um_group_menu_action ★ (BaseEntity)

Izin aksi sensitif (D5, AGENTS.md 7.12b). Tabel baru di rumpun `um_*`; tidak mengubah `um_user_group` dan flag yang ada.

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `group_id` | varchar(20) | FK `um_group_app`, mengikuti `um_group_menu` |
| `menu_id` | bigint | FK `um_menu`, mengikuti `um_group_menu` |
| `action_code` | varchar(30) | FK `enum_permission_action` |

UQ `(group_id, menu_id, action_code)`. `IPermissionService` membaca tabel ini **hanya** untuk aksi bertanda sensitif. Grup `00` tidak mem-bypass pemisahan tugas dan tanda tangan (`SEC-006`). Cara perubahan izin masuk maker-checker mengikuti alur `um_group_menu` yang ada dan harus dibaca dulu sebelum desain final (TQ-05).

`enum_permission_action`: `action_code` PK varchar(30), `action_name`, `is_sensitive`, `requires_reauth`, `requires_second_approver`. Seed: `POST`, `REVERSE`, `ADJUST`, `REPRINT`, `MANUAL_ENTRY`, `VERIFY`, `VIEW_CONFIDENTIAL`, `RELEASE`, `SIGN`.

`um_group_data_scope` (BaseEntity): `id` PK, `group_id` FK, `scope_type` varchar(20) (`CUSTOMER`, `PLANT`), `scope_code` varchar(50); UQ `(group_id, scope_type, scope_code)`. Dipakai query service untuk membatasi formula dan data customer maklon (`SEC-004`).

`rf_approval_rule` (BaseEntity, parameter maintenance): `approval_rule_code` PK, `doc_type_code` FK, `level_no` int, `min_amount` decimal(18,2) null, `max_amount` decimal(18,2) null, `approver_group_id` varchar(20), `requires_signature` bit. Ambang nilai masih **[TERBUKA]** (PRD Q-17), sehingga tabel disiapkan tetapi seed kosong.

#### tb_document_approval ★ (BaseAuditEntity)

Catatan persetujuan independen per dokumen, dipakai lintas modul (SO, PR, PO, SPK, invoice, penyesuaian stok).

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `doc_type_code` | varchar(20) | FK `rf_document_type` |
| `doc_id` | bigint | ID dokumen sumber |
| `doc_no` | varchar(50) | Salinan nomor untuk pencarian |
| `level_no` | int | Tingkat persetujuan |
| `approval_rule_code` | varchar(50) null | FK `rf_approval_rule` |
| `requested_by` | varchar(100) | Pembuat dokumen |
| `requested_at` | datetime2(3) | UTC |
| `approver_user_id` | varchar(100) null | |
| `decision` | varchar(20) | `PENDING`, `APPROVED`, `REJECTED`, `CANCELLED` |
| `decided_at` | datetime2(3) null | |
| `reason` | nvarchar(500) null | |
| `esignature_id` | bigint null | FK `tb_esignature` |

UQ `(doc_type_code, doc_id, level_no)`. **`CHECK (approver_user_id IS NULL OR approver_user_id <> requested_by)`** menegakkan "pembuat tidak boleh menyetujui" di level database (`SEC-003`), selain di service.

#### tb_esignature ★ (immutable)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `user_id` | varchar(100) | |
| `doc_type_code`, `doc_id`, `doc_no` | varchar, bigint, varchar | Dokumen yang ditandatangani |
| `meaning` | varchar(30) | `AUTHORED`, `REVIEWED`, `APPROVED`, `VERIFIED`, `RELEASED` |
| `document_hash` | char(64) | SHA-256 isi yang ditandatangani (`AUD-003`) |
| `signed_at` | datetime2(3) | UTC server |
| `auth_method` | varchar(20) | `PASSWORD_REAUTH` atau `MFA` |
| `ip_address` | varchar(45) null | |
| `session_id` | varchar(100) null | |

Indeks `(doc_type_code, doc_id)`. Hanya `INSERT`.

#### tb_status_history ★ (immutable)

Riwayat perubahan status entitas apa pun yang kritis, **ditulis dalam transaksi yang sama** dengan perubahannya (`AUD-002`).

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `entity_type` | varchar(50) | mis. `PRODUCTION_ORDER`, `SALES_ORDER` |
| `entity_id` | bigint | |
| `from_status`, `to_status` | varchar(30) | |
| `reason_code` | varchar(50) null | FK `rf_reason_code` |
| `reason_text` | nvarchar(500) null | |
| `actor_user_id` | varchar(100) | |
| `changed_at` | datetime2(3) | UTC |
| `txn_id` | uniqueidentifier null | Mengikat ke transaksi ledger bila ada |

Indeks `(entity_type, entity_id, id)`. Perubahan **status mutu** memakai `tb_quality_decision` (4.5), bukan tabel ini.

#### tb_idempotency_key ★ (BaseAuditEntity)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `scope` | varchar(60) | Nama aksi, mis. `GR_POST`, `DO_CONFIRM` |
| `idem_key` | varchar(100) | Kunci dari klien |
| `user_id` | varchar(100) | |
| `request_hash` | char(64) | Mendeteksi kunci sama dengan isi berbeda |
| `status` | varchar(15) | `IN_PROGRESS`, `SUCCEEDED`, `FAILED` |
| `result_ref_type`, `result_ref_id` | varchar(50), bigint null | Hasil yang dikembalikan |
| `created_at`, `completed_at`, `expires_at` | datetime2(3) | |

UQ `(scope, idem_key, user_id)`. `IN_PROGRESS` menangani dua request identik yang tiba serentak.

`tb_outbox_message` (tanpa kelas dasar): `id` PK, `message_type` varchar(80), `payload` nvarchar(max), `created_at`, `available_at`, `processed_at` null, `attempts` int, `last_error` nvarchar(2000) null, `status` varchar(15); indeks `(status, available_at)`. Dipakai untuk serah-terima transaksional ke Hangfire (`INF-002`).

`rf_reason_code` (BaseEntity, parameter maintenance): `reason_code` PK, `reason_category` varchar(30) (`ADJUST`, `MANUAL_ENTRY`, `REPRINT`, `HOLD`, `REJECT`, `FEFO_OVERRIDE`, `CANCEL`, `SHORT_CLOSE`, `DISPOSAL`, `OTHER`), `reason_name`, `requires_text` bit.

#### rf_retention_policy ★ (BaseEntity, parameter maintenance)

| Kolom | Tipe | Catatan |
|---|---|---|
| `retention_class_code` | varchar(10) | PK: `K1` sampai `K9` (3.3) |
| `class_name` | nvarchar(100) | |
| `retention_years` | int null | Null = belum ditetapkan (mis. K8) |
| `min_months_after_expiry` | int null | Untuk K2: kedaluwarsa + 12 bulan |
| `trigger_type` | varchar(20) | `FISCAL_YEAR_END`, `BATCH_RELEASE`, `EVENT_DATE`, `NONE` |
| `hot_years` | int null | Usulan 2 tahun (`RET-004`) |
| `auto_purge_allowed` | bit | Default 0; K8 tetap 0 (`RET-008`) |
| `legal_basis` | nvarchar(300) null | |
| `is_confirmed` | bit | Konfirmasi QA/Finance sebelum go-live |

`tb_legal_hold` (BaseAuditEntity): `id` PK, `hold_no` UQ, `scope_type` varchar(20), `entity_type` null, `entity_id` null, `reason` nvarchar(500), `placed_by`, `placed_at`, `released_by` null, `released_at` null. Job penghapusan wajib memeriksa tabel ini (`RET-003`).

#### rf_document_type ★ (BaseEntity, parameter maintenance)

| Kolom | Tipe | Catatan |
|---|---|---|
| `doc_type_code` | varchar(20) | PK: `PR`, `PO`, `GRN`, `SPK`, `SO`, `DO`, `INV`, `PAY`, `EXP`, dan seterusnya |
| `doc_type_name` | nvarchar(100) | |
| `prefix` | varchar(10) | |
| `number_format` | varchar(60) | mis. `{prefix}/{yyyy}/{seq:00000}` |
| `reset_period` | varchar(10) | `NONE`, `YEAR`, `MONTH` |
| `allow_gap` | bit | Penomoran boleh bercelah (**[TERBUKA]** PRD Q-19) |
| `requires_snapshot` | bit | |
| `default_template_code` | varchar(50) null | |
| `default_language` | varchar(5) | `id` |

#### tb_document_sequence ★ (tanpa kelas dasar)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `doc_type_code` | varchar(20) | FK |
| `period_key` | varchar(8) | `2026`, `202611`, atau `ALL` |
| `last_number` | bigint | |
| `row_version` | rowversion | |

UQ `(doc_type_code, period_key)`. Alokasi: `UPDATE ... SET last_number = last_number + 1 OUTPUT inserted.last_number`. Bila `allow_gap = 0`, nomor dialokasikan **di dalam transaksi yang sama** dengan penyisipan dokumen (rollback ikut mengembalikan nomor). Tabel `proc_seq` bawaan tidak dipakai untuk nomor dokumen karena tidak memiliki kunci unik per jenis dan periode.

`rf_document_template`: `template_key` varchar(80) PK (`<kode>:<versi>`), `template_code`, `version` int, `doc_type_code` FK, `language` varchar(5), `content_checksum` char(64), `effective_from` date, `is_active`. Isi template (HTML dan CSS cetak) tersimpan di repositori dan dikirim bersama aplikasi; tabel mencatat versi dan checksum agar dokumen dapat merujuknya (`DOC-003`).

#### tb_document ★ (immutable setelah terbit; tanpa kelas dasar)

Registri dokumen terbit.

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `doc_type_code` | varchar(20) | FK |
| `doc_no` | varchar(50) | |
| `revision_no` | int | 0 untuk terbitan pertama |
| `source_entity_type`, `source_entity_id` | varchar(50), bigint | Entitas sumber |
| `status` | varchar(15) | `ISSUED`, `SUPERSEDED`, `VOID` |
| `template_key` | varchar(80) | FK `rf_document_template` |
| `language` | varchar(5) | Tercatat di snapshot (`I18N-004`) |
| `issued_at`, `issued_by` | datetime2(3), varchar(100) | |
| `file_id` | bigint null | FK `tb_file` (PDF terbit) |
| `supersedes_document_id` | bigint null | FK diri sendiri (revisi) |
| `document_hash` | char(64) | |

UQ `(doc_type_code, doc_no, revision_no)`; indeks `(source_entity_type, source_entity_id)`. Koreksi berarti baris baru dengan `revision_no` lebih tinggi; baris lama menjadi `SUPERSEDED` (satu-satunya kolom yang boleh berubah, lewat prosedur khusus).

`tb_document_snapshot` (immutable): `id` PK, `document_id` UQ FK, `schema_version` int, `snapshot_json` nvarchar(max) dengan `CHECK (ISJSON(snapshot_json)=1)`, `snapshot_hash` char(64), `created_at`. Isi: nama dan alamat customer, harga, versi formula, nomor lot, densitas, bahasa (`DOC-001`).

`tb_document_print_log` (immutable): `id` PK, `document_id` FK, `action` varchar(15) (`PRINT`, `REPRINT`, `DOWNLOAD`), `reason_code` null, `user_id`, `at`, `ip_address`.

#### tb_file ★ (BaseAuditEntity)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `file_key` | varchar(200) | UQ; ID acak, bukan nama asli (`FIL-004`) |
| `storage_provider` | varchar(10) | `LOCAL` sekarang, `S3` kemudian |
| `original_name` | nvarchar(260) | |
| `content_type` | varchar(100) | Tervalidasi dari isi (`FIL-007`) |
| `size_bytes` | bigint | |
| `sha256` | char(64) | Diverifikasi saat unduh |
| `owner_entity_type`, `owner_entity_id` | varchar(50), bigint | |
| `file_role` | varchar(20) | `COA`, `ATTACHMENT`, `POD`, `EVIDENCE`, `DOCUMENT_PDF`, `EXPORT` |
| `version` | int | |
| `scan_status` | varchar(10) | `PENDING`, `CLEAN`, `INFECTED`, `SKIPPED` |
| `is_readonly` | bit | Dokumen terbit tidak ditimpa (`FIL-006`) |

Indeks `(owner_entity_type, owner_entity_id)`. Pengunduhan hanya lewat endpoint terotorisasi (`FIL-003`).

#### tb_label ★ (BaseAuditEntity)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `label_code` | varchar(40) | UQ; **satu-satunya isi QR** (`LBL-001`) |
| `label_type` | varchar(20) | `RAW_CONTAINER`, `WEIGHED_CONTAINER`, `WIP_DRUM`, `CARTON`, `PALLET`, `LOCATION` |
| `entity_type`, `entity_id` | varchar(50), bigint | Wadah, karton, palet, atau lokasi |
| `status` | varchar(10) | `ACTIVE`, `VOID`, `REPLACED` |
| `printed_count` | int | (P) dari `tb_label_print_log` |
| `voided_at`, `voided_reason` | datetime2(3), nvarchar(200) null | Label rusak dinonaktifkan, tidak dihapus (`LBL-002`) |

UQ terfilter `(entity_type, entity_id, label_type) WHERE status = 'ACTIVE'`: satu label aktif per objek. `tb_label_print_log` (immutable): `id`, `label_id` FK, `action` (`PRINT`, `REPRINT`), `reason_code`, `printer_code` null, `copies` int, `printed_by`, `printed_at`. `rf_label_template` (BaseEntity): `label_template_code` PK, `label_type`, `width_mm`, `height_mm` decimal(9,2), `printer_profile`, `template_path`.

#### Ekspor Excel dan CSV berpipa (pengganti integrasi akuntansi)

`rf_export_template` ★ (BaseEntity): `export_code` PK, `export_name`, `entity_type` varchar(30) (`SALES_INVOICE`, `SUPPLIER_BILL`, `AR_RECEIPT`, `AP_PAYMENT`, `STOCK_BALANCE`, ...), `file_format` varchar(10) (`XLSX`, `CSV_PIPE`), `delimiter` char(1) default `\|`, `include_header` bit, `encoding` varchar(20) default `UTF-8`, `decimal_separator` char(1), `date_format` varchar(20), `column_spec` nvarchar(max) JSON (urutan kolom, sumber field, judul, format). Mengubah kolom ekspor tidak membutuhkan perubahan kode.

#### tb_data_export ★ (BaseAuditEntity)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `export_no` | varchar(50) | UQ; jenis dokumen `EXP` |
| `export_code` | varchar(50) | FK `rf_export_template` |
| `period_from`, `period_to` | date | |
| `filter_json` | nvarchar(max) null | |
| `row_count` | int | Total kontrol |
| `control_total` | decimal(18,2) null | Jumlah nilai untuk verifikasi manual |
| `file_id` | bigint | FK `tb_file` |
| `sha256` | char(64) | |
| `status` | varchar(15) | `GENERATED`, `FINAL`, `CANCELLED` |
| `exported_by`, `exported_at` | varchar(100), datetime2(3) | |
| `supersedes_export_id` | bigint null | Ekspor ulang menggantikan yang lama |

`tb_data_export_item` (tanpa kelas dasar): `id`, `export_id` FK, `entity_type`, `entity_id`, `row_no` int; UQ `(export_id, entity_type, entity_id)`; indeks `(entity_type, entity_id)` untuk menjawab "dokumen ini sudah diekspor belum?". Laporan **status ekspor** dan **total kontrol** per periode menggantikan laporan rekonsiliasi dengan akuntansi (PRD `FR-FIN-043`).

### 4.2 Master data

Master sederhana (`rf_*`) dikelola lewat **parameter maintenance**: tidak ada halaman CRUD, masing-masing mendaftarkan kartu di `ParameterSeeder.Cards` dan `AllowedTables`. Kolom di bawah tidak mengulang kolom `BaseEntity`.

#### rf_item ★

| Kolom | Tipe | Catatan |
|---|---|---|
| `item_code` | varchar(50) | PK |
| `item_name` | nvarchar(200) | |
| `item_type_code` | varchar(20) | FK `enum_item_type`: `RAW`, `PACK_PRIMARY`, `PACK_SECONDARY`, `PACK_TERTIARY`, `LABEL`, `BULK`, `FG`, `CONSUMABLE` |
| `physical_form_code` | varchar(15) | FK `enum_physical_form`: `LIQUID`, `SEMI_SOLID`, `SOLID`, `NA` (TQ-01) |
| `base_uom_code` | varchar(10) | FK `rf_uom`; satu satuan dasar (`UNT-002`) |
| `uses_density` | bit | Benar bila item dihitung massa-volume; wajib `default_density` bila benar |
| `default_density` | decimal(18,6) null | Nilai default; densitas aktual per lot/batch |
| `shelf_life_months`, `retest_months` | int null | |
| `storage_condition_code` | varchar(20) null | FK `rf_storage_condition` |
| `is_qc_required` | bit | Wajib QC sebelum Lolos (`FR-PRC-001`) |
| `is_container_tracked` | bit | Tiap wadah berlabel QR |
| `min_stock_qty` | decimal(18,4) null | |
| `default_owner_type_code` | varchar(10) | FK `enum_owner_type` |
| `is_confidential` | bit | Membatasi akses (`SEC-004`) |
| `gtin` | varchar(30) null | |

Indeks `(item_type_code, is_active)`. Konversi massa-volume **tidak** disimpan di sini; selalu memakai densitas batch (`UNT-003`).

`rf_item_fg`: `item_code` PK dan FK `rf_item`, `brand_code` FK `rf_brand`, `pack_size` decimal(18,4), `pack_size_uom_code` FK, `pack_variant` nvarchar(100), `units_per_carton` int, `cartons_per_pallet` int. Alasan dipisah: produk jadi adalah item yang juga membawa atribut penjualan dan kemasan, sehingga ledger dan BOM tetap memakai satu tabel item.

#### rf_customer ★ (BaseEntity, halaman khusus: TQ-02)

| Kolom | Tipe | Catatan |
|---|---|---|
| `customer_code` | varchar(50) | PK |
| `customer_name` | nvarchar(200) | |
| `relation_type` | varchar(10) | `PRODUCT`, `TOLL`, `BOTH` (PRD `FR-SLS-001`) |
| `payment_term_code` | varchar(20) null | FK `rf_payment_term` |
| `tax_id` | varchar(30) null | **[TERBUKA]** |
| `credit_limit` | decimal(18,2) null | **[TERBUKA]** (PRD Q-15) |
| `contact_name`, `phone`, `email` | nvarchar | |

`rf_customer_address`: `address_code` PK, `customer_code` FK, `address_type` (`BILL`, `SHIP`), `address_name`, `address_line` nvarchar(500), `city`, `postal_code`, `is_default`. Staging: `temp_customer_pending` mengikuti pola `temp_user_app_pending`.

#### rf_location ★

| Kolom | Tipe | Catatan |
|---|---|---|
| `location_code` | varchar(50) | PK |
| `warehouse_code` | varchar(20) | FK `rf_warehouse` |
| `parent_location_code` | varchar(50) null | FK diri sendiri (gudang, zona, rak, bin) |
| `location_name` | nvarchar(100) | |
| `location_type_code` | varchar(15) | FK `enum_location_type`: `RAW`, `PACK`, `WIP`, `FG`, `QUARANTINE`, `REJECT`, `STAGING`, `PRODUCTION` |
| `storage_condition_code` | varchar(20) null | |
| `is_pickable` | bit | |
| `capacity_qty` | decimal(18,4) null | |

Gudang bahan, kemasan, WIP, barang jadi, karantina, dan reject adalah **lokasi**, bukan modul (PRD 4.5). Status mutu adalah atribut saldo, bukan lokasi.

#### rf_wip_compatibility ★

Sumber aturan `WIP-003`.

| Kolom | Tipe | Catatan |
|---|---|---|
| `compat_code` | varchar(150) | PK: `<bulk>:<target_type>:<target_code>:<valid_from>` |
| `bulk_item_code` | varchar(50) | FK `rf_item` (item `BULK`) |
| `target_type` | varchar(10) | `BRAND` atau `ITEM` |
| `target_code` | varchar(50) | Kode merek atau item produk jadi |
| `valid_from`, `valid_to` | date, date null | |

Query service `IsCompatible(bulk, fgItem)` memeriksa aturan `ITEM` langsung dan aturan `BRAND` lewat `rf_item_fg.brand_code`.

#### Master lain (kolom ringkas)

| Tabel | Kolom (selain `BaseEntity`) |
|---|---|
| `rf_uom` | `uom_code` PK, `uom_name`, `uom_type` (`MASS`, `VOLUME`, `COUNT`), `to_canonical_factor` decimal(18,8) (ke kg atau L) |
| `rf_uom_conversion` | `conversion_code` PK, `item_code` null (null = umum), `from_uom_code`, `to_uom_code`, `factor` decimal(18,8) |
| `rf_storage_condition` | `storage_condition_code` PK, `name`, `temp_min`, `temp_max` decimal(9,2) null, `humidity_max_pct` decimal(9,4) null |
| `rf_brand` | `brand_code` PK, `brand_name`, `owner_type_code`, `owner_customer_code` null |
| `rf_supplier` | `supplier_code` PK, `supplier_name`, `address`, `contact`, `payment_term_code`, `tax_id`, `qualification_status` (`APPROVED`, `CONDITIONAL`, `BLOCKED`, `NOT_ASSESSED`; **[TERBUKA]**) |
| `rf_payment_term` | `payment_term_code` PK, `name`, `due_days` int |
| `rf_currency` | `currency_code` PK, `name`, `is_base` (mata uang asing **[TERBUKA]**) |
| `rf_tax_code` | `tax_code` PK, `name`, `rate_pct` decimal(9,4) (**[TERBUKA]**) |
| `rf_plant`, `rf_warehouse` | `plant_code` PK, `name`; `warehouse_code` PK, `plant_code` FK, `name` |
| `rf_equipment` | `equipment_code` PK, `plant_code`, `equipment_type` (`MIXER`, `TANK`, `FILLING_LINE`, `PACKING_LINE`, `SCALE`, `PRINTER`), `name`, `capacity_qty`, `capacity_uom_code`, `calibration_due` date null |
| `rf_receiving_check` | `check_code` PK, `check_name`, `applies_item_type` null |
| `rf_line_clearance_check` | `check_code` PK, `check_name`, `stage` (`MIXING`, `FILLING`, `PACKING`) |
| `rf_test_parameter` | `parameter_code` PK, `name`, `data_type` (`NUMERIC`, `TEXT`, `BOOLEAN`), `uom_code` null, `decimals` int |
| `rf_test_method` | `method_code` PK, `method_name`, `reference_doc` |
| `rf_sampling_plan` | `plan_code` PK, `stage`, `item_type_code` null, `item_code` null, `sample_basis` (`PER_LOT`, `PERCENT_CONTAINERS`, `FIXED`), `sample_qty` decimal(18,4), `sample_uom_code`, `containers_pct` decimal(9,4) null |
| `rf_batch_review_check` | `check_code` PK, `check_name`, `source` (`AUTO`, `MANUAL`), `rule_code` null |
| `rf_deviation_class` | `class_code` PK, `class_name`, `severity_rank` int, `requires_qa_approval` bit, `requires_capa` bit (skema **[TERBUKA]**) |
| `rf_complaint_category` | `category_code` PK, `name` |
| `rf_bank_account` | `bank_code` PK, `name`, `account_no`, `account_type` (`BANK`, `CASH`), `currency_code` |

### 4.3 Procurement, gudang, dan stok (PRC)

#### Dokumen pengadaan

`tb_purchase_request` (BaseEntity): `id` PK, `pr_no` UQ, `request_date` date, `source_type` (`MANUAL`, `SPK`, `MIN_STOCK`), `source_ref_id` null, `needed_date` date null, `status_code`, `notes`, `row_version`. `tb_purchase_request_line`: `id`, `pr_id` FK, `line_no`, `item_code` FK, `qty` decimal(18,4), `uom_code`, `needed_date`, `qty_ordered` (P); UQ `(pr_id, line_no)`.

#### tb_purchase_order ★ (BaseEntity)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `po_no` | varchar(50) | UQ |
| `revision_no` | int | Revisi setelah disetujui menjadi versi baru dengan snapshot (`FR-PRC-014`) |
| `supplier_code` | varchar(50) | FK |
| `order_date` | date | |
| `currency_code`, `payment_term_code` | varchar | FK |
| `status_code` | varchar(30) | `DRAFT`, `APPROVED`, `PARTIAL`, `COMPLETED`, `CLOSED`, `CANCELLED` |
| `total_amount` | decimal(18,2) | (P) dari baris |
| `row_version` | rowversion | |

`tb_purchase_order_line` ★: `id`, `po_id` FK, `line_no`, `item_code` FK, `qty` decimal(18,4), `uom_code`, `unit_price` decimal(18,2), `amount` decimal(18,2), `tolerance_over_pct` decimal(9,4), `tolerance_under_pct` decimal(9,4), `qty_received` (P) decimal(18,4), `status_code`; UQ `(po_id, line_no)`; `CHECK (qty_received >= 0)`. Batas penerimaan (`FR-PRC-021`) diperiksa service terhadap `qty × (1 + tolerance_over_pct)`.

`tb_po_line_pr_line`: `id`, `po_line_id` FK, `pr_line_id` FK, `qty_allocated` decimal(18,4); UQ `(po_line_id, pr_line_id)`. Menyatakan hubungan banyak-ke-banyak antara PR dan PO (`FR-PRC-012`).

#### tb_goods_receipt ★ dan tb_goods_receipt_line ★

| Kolom `tb_goods_receipt` | Tipe | Catatan |
|---|---|---|
| `id` | bigint | PK |
| `gr_no` | varchar(50) | UQ |
| `receipt_date` | date | |
| `supplier_code` | varchar(50) | FK |
| `po_id` | bigint null | FK; null untuk penerimaan tanpa PO (`FR-PRC-026`) |
| `supplier_do_no` | varchar(50) null | Surat jalan pemasok |
| `owner_type_code` | varchar(10) | `OWN` atau `CUSTOMER` (bahan titipan maklon) |
| `owner_customer_code` | varchar(50) null | FK; wajib bila `CUSTOMER` |
| `receiving_location_code` | varchar(50) | Lokasi karantina |
| `status_code` | varchar(20) | `DRAFT`, `POSTED`, `CANCELLED` |
| `posted_at`, `posted_by` | datetime2(3), varchar(100) null | |
| `row_version` | rowversion | |

| Kolom `tb_goods_receipt_line` | Tipe | Catatan |
|---|---|---|
| `id`, `gr_id`, `line_no` | | UQ `(gr_id, line_no)` |
| `po_line_id` | bigint null | FK |
| `item_code` | varchar(50) | FK |
| `supplier_lot_no` | varchar(50) | |
| `mfg_date`, `expiry_date`, `retest_date` | date null | |
| `qty_received` | decimal(18,4) | Dalam satuan dasar item |
| `entered_qty`, `entered_uom_code`, `conversion_factor` | decimal(18,4), varchar, decimal(18,8) | Bila diinput dalam satuan lain |
| `container_count` | int | |
| `qty_per_container` | decimal(18,4) | |
| `lot_id` | bigint null | FK `tb_lot`, diisi saat posting |
| `coa_file_id` | bigint null | FK `tb_file` |

`tb_goods_receipt_inspection`: `id`, `gr_line_id` FK, `check_code` FK `rf_receiving_check`, `result` (`OK`, `NOK`, `NA`), `note`, `checked_by`, `checked_at`. Semua penerimaan otomatis masuk status mutu `QUARANTINE` (`FR-PRC-024`).

#### tb_lot ★ (BaseAuditEntity)

Kelompok bahan dari pemasok (satuan ketertelusuran bahan baku dan kemasan).

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `lot_no` | varchar(50) | UQ; nomor lot internal |
| `item_code` | varchar(50) | FK |
| `supplier_code` | varchar(50) null | FK |
| `supplier_lot_no` | varchar(50) | |
| `mfg_date`, `expiry_date`, `retest_date` | date null | |
| `owner_type_code`, `owner_customer_code` | varchar | Kepemilikan (`MKL-001`) |
| `density` | decimal(18,6) null | Densitas aktual lot |
| `gr_line_id` | bigint null | FK asal penerimaan |
| `current_quality_status_code` | varchar(15) | (P) dari keputusan mutu terakhir |

Indeks `(item_code, expiry_date)`, `(supplier_code, supplier_lot_no)`.

#### tb_container ★ (BaseAuditEntity)

Wadah atau drum fisik berlabel QR. Satu wadah milik **tepat satu** lot (bahan, kemasan) **atau** satu batch (bulk/WIP, produk jadi).

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `container_no` | varchar(50) | UQ |
| `container_type_code` | varchar(15) | FK `enum_container_type`: `DRUM`, `IBC`, `BAG`, `PAIL`, `TOTE`, `CARBOY` |
| `item_code` | varchar(50) | FK |
| `lot_id` | bigint null | FK `tb_lot` |
| `batch_id` | bigint null | FK `tb_batch` |
| `owner_type_code`, `owner_customer_code` | varchar | |
| `nominal_qty` | decimal(18,4) | Kapasitas atau isi awal |
| `uom_code` | varchar(10) | Satuan dasar |
| `current_location_code` | varchar(50) | (P) dari ledger |
| `current_quality_status_code` | varchar(15) | (P) |
| `status_code` | varchar(15) | `ACTIVE`, `EMPTY`, `DISPOSED`, `VOID` |
| `origin_type` | varchar(20) | `GR_LINE`, `MIXING`, `FILLING_RETURN`, `SPLIT`, `MERGE` |
| `parent_container_id` | bigint null | FK diri sendiri (pecahan atau gabungan) |

`CHECK ((lot_id IS NULL) <> (batch_id IS NULL))`. Indeks `(lot_id)`, `(batch_id)`, `(item_code, status_code)`.

#### tb_stock_ledger ★ (immutable)

Buku besar stok: **satu-satunya sumber** semua saldo (`STK-001`).

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `txn_id` | uniqueidentifier | Mengelompokkan baris satu transaksi bisnis |
| `txn_type_code` | varchar(25) | FK `enum_ledger_txn_type` (bagian 9) |
| `txn_at` | datetime2(3) | UTC server |
| `posting_date` | date | Tanggal bisnis |
| `balance_key` | varchar(300) | Kunci saldo (lihat `tb_stock_balance`) |
| `item_code` | varchar(50) | FK |
| `lot_id`, `batch_id`, `container_id` | bigint null | FK |
| `location_code` | varchar(50) | FK |
| `quality_status_code` | varchar(15) | FK `enum_quality_status` |
| `owner_type_code`, `owner_customer_code` | varchar | |
| `qty_delta` | decimal(18,4) | **Bertanda**; satuan dasar |
| `uom_code` | varchar(10) | Selalu satuan dasar |
| `entered_qty`, `entered_uom_code`, `conversion_factor`, `density_used` | decimal, varchar, decimal(18,8), decimal(18,6) null | Jejak konversi (`UNT-003`) |
| `balance_after` | decimal(18,4) | Fisik setelah baris ini, per `balance_key` |
| `ref_doc_type`, `ref_doc_id`, `ref_line_id` | varchar(30), bigint, bigint null | Dokumen sumber |
| `reverses_ledger_id` | bigint null | FK diri sendiri (transaksi balik, `STK-003`) |
| `reason_code` | varchar(50) null | FK `rf_reason_code` |
| `posted_by` | varchar(100) | |
| `idempotency_key` | varchar(100) null | |

Indeks: `(balance_key, id)`, `(ref_doc_type, ref_doc_id)`, `(lot_id)`, `(batch_id)`, `(container_id)`, `(item_code, txn_at)`. UQ terfilter `(idempotency_key, ref_line_id)` bila `idempotency_key IS NOT NULL`. Trigger `INSTEAD OF UPDATE, DELETE` menolak perubahan (2.7). Untuk volume besar, partisi per tahun posting dapat dipertimbangkan (TQ-06).

#### tb_stock_balance ★ (tanpa kelas dasar)

Proyeksi saldo, dikunci oleh `StockPostingService` (2.8). **Tidak pernah diedit dari luar posting** (`STK-002`).

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `balance_key` | varchar(300) | **UQ**; gabungan `item\|lot\|batch\|container\|location\|status\|owner`, dibangun satu fungsi tunggal |
| `item_code` | varchar(50) | |
| `lot_id`, `batch_id`, `container_id` | bigint null | |
| `location_code` | varchar(50) | |
| `quality_status_code` | varchar(15) | `QUARANTINE`, `PASSED`, `HOLD`, `REJECTED`, `RELEASED` |
| `owner_type_code`, `owner_customer_code` | varchar | |
| `expiry_date` | date null | Salinan dari lot atau batch, untuk FEFO |
| `qty_on_hand` | decimal(18,4) | Fisik |
| `qty_reserved` | decimal(18,4) | (P) jumlah reservasi aktif |
| `qty_available` | computed | `qty_on_hand - qty_reserved` |
| `row_version` | rowversion | |

`CHECK (qty_on_hand >= 0)`, `CHECK (qty_reserved >= 0 AND qty_reserved <= qty_on_hand)`. Indeks FEFO: `(item_code, quality_status_code, expiry_date) INCLUDE (qty_on_hand, qty_reserved, location_code)`. Saldo **fisik, tersedia, tereservasi, dan karantina** (`STK-005`) diturunkan dari kolom ini: karantina adalah baris dengan status `QUARANTINE`. Perubahan status mutu dicatat sebagai dua baris ledger (`STATUS_OUT` dan `STATUS_IN`) pada kunci saldo yang berbeda.

#### tb_stock_reservation ★ (BaseAuditEntity)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `ref_type` | varchar(30) | `PRODUCTION_ORDER`, `DELIVERY_ORDER`, `MANUAL` |
| `ref_id`, `ref_line_id` | bigint, bigint null | |
| `balance_id` | bigint | FK `tb_stock_balance` |
| `qty_reserved` | decimal(18,4) | `CHECK (qty_reserved > 0)` |
| `status_code` | varchar(15) | `ACTIVE`, `RELEASED`, `CONSUMED`, `EXPIRED` |
| `reason_code` | varchar(50) null | Wajib untuk reservasi manual |
| `expires_at` | datetime2(3) null | |
| `released_at` | datetime2(3) null | |

Indeks `(ref_type, ref_id)`, `(balance_id, status_code)`. `qty_reserved` pada saldo = jumlah reservasi `ACTIVE` pada `balance_id`, diperbarui dalam transaksi yang sama. Hanya wadah status `PASSED` (bahan/WIP) atau `RELEASED` (produk jadi) yang dapat direservasi.

#### Transfer, penyesuaian, opname, pemusnahan, retur pemasok

Semua dokumen ini **tidak menyimpan saldo**; pergerakannya hanya lewat ledger.

| Tabel | Kolom (selain kelas dasar) |
|---|---|
| `tb_stock_transfer` | `id`, `transfer_no` UQ, `from_location_code`, `to_location_code`, `status_code`, `posted_at`, `row_version` |
| `tb_stock_transfer_line` | `id`, `transfer_id`, `line_no`, `container_id`, `qty` decimal(18,4) |
| `tb_stock_adjustment` | `id`, `adjustment_no` UQ, `reason_code` FK, `status_code`, `posted_at`; persetujuan kedua lewat `tb_document_approval` (`FR-PRC-052`) |
| `tb_stock_adjustment_line` | `id`, `adjustment_id`, `balance_id`, `qty_delta` decimal(18,4), `ledger_id` null |
| `tb_stock_count` | `id`, `count_no` UQ, `count_type` (`FULL`, `CYCLE`), `location_scope`, `status_code`, `counted_at` |
| `tb_stock_count_line` | `id`, `count_id`, `balance_id`, `system_qty`, `counted_qty`, `variance_qty` decimal(18,4), `adjustment_line_id` null |
| `tb_disposal` / `tb_disposal_line` | `disposal_no` UQ, `reason_code`, `status_code`, persetujuan; baris: `container_id`, `qty`, `ledger_id` |
| `tb_supplier_return` / `tb_supplier_return_line` | `return_no` UQ, `supplier_code`, `gr_id` null, `status_code`; baris: `container_id`, `qty`, `reason_code`, `ledger_id` |

### 4.4 Produksi (MFG)

#### Formula dan BOM berversi

`tb_formula` (BaseEntity): `id` PK, `formula_code` UQ, `formula_name`, `bulk_item_code` FK `rf_item` (item `BULK`), `owner_type_code`, `owner_customer_code` null, `is_confidential` bit. Menyimpan identitas formula; isi resep ada di versi.

#### tb_formula_version ★ (BaseAuditEntity)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `formula_id` | bigint | FK `tb_formula` |
| `version_no` | int | UQ bersama `formula_id` |
| `status_code` | varchar(15) | `DRAFT`, `IN_REVIEW`, `APPROVED`, `ACTIVE`, `INACTIVE` |
| `std_batch_qty` | decimal(18,4) | Ukuran batch standar |
| `batch_uom_code` | varchar(10) | |
| `theoretical_yield_qty` | decimal(18,4) | Dasar perhitungan yield |
| `target_density` | decimal(18,6) null | |
| `effective_from` | date null | |
| `change_reason` | nvarchar(500) null | |
| `content_hash` | char(64) null | Diisi saat disetujui; mengunci isi |
| `row_version` | rowversion | |

UQ terfilter `(formula_id) WHERE status_code = 'ACTIVE'`: satu versi aktif per formula. Persetujuan memakai `tb_document_approval` (penyusun ≠ penyetuju, QA menyetujui). **Trigger pada anak** (`tb_formula_ingredient`, `tb_formula_process_step`, `tb_formula_version_spec`) menolak `INSERT/UPDATE/DELETE` bila induknya berstatus selain `DRAFT` (`QLT-006`, `FR-MFG-004`).

`tb_formula_ingredient` ★: `id`, `formula_version_id` FK, `line_no`, `item_code` FK, `qty_per_std_batch` decimal(18,4), `uom_code`, `tol_minus_pct` decimal(9,4), `tol_plus_pct` decimal(9,4), `is_critical` bit (memicu verifikasi kedua), `add_step_no` int null, `phase_code` varchar(10) null; UQ `(formula_version_id, line_no)`.

`tb_formula_process_step`: `id`, `formula_version_id`, `step_no`, `step_type` (`ADD`, `MIX`, `HEAT`, `COOL`, `HOLD`, `SAMPLE`, `TRANSFER`), `instruction` nvarchar(1000), `equipment_type`, `temp_min`, `temp_target`, `temp_max` decimal(9,2) null, `speed_min`, `speed_max` decimal(9,2) null, `duration_min` decimal(9,2) null, `requires_ipc` bit; UQ `(formula_version_id, step_no)`. Untuk produk **solid** langkah yang sama dipakai sebagai proses blending; tidak ada perubahan skema.

`tb_formula_version_spec`: `id`, `formula_version_id`, `spec_version_id` FK `tb_specification_version`, `stage_code` (`IPC_MIXING`, `WIP_QC`).

#### tb_bom_version ★ (BaseAuditEntity)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `fg_item_code` | varchar(50) | FK `rf_item` (`FG`) |
| `version_no` | int | UQ bersama `fg_item_code` |
| `status_code` | varchar(15) | Sama dengan versi formula |
| `bulk_item_code` | varchar(50) | FK; bulk yang dipakai (kompatibilitas diperiksa di `rf_wip_compatibility`) |
| `fill_qty_per_unit` | decimal(18,4) | |
| `fill_uom_code` | varchar(10) | |
| `units_per_carton`, `cartons_per_pallet` | int | |
| `effective_from` | date null | |

`tb_bom_component`: `id`, `bom_version_id` FK, `line_no`, `component_item_code` FK, `component_role` (`PRIMARY_PACK`, `SECONDARY_PACK`, `TERTIARY_PACK`, `LABEL`), `qty_per_basis` decimal(18,4), `basis` (`UNIT`, `CARTON`, `PALLET`), `uom_code`; UQ `(bom_version_id, line_no)`.

#### SPK

#### tb_production_order ★ (BaseEntity)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `spk_no` | varchar(50) | UQ |
| `spk_type` | varchar(10) | `BULK`, `FILL_PACK`, `REWORK` |
| `plant_code` | varchar(20) | FK `rf_plant` |
| `item_code` | varchar(50) | Bulk untuk `BULK`; produk jadi untuk `FILL_PACK` |
| `formula_version_id` | bigint null | FK; **mengunci versi** (`FR-MFG-012`) |
| `bom_version_id` | bigint null | FK |
| `planned_qty` | decimal(18,4) | |
| `planned_uom_code` | varchar(10) | |
| `order_category_code` | varchar(10) | `OWN` atau `TOLL` |
| `owner_customer_code` | varchar(50) null | FK; wajib bila `TOLL` |
| `sales_order_line_id` | bigint null | FK `tb_sales_order_line` |
| `batch_id` | bigint null | FK `tb_batch`; diisi saat nomor batch dialokasikan |
| `planned_start_date`, `planned_end_date` | date null | |
| `main_equipment_code` | varchar(50) null | FK |
| `status_code` | varchar(20) | `DRAFT`, `APPROVED`, `MATERIAL_RESERVED`, `RELEASED`, `IN_PROGRESS`, `COMPLETED`, `CLOSED`, `CANCELLED` |
| `started_at`, `finished_at` | datetime2(3) null | **Otomatis** dari server (`FR-MFG-021`) |
| `closed_by`, `closed_at` | varchar, datetime2(3) null | |
| `parent_order_id` | bigint null | FK diri sendiri (rework) |
| `rework_of_batch_id` | bigint null | FK `tb_batch` |
| `row_version` | rowversion | |

Indeks `(status_code, planned_start_date)`, `(sales_order_line_id)`. Pemicu Start dan Finish **[TERBUKA]** (PRD Q-06); kolom disiapkan, aturannya di service. `CHECK (order_category_code <> 'TOLL' OR owner_customer_code IS NOT NULL)`.

`tb_production_order_material`: `id`, `order_id` FK, `line_no`, `item_code` FK, `planned_qty` decimal(18,4), `uom_code`, `tol_minus_pct`, `tol_plus_pct`, `is_critical` bit, `qty_consumed` decimal(18,4) (P); UQ `(order_id, line_no)`. Disalin dari formula yang diskalakan saat SPK disetujui.

`tb_line_clearance`: `id`, `order_id` FK, `stage_code`, `status_code` (`OPEN`, `DONE`, `VERIFIED`, `REJECTED`), `done_by`, `done_at`, `verified_by` null, `verified_at` null; `CHECK (verified_by IS NULL OR verified_by <> done_by)` (`SEC-003`). `tb_line_clearance_item`: `id`, `clearance_id` FK, `check_code` FK, `result` (`OK`, `NOK`, `NA`), `note`. `tb_equipment_cleaning_status` (Should, **[TERBUKA]**): `equipment_code` PK, `status_code` (`CLEAN`, `DIRTY`), `cleaned_at`, `valid_until` null, `last_batch_id` null, `cleaned_by`, `verified_by` null.

#### Batch dan ketertelusuran produksi

#### tb_batch ★ (BaseAuditEntity)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `batch_no` | varchar(50) | UQ; format **[TERBUKA]** (PRD Q-07) |
| `batch_type` | varchar(10) | `BULK` atau `FG` |
| `item_code` | varchar(50) | FK |
| `production_order_id` | bigint | FK |
| `owner_type_code`, `owner_customer_code` | varchar | |
| `mfg_date`, `expiry_date` | date null | |
| `planned_qty` | decimal(18,4) | |
| `actual_qty` | decimal(18,4) null | (P) dari hasil aktual |
| `uom_code` | varchar(10) | |
| `actual_density` | decimal(18,6) null | |
| `wip_hold_until` | datetime2(3) null | Batas simpan WIP (`WIP-006`) |
| `current_quality_status_code` | varchar(15) | (P) dari keputusan mutu terakhir |
| `status_code` | varchar(15) | `IN_PROGRESS`, `COMPLETED`, `CLOSED`, `CANCELLED` |
| `row_version` | rowversion | |

Indeks `(item_code, batch_type)`, `(production_order_id)`. Hubungan nomor batch bulk dan batch produk jadi tetap **[TERBUKA]**; skema mengizinkan keduanya.

#### tb_batch_consumption ★ (immutable)

Tabel **tepi ketertelusuran utama**: apa yang dipakai oleh batch mana. Mencakup bahan (penimbangan), WIP (filling), kemasan primer, sekunder, tersier, dan label.

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `batch_id` | bigint | Batch **pemakai** (bulk atau produk jadi); FK `tb_batch` |
| `consumption_type` | varchar(15) | `MATERIAL`, `WIP`, `PRIMARY_PACK`, `SECONDARY_PACK`, `TERTIARY_PACK`, `LABEL`, `WIP_RETURN` |
| `item_code` | varchar(50) | |
| `source_lot_id` | bigint null | Sumber berupa lot (bahan, kemasan) |
| `source_batch_id` | bigint null | Sumber berupa batch (WIP) |
| `source_container_id` | bigint null | Wadah asal |
| `qty` | decimal(18,4) | Positif; `WIP_RETURN` dihitung sebagai pengurang |
| `uom_code` | varchar(10) | |
| `ledger_id` | bigint | FK `tb_stock_ledger` |
| `production_order_id` | bigint | FK |
| `step_ref_type`, `step_ref_id` | varchar(20), bigint | `WEIGHING`, `FILLING`, `PACKING` |
| `consumed_at`, `consumed_by` | datetime2(3), varchar(100) | |

`CHECK ((source_lot_id IS NOT NULL) <> (source_batch_id IS NOT NULL))`. Indeks `(batch_id)`, `(source_lot_id)`, `(source_batch_id)`, `(source_container_id)`; semuanya mendukung penelusuran maju dan mundur (bagian 5). Kegagalan menulis baris ini membatalkan transaksi konsumsi.

`tb_batch_relation` ★ (immutable): `id`, `parent_batch_id` FK, `child_batch_id` FK, `relation_type` (`MERGE`, `REWORK`, `SPLIT`), `qty` decimal(18,4), `uom_code`, `via_doc_type`, `via_doc_id`, `created_at`, `created_by`; UQ `(parent_batch_id, child_batch_id, relation_type, via_doc_id)`. Menjaga relasi induk-anak saat penggabungan atau rework (`WIP-005`, `TRC-003`).

#### Eksekusi: timbang, mixing, hasil

#### tb_weighing_record ★ (BaseAuditEntity)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `order_id` | bigint | FK |
| `order_material_id` | bigint | FK `tb_production_order_material` |
| `seq_no` | int | Urutan timbang untuk satu bahan |
| `source_container_id` | bigint | FK; hanya wadah berstatus `PASSED` (`QLT-002`) |
| `lot_id` | bigint | FK; turunan wadah |
| `target_qty`, `limit_min_qty`, `limit_max_qty` | decimal(18,4) | **Snapshot** target dan toleransi saat timbang |
| `tare_qty`, `gross_qty`, `net_qty` | decimal(18,4) | |
| `uom_code` | varchar(10) | |
| `entry_method` | varchar(10) | `SCALE` atau `MANUAL` |
| `manual_reason_code` | varchar(50) null | Wajib bila `MANUAL` (`ManualEntry`) |
| `scale_equipment_code` | varchar(50) null | |
| `is_out_of_tolerance` | bit | |
| `deviation_id` | bigint null | FK `tb_deviation` bila dilanjutkan |
| `verify_required` | bit | Dari `is_critical` |
| `weighed_by`, `weighed_at` | varchar(100), datetime2(3) | |
| `verified_by`, `verified_at` | varchar(100), datetime2(3) null | |
| `dispensed_container_id` | bigint null | Wadah hasil timbang berlabel |
| `ledger_id` | bigint null | Konsumsi tercatat |
| `status_code` | varchar(10) | `WEIGHED`, `VERIFIED`, `VOID` |

`CHECK (verified_by IS NULL OR verified_by <> weighed_by)`; `CHECK (entry_method <> 'MANUAL' OR manual_reason_code IS NOT NULL)`. Indeks `(order_id)`, `(source_container_id)`. Idempotency lewat `tb_idempotency_key`.

`tb_process_step_record`: `id`, `order_id` FK, `stage_code` (`MIXING`, `FILLING`, `PACKING`), `formula_step_id` null, `step_no`, `equipment_code` null, `started_at`, `completed_at` null, `status_code`, `performed_by`, `verified_by` null. `tb_process_parameter_record`: `id`, `step_record_id` FK, `parameter_code`, `target_value`, `limit_min`, `limit_max` decimal(18,4) null (snapshot), `actual_value` decimal(18,4), `uom_code`, `within_limits` bit, `recorded_by`, `recorded_at`, `deviation_id` null.

#### tb_production_output ★ (BaseAuditEntity)

Hasil aktual mixing (membentuk batch bulk).

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `order_id` | bigint | UQ, FK |
| `batch_id` | bigint | FK |
| `actual_qty` | decimal(18,4) | |
| `uom_code` | varchar(10) | |
| `actual_density` | decimal(18,6) null | |
| `theoretical_qty` | decimal(18,4) | Dari formula versi SPK |
| `yield_pct` | decimal(9,4) | (P) |
| `container_count` | int | Jumlah drum yang dibentuk |
| `confirmed_by`, `confirmed_at` | varchar, datetime2(3) | **Memicu Finish otomatis** |
| `ledger_txn_id` | uniqueidentifier | |

Konfirmasi membuat batch bulk berstatus `QUARANTINE`, drum (`tb_container` + label `WIP_DRUM`), dan baris ledger `PRODUCE_BULK` dalam satu transaksi (`FR-MFG-044`).

#### WIP: penggabungan, filling, packing, rekonsiliasi

`tb_wip_merge` ★ (BaseEntity): `id`, `merge_no` UQ, `target_batch_id` FK, `target_container_id` FK, `reason_code`, `status_code`; persetujuan QA lewat `tb_document_approval` (**[TERBUKA]**, PRD Q-08). `tb_wip_merge_source`: `id`, `merge_id` FK, `source_container_id` FK, `qty` decimal(18,4), `ledger_id`. Penggabungan menulis `tb_batch_relation` bertipe `MERGE`.

`tb_filling_record`: `id`, `order_id` FK, `fg_batch_id` FK, `equipment_code`, `started_at`, `ended_at` null, `filled_units` bigint, `reject_units` bigint, `sample_units` bigint, `wip_issued_qty` decimal(18,4) (P), `wip_returned_qty` decimal(18,4) (P), `status_code`.

`tb_packaging_reconciliation`: `id`, `order_id` FK, `item_code`, `lot_id` null, `issued_qty`, `used_qty`, `reject_qty`, `returned_qty`, `destroyed_qty` decimal(18,4), `variance_qty` computed (`issued - used - reject - returned - destroyed`), `threshold_qty` decimal(18,4), `within_limits` bit, `reconciled_by`, `reconciled_at`. `tb_label_verification`: `id`, `order_id`, `label_item_code`, `lot_id`, `printed_batch_no`, `printed_expiry_date` date, `printed_product_code`, `result` (`OK`, `NOK`), `verified_by`, `verified_at`.

#### tb_pallet ★ dan tb_carton

| Kolom `tb_pallet` | Tipe | Catatan |
|---|---|---|
| `id` | bigint | PK |
| `pallet_no` | varchar(50) | UQ; label QR `PALLET` |
| `fg_batch_id` | bigint | FK; **satu batch per palet** (asumsi, TQ-07) |
| `status_code` | varchar(15) | `PACKED`, `ALLOCATED`, `SHIPPED`, `VOID` |
| `current_location_code` | varchar(50) | (P) |
| `carton_count`, `unit_count` | bigint | (P) |

`tb_carton`: `id`, `carton_no` UQ, `fg_batch_id` FK, `pallet_id` null FK, `units_count` bigint, `status_code`. Stok produk jadi **dihitung per batch dan lokasi** (satuan unit) di `tb_stock_balance`; karton dan palet adalah unit penanganan untuk picking dan pengiriman, bukan kunci saldo.

#### tb_stage_reconciliation ★ (BaseAuditEntity)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `order_id` | bigint | UQ bersama `stage_code` |
| `stage_code` | varchar(15) | `MIXING`, `WIP_FILL`, `PACKING` |
| `input_qty`, `output_qty`, `reject_qty`, `sample_qty`, `remainder_qty` | decimal(18,4) | |
| `variance_qty` | decimal(18,4) | Computed: `input - output - reject - sample - remainder` |
| `variance_pct`, `threshold_pct` | decimal(9,4) | |
| `within_limits` | bit | |
| `deviation_id` | bigint null | Wajib bila di luar batas (`WIP-007`) |
| `closed_by`, `closed_at` | varchar, datetime2(3) null | |

SPK hanya dapat berstatus `CLOSED` bila semua rekonsiliasi `within_limits = 1` atau memiliki `deviation_id` yang disetujui (`FR-MFG-081`).

### 4.5 Quality (QMS)

#### Spesifikasi berversi

`tb_specification` (BaseAuditEntity): `id` PK, `spec_code` UQ, `applies_to` (`ITEM`, `BULK_FORMULA`, `FG`), `item_code` FK, `formula_id` null FK, `status_code`.

#### tb_specification_version ★ dan tb_specification_parameter ★

`tb_specification_version`: `id`, `specification_id` FK, `version_no` (UQ bersama), `status_code` (`DRAFT`, `IN_REVIEW`, `APPROVED`, `ACTIVE`, `INACTIVE`), `effective_from`, `content_hash` char(64) null, `row_version`; UQ terfilter satu versi `ACTIVE` per spesifikasi; persetujuan QA lewat `tb_document_approval`. Anak dikunci trigger setelah bukan `DRAFT`.

| Kolom `tb_specification_parameter` | Tipe | Catatan |
|---|---|---|
| `id`, `spec_version_id`, `line_no` | | UQ `(spec_version_id, line_no)` |
| `stage_code` | varchar(15) | `RECEIVING`, `IPC_MIXING`, `WIP_QC`, `IPC_FILLING`, `IPC_PACKING`, `FG_QC` |
| `parameter_code` | varchar(50) | FK `rf_test_parameter` |
| `method_code` | varchar(50) null | FK `rf_test_method` |
| `limit_type` | varchar(10) | `RANGE`, `MIN`, `MAX`, `EXACT`, `TEXT`, `BOOLEAN` |
| `min_value`, `max_value`, `target_value` | decimal(18,4) null | |
| `text_limit` | nvarchar(200) null | |
| `uom_code` | varchar(10) null | |
| `is_mandatory` | bit | |

#### Sampling, inspeksi, dan hasil uji

`tb_qc_sample` ★ (BaseAuditEntity): `id`, `sample_no` UQ, `stage_code`, `subject_type` (`LOT`, `BATCH`), `lot_id` null, `batch_id` null, `container_id` null, `production_order_id` null, `qty_taken` decimal(18,4), `uom_code`, `ledger_id` null (pengurangan saldo, `FR-PRC-037`), `sample_type` (`QC`, `RETAIN`), `taken_by`, `taken_at`, `status_code`. Sampel pertinggal **[TERBUKA]** (PRD Q-11).

#### tb_qc_inspection ★ (BaseAuditEntity)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `inspection_no` | varchar(50) | UQ |
| `stage_code` | varchar(15) | |
| `subject_type` | varchar(10) | `LOT` atau `BATCH` |
| `lot_id`, `batch_id` | bigint null | Tepat satu terisi |
| `sample_id` | bigint null | FK `tb_qc_sample` |
| `spec_version_id` | bigint | FK; **mengunci versi spesifikasi** |
| `status_code` | varchar(20) | `OPEN`, `RESULTS_ENTERED`, `QC_APPROVED`, `CANCELLED` |
| `result_summary` | varchar(10) null | `PASS`, `FAIL`, `HOLD` |
| `entered_by`, `entered_at` | varchar(100), datetime2(3) null | Analis |
| `approved_by`, `approved_at` | varchar(100), datetime2(3) null | Supervisor QC |
| `esignature_id` | bigint null | FK |
| `row_version` | rowversion | |

**`CHECK (approved_by IS NULL OR approved_by <> entered_by)`** (`QLT-003`, `SEC-003`). `tb_qc_result` ★: `id`, `inspection_id` FK, `spec_parameter_id` FK, `parameter_code`, `method_code` null, `result_numeric` decimal(18,4) null, `result_text` nvarchar(200) null, `result_bool` bit null, `limit_min`, `limit_max`, `limit_target` decimal(18,4) null (**snapshot**), `is_oos` bit (diisi service), `retest_seq` int default 0, `tested_by`, `tested_at`, `instrument_code` null; UQ `(inspection_id, spec_parameter_id, retest_seq)`.

`tb_oos_investigation`: `id`, `oos_no` UQ, `inspection_id` FK, `result_id` FK, `phase_code` (`PHASE1_LAB`, `PHASE2_FULL`; prosedur **[TERBUKA]**), `status_code`, `root_cause` nvarchar(max), `retest_allowed` bit, `conclusion` nvarchar(1000), `qa_approved_by`, `qa_approved_at`, `opened_at`, `closed_at`. Dibuat otomatis oleh `is_oos = 1` (`QLT-004`).

#### tb_quality_decision ★ (immutable)

Satu-satunya jalur perubahan status mutu (`QLT-001`). Menulis ledger `STATUS_OUT` dan `STATUS_IN` pada transaksi yang sama.

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `decision_no` | varchar(50) | UQ |
| `subject_type` | varchar(10) | `LOT`, `BATCH`, `CONTAINER` |
| `lot_id`, `batch_id`, `container_id` | bigint null | |
| `from_status_code`, `to_status_code` | varchar(15) | FK `enum_quality_status`; hanya transisi sah (`QLT-001`) |
| `decision_type` | varchar(15) | `QC_DECISION`, `QA_RELEASE`, `HOLD`, `REJECT`, `UNHOLD` |
| `inspection_id` | bigint null | FK |
| `batch_review_id` | bigint null | FK |
| `reason_code`, `reason_text` | varchar(50) null, nvarchar(500) null | |
| `decided_by`, `decided_at` | varchar(100), datetime2(3) | |
| `esignature_id` | bigint null | |
| `ledger_txn_id` | uniqueidentifier | Mengikat ke baris ledger perubahan status |

`CHECK (decision_type <> 'QA_RELEASE' OR esignature_id IS NOT NULL)`: Rilis QA wajib bertanda tangan elektronik (`AUD-003`). Indeks `(lot_id)`, `(batch_id)`, `(decided_at)`. Tidak ada cache atas status ini (`QLT-005`): sistem membaca `tb_stock_balance.quality_status_code`.

#### Tinjauan batch dan Rilis QA

`tb_batch_review` ★ (BaseAuditEntity): `id`, `review_no` UQ, `batch_id` FK (UQ untuk satu tinjauan aktif per batch), `status_code` (`OPEN`, `IN_REVIEW`, `DECIDED`), `compiled_at`, `record_document_id` null FK `tb_document` (catatan batch terkompilasi), `record_hash` char(64), `reviewer_user`, `decision` (`RELEASE`, `REJECT`, `HOLD`) null, `decided_at` null, `quality_decision_id` null FK, `open_deviation_count` int (P). Rilis ditolak service bila `open_deviation_count > 0` (`FR-QMS-043`). Pemisahan tugas reviewer terhadap orang yang memproduksi atau menguji batch ditegakkan di service (`SEC-003`). `tb_batch_review_item`: `id`, `review_id` FK, `check_code` FK `rf_batch_review_check`, `result` (`OK`, `NOK`, `NA`), `auto_evaluated` bit, `note`, `checked_by`.

#### Deviasi, CAPA, komplain, recall

#### tb_deviation ★ (BaseEntity)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `deviation_no` | varchar(50) | UQ |
| `source_type` | varchar(20) | `MANUAL`, `WEIGH_TOLERANCE`, `YIELD`, `RECONCILIATION`, `OOS`, `PROCESS_PARAM` |
| `source_ref_type`, `source_ref_id` | varchar(30), bigint null | Pembuatan otomatis (`FR-QMS-041`) |
| `category_code` | varchar(10) | `PLANNED`, `UNPLANNED` |
| `class_code` | varchar(20) null | FK `rf_deviation_class` (skema **[TERBUKA]**) |
| `title`, `description` | nvarchar(200), nvarchar(max) | |
| `production_order_id`, `batch_id` | bigint null | |
| `equipment_code` | varchar(50) null | |
| `detected_at`, `detected_by` | datetime2(3), varchar(100) | |
| `status_code` | varchar(20) | `OPEN`, `INVESTIGATION`, `PENDING_APPROVAL`, `CLOSED`, `CANCELLED` |
| `root_cause` | nvarchar(max) null | |
| `disposition` | varchar(10) null | `RELEASE`, `REWORK`, `REJECT`, `NONE` |
| `qa_approved_by`, `qa_approved_at` | varchar, datetime2(3) null | |
| `closed_at` | datetime2(3) null | |
| `row_version` | rowversion | |

Indeks `(batch_id, status_code)` untuk memeriksa deviasi terbuka sebelum rilis. `tb_deviation_impact`: `id`, `deviation_id` FK, `impact_type` (`LOT`, `BATCH`, `CUSTOMER`), `lot_id` null, `batch_id` null, `customer_code` null, `qty` decimal(18,4) null, `assessed_by` (`AUTO` atau pengguna), `assessed_at`; diisi dari penelusuran (`FR-QMS-042`).

CAPA: `tb_capa` (`id`, `capa_no` UQ, `source_type`, `source_id`, `title`, `description`, `status_code`, `owner_user`, `due_date`, `closed_at`); `tb_capa_action` (`id`, `capa_id`, `action_no`, `action_type` `CORRECTIVE`/`PREVENTIVE`, `description`, `owner_user`, `due_date`, `completed_at`, `evidence_file_id`, `status_code`); `tb_capa_effectiveness_check` (`id`, `capa_id`, `check_due_date`, `checked_at`, `checked_by`, `result` `EFFECTIVE`/`INEFFECTIVE`, `note`).

Komplain: `tb_complaint` (`id`, `complaint_no` UQ, `received_date`, `customer_code`, `item_code`, `batch_id` null, `delivery_order_id` null, `category_code`, `severity_rank` int, `description`, `status_code`, `investigation_summary`, `response_text`, `response_sent_at`, `closed_at`). Lampiran lewat `tb_file`.

`tb_quality_link`: `id`, `from_type`, `from_id`, `to_type`, `to_id`, `relation` (`DEVIATION_CAPA`, `COMPLAINT_DEVIATION`, `COMPLAINT_CAPA`, `RECALL_COMPLAINT`); UQ pasangan lengkap.

#### tb_recall ★ dan tb_recall_item

`tb_recall`: `id`, `recall_no` UQ, `mode` (`SIMULATION`, `ACTUAL`), `trigger_type`, `trigger_ref_type`, `trigger_ref_id`, `root_lot_id` null, `root_batch_id` null, `status_code`, `requested_by`, `requested_at`, `report_file_id` null, `result_hash` char(64). `tb_recall_item`: `id`, `recall_id` FK, `direction` (`FORWARD`, `BACKWARD`), `batch_id`, `delivery_order_id` null, `delivery_order_line_id` null, `customer_code` null, `qty_shipped` decimal(18,4), `qty_on_hand` decimal(18,4), `tree_depth` int. Hasil telusur **disimpan sebagai potret** supaya laporan recall dapat dicetak ulang identik (`TRC-004`).

### 4.6 Sales dan Delivery (SLS, DLV)

#### tb_sales_order ★ dan tb_sales_order_line ★

| Kolom `tb_sales_order` | Tipe | Catatan |
|---|---|---|
| `id` | bigint | PK (BaseEntity) |
| `so_no` | varchar(50) | UQ |
| `revision_no` | int | Revisi setelah disetujui menjadi versi baru dengan snapshot (`FR-SLS-015`) |
| `customer_code` | varchar(50) | FK `rf_customer` |
| `order_category_code` | varchar(10) | `OWN` atau `TOLL` (`enum_order_category`) |
| `customer_po_no` | varchar(50) null | |
| `order_date`, `requested_date` | date | |
| `ship_to_address_code` | varchar(50) null | FK `rf_customer_address` |
| `payment_term_code`, `currency_code` | varchar | |
| `status_code` | varchar(15) | `DRAFT`, `SUBMITTED`, `APPROVED`, `PARTIAL`, `COMPLETED`, `CANCELLED` |
| `row_version` | rowversion | |

| Kolom `tb_sales_order_line` | Tipe | Catatan |
|---|---|---|
| `id`, `so_id`, `line_no` | | UQ `(so_id, line_no)` |
| `item_code` | varchar(50) | FK; item `FG` |
| `qty_ordered` | decimal(18,4) | |
| `uom_code` | varchar(10) | |
| `unit_price` | decimal(18,2) null | **[TERBUKA]** (PRD Q-14) |
| `requested_date` | date null | |
| `qty_delivered` | decimal(18,4) | (P) jumlah `tb_do_so_link` aktif pada DO terkonfirmasi (`DLV-003`) |
| `qty_invoiced` | decimal(18,4) | (P) |
| `qty_remaining` | computed | `qty_ordered - qty_delivered` |
| `status_code` | varchar(15) | `OPEN`, `CLOSED`, `SHORT_CLOSED`, `CANCELLED` |
| `short_close_reason_code` | varchar(50) null | Wajib bila `SHORT_CLOSED` |

`CHECK (qty_delivered >= 0)`, `CHECK (qty_delivered <= qty_ordered)` (batas kelebihan kirim **[TERBUKA]**, TQ-08). Persetujuan SO lewat `tb_document_approval` (`FR-SLS-013`). `tb_sales_order_toll_material` (maklon): `id`, `so_line_id` FK, `item_code`, `qty_expected` decimal(18,4), `uom_code`, `owner_customer_code`, `qty_received` (P).

#### tb_delivery_order ★ dan tb_delivery_order_line ★

| Kolom `tb_delivery_order` | Tipe | Catatan |
|---|---|---|
| `id`, `do_no` | bigint, varchar(50) | PK, UQ |
| `customer_code` | varchar(50) | FK |
| `ship_to_address_code` | varchar(50) null | |
| `do_date` | date | |
| `status_code` | varchar(15) | `DRAFT`, `ALLOCATED`, `PICKED`, `CONFIRMED`, `DELIVERED`, `CANCELLED` |
| `link_status` | varchar(10) | (P) `UNLINKED` (**menunggu SO**), `PARTIAL`, `LINKED` |
| `carrier`, `vehicle_no`, `tracking_no` | nvarchar | |
| `confirmed_at`, `confirmed_by` | datetime2(3), varchar(100) null | |
| `ledger_txn_id` | uniqueidentifier null | Satu-satunya transaksi stok keluar (`DLV-001`) |
| `pod_file_id` | bigint null | FK `tb_file` |
| `row_version` | rowversion | |

Indeks `(link_status, do_date)` untuk daftar kerja "DO belum terkait SO" (`FR-DLV-021`) dan `(customer_code, do_date)`.

| Kolom `tb_delivery_order_line` | Tipe | Catatan |
|---|---|---|
| `id`, `do_id`, `line_no` | | UQ `(do_id, line_no)` |
| `item_code` | varchar(50) | FK `FG` |
| `fg_batch_id` | bigint | FK `tb_batch`; hanya batch berstatus `RELEASED` (`DLV-005`) |
| `qty` | decimal(18,4) | |
| `uom_code` | varchar(10) | |
| `qty_linked` | decimal(18,4) | (P) jumlah penghubung aktif ke SO |
| `qty_invoiced` | decimal(18,4) | (P); **`CHECK (qty_invoiced <= qty)`** (`DLV-004`) |
| `ledger_id` | bigint null | |

`CHECK (qty_linked >= 0 AND qty_linked <= qty)`. `tb_delivery_pick`: `id`, `do_line_id` FK, `pallet_id` null FK, `carton_id` null FK, `units` bigint, `picked_by`, `picked_at`; `CHECK (pallet_id IS NOT NULL OR carton_id IS NOT NULL)`.

#### tb_do_so_link ★ (BaseAuditEntity)

**Penghubung DO dan SO** (`DLV-002`): memungkinkan DO mendahului SO tanpa transaksi stok kedua.

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `do_line_id` | bigint | FK `tb_delivery_order_line` |
| `so_line_id` | bigint | FK `tb_sales_order_line` |
| `qty_linked` | decimal(18,4) | `CHECK (qty_linked > 0)` |
| `status_code` | varchar(10) | `ACTIVE`, `UNLINKED` |
| `linked_by`, `linked_at` | varchar(100), datetime2(3) | |
| `unlinked_by`, `unlinked_at` | varchar(100), datetime2(3) null | |
| `unlink_approval_id` | bigint null | FK `tb_document_approval` (`FR-DLV-024`) |

UQ terfilter `(do_line_id, so_line_id) WHERE status_code = 'ACTIVE'`. **Tabel ini sengaja tidak memiliki hubungan ke ledger.** Tes wajib memastikan pengaitan tidak menambah baris `tb_stock_ledger` (`AC-DLV-03`). Layanan pengaitan memvalidasi pelanggan yang sama, produk yang sama, dan `qty_linked` tidak melebihi sisa DO maupun sisa SO, lalu memperbarui `tb_delivery_order_line.qty_linked`, `tb_sales_order_line.qty_delivered`, dan `tb_delivery_order.link_status` dalam satu transaksi. Pengaitan satu DO ke beberapa SO didukung skema (banyak penghubung per baris DO) tetapi kebijakannya **[TERBUKA]** (PRD Q-12).

`tb_delivery_return` (BaseEntity): `id`, `return_no` UQ, `customer_code`, `do_id` null, `status_code`, `received_at`. `tb_delivery_return_line`: `id`, `return_id` FK, `line_no`, `item_code`, `fg_batch_id`, `qty` decimal(18,4), `reason_code`, `disposition` (`QUARANTINE`, `HOLD`, `REJECT`), `ledger_id`. Barang retur masuk berstatus mutu `QUARANTINE`/`HOLD` (`FR-DLV-030`).

### 4.7 Finance operasional (FIN)

Tanpa integrasi akuntansi. Dokumen disimpan di Kulla dan dikeluarkan lewat ekspor (4.1). Penguncian periode dikelola **lokal** karena belum ada sumber status periode dari software akuntansi.

`tb_finance_period` (BaseAuditEntity): `id`, `period_code` UQ (`YYYYMM`), `start_date`, `end_date`, `status_code` (`OPEN`, `CLOSED`), `closed_by`, `closed_at`. Layanan posting menolak dokumen di periode `CLOSED` (`FR-FIN-044`).

#### tb_sales_invoice ★ dan tb_sales_invoice_line

| Kolom `tb_sales_invoice` | Tipe | Catatan |
|---|---|---|
| `id`, `invoice_no` | bigint, varchar(50) | PK, UQ |
| `invoice_type` | varchar(15) | `GOODS`, `TOLL_SERVICE`, `CREDIT_NOTE` (`MKL-002`) |
| `original_invoice_id` | bigint null | FK diri sendiri (nota kredit) |
| `customer_code` | varchar(50) | FK |
| `so_id` | bigint null | |
| `invoice_date`, `due_date` | date | |
| `trigger_type` | varchar(15) | `PER_DELIVERY`, `TERMIN`, `COMBINED` (**[TERBUKA]**, PRD Q-13) |
| `status_code` | varchar(15) | `DRAFT`, `APPROVED`, `ISSUED`, `PARTIAL_PAID`, `PAID`, `CANCELLED` |
| `subtotal`, `tax_amount`, `total_amount` | decimal(18,2) | |
| `outstanding_amount` | decimal(18,2) | (P) |
| `period_code` | varchar(6) | FK `tb_finance_period.period_code` |
| `row_version` | rowversion | |

`CHECK (outstanding_amount >= 0 AND outstanding_amount <= total_amount)`. `tb_sales_invoice_line`: `id`, `invoice_id`, `line_no`, `source_type` (`DO_LINE`, `SO_LINE`, `TERMIN`, `SERVICE`), `do_line_id` null FK, `so_line_id` null FK, `item_code` null, `description` nvarchar(300), `qty` decimal(18,4), `uom_code`, `unit_price` decimal(18,2), `amount` decimal(18,2), `tax_code` null. Setiap baris bersumber `DO_LINE` menambah `tb_delivery_order_line.qty_invoiced` dalam transaksi yang sama; `CHECK` pada kolom itu mencegah penagihan ganda atau berlebih. Nota kredit mengurangi `qty_invoiced`.

#### Pembayaran dan clearance

`tb_ar_receipt` ★ (BaseEntity): `id`, `receipt_no` UQ, `customer_code`, `receipt_date`, `bank_code` FK, `amount` decimal(18,2), `method` (`TRANSFER`, `CASH`, `CHEQUE`), `reference_no`, `status_code` (`RECEIVED`, `CLEARED`, `BOUNCED`, `CANCELLED`), `cleared_at`, `cleared_by`, `unallocated_amount` decimal(18,2) (P); `CHECK (unallocated_amount >= 0 AND unallocated_amount <= amount)`. `tb_ar_receipt_allocation`: `id`, `receipt_id` FK, `invoice_id` FK, `amount` decimal(18,2); pembagian ke banyak invoice memakai **alokasi sisa** agar jumlah tepat (`UNT-008`). `outstanding_amount` invoice berkurang hanya oleh penerimaan berstatus `CLEARED` (`FR-FIN-018`; definisi rinci **[TERBUKA]**).

#### tb_supplier_bill ★ dan pembayaran pemasok

`tb_supplier_bill` (BaseEntity): `id`, `bill_no` UQ, `supplier_invoice_no`, `supplier_code`, `po_id` null, `bill_type` (`BILL`, `DEBIT_NOTE`), `original_bill_id` null, `bill_date`, `due_date`, `status_code`, `match_status` (`MATCHED`, `VARIANCE`, `VARIANCE_APPROVED`, `NOT_APPLICABLE`), `subtotal`, `tax_amount`, `total_amount` decimal(18,2), `outstanding_amount` (P); **UQ `(supplier_code, supplier_invoice_no)`** mencegah faktur pemasok ganda. `tb_supplier_bill_line`: `id`, `bill_id`, `line_no`, `po_line_id` null, `gr_line_id` null, `item_code`, `qty` decimal(18,4), `unit_price`, `amount` decimal(18,2), `price_variance` decimal(18,2), `qty_variance` decimal(18,4) (pencocokan tiga arah, `FR-FIN-030`).

`tb_ap_payment` (BaseEntity): `id`, `payment_no` UQ, `supplier_code`, `payment_date`, `bank_code` FK, `amount` decimal(18,2), `status_code` (`DRAFT`, `APPROVED`, `PAID`, `CLEARED`), `cleared_at`; persetujuan independen lewat `tb_document_approval`. `tb_ap_payment_allocation`: `id`, `payment_id` FK, `bill_id` FK, `amount` decimal(18,2).

### 4.8 Modul pendukung (SUP, M6): kerangka

Prioritas rendah dan dirinci di dokumen terpisah sebelum M6 dimulai. Berikut kerangka agar skema inti tidak berbenturan.

| Tabel | Isi utama |
|---|---|
| `rf_department`, `rf_position` | Kode dan nama |
| `tb_employee` | `employee_code` UQ, `user_id` null (tautan akun), `full_name`, `department_code`, `position_code`, `supervisor_employee_code` (dipakai alur persetujuan), `hire_date`, `status_code`; data pribadi minimal (kelas K8, tidak dihapus otomatis) |
| `rf_shift`, `tb_attendance_daily` | Shift; rekap harian per karyawan (`work_date`, `check_in_at`, `check_out_at`, `shift_code`, `source` `MACHINE`/`IMPORT`/`MANUAL`) |
| `rf_leave_type`, `tb_leave_request`, `tb_overtime_request` | Pengajuan dengan persetujuan atasan langsung lewat `tb_document_approval` |
| `rf_payroll_component`, `tb_salary_profile`, `tb_payroll_run`, `tb_payroll_item` | Komponen gaji, profil per karyawan, proses per periode, rincian. Akses data gaji wajib `VIEW_CONFIDENTIAL`. Cakupan pajak dan jaminan sosial **[TERBUKA]** |
| `rf_expense_category`, `tb_expense_claim`, `tb_expense_claim_line`, `tb_petty_cash_transaction` | Pengeluaran operasional dengan lampiran lewat `tb_file` |
| `rf_training_course`, `tb_training_record` | Matriks pelatihan dan kualifikasi (pemblokiran langkah produksi **[TERBUKA]**) |

## 5. Ketertelusuran: model dan kueri

### 5.1 Rantai tepi

| Tepi | Tabel |
|---|---|
| Lot → wadah | `tb_container.lot_id` |
| Lot atau wadah → batch bulk (penimbangan) | `tb_batch_consumption` (`MATERIAL`) |
| Batch bulk → drum WIP | `tb_container.batch_id` |
| Drum atau batch WIP → batch produk jadi (filling) | `tb_batch_consumption` (`WIP`, `WIP_RETURN`) |
| Lot kemasan dan label → batch produk jadi | `tb_batch_consumption` (`PRIMARY_PACK`, `SECONDARY_PACK`, `TERTIARY_PACK`, `LABEL`) |
| Batch → batch (gabung, rework, pecah) | `tb_batch_relation` |
| Batch produk jadi → karton dan palet | `tb_carton.fg_batch_id`, `tb_pallet.fg_batch_id` |
| Batch produk jadi → DO → customer | `tb_delivery_order_line.fg_batch_id` → `tb_delivery_order` |

### 5.2 Kueri contoh (ilustratif; belum dijalankan)

Mundur, dari batch produk jadi ke lot bahan:

```sql
WITH up AS (
    SELECT c.batch_id, c.source_lot_id, c.source_batch_id, 1 AS depth
    FROM tb_batch_consumption c
    WHERE c.batch_id = @fg_batch_id
    UNION ALL
    SELECT c.batch_id, c.source_lot_id, c.source_batch_id, up.depth + 1
    FROM up
    JOIN tb_batch_consumption c ON c.batch_id = up.source_batch_id
    WHERE up.source_batch_id IS NOT NULL AND up.depth < 10
)
SELECT DISTINCT l.lot_no, l.item_code, l.supplier_lot_no
FROM up
JOIN tb_lot l ON l.id = up.source_lot_id
WHERE up.source_lot_id IS NOT NULL;
```

Maju, dari satu lot ke customer:

```sql
WITH down AS (
    SELECT c.batch_id, 1 AS depth
    FROM tb_batch_consumption c
    WHERE c.source_lot_id = @lot_id
    UNION ALL
    SELECT c.batch_id, d.depth + 1
    FROM down d
    JOIN tb_batch_consumption c ON c.source_batch_id = d.batch_id
    WHERE d.depth < 10
)
SELECT DISTINCT dh.do_no, dh.customer_code, dl.item_code, dl.fg_batch_id, dl.qty
FROM down d
JOIN tb_delivery_order_line dl ON dl.fg_batch_id = d.batch_id
JOIN tb_delivery_order dh ON dh.id = dl.do_id
WHERE dh.status_code IN ('CONFIRMED', 'DELIVERED');
```

Catatan desain kueri:

- Kueri nyata juga mengikuti `tb_batch_relation` (gabung dan rework) agar rantai tidak putus (`TRC-003`), dan menetralkan `WIP_RETURN`.
- Batas kedalaman dan `OPTION (MAXRECURSION)` mencegah siklus tak terduga.
- Indeks pada `tb_batch_consumption` (`batch_id`, `source_lot_id`, `source_batch_id`, `source_container_id`) dan `tb_delivery_order_line (fg_batch_id)` adalah syarat performa `TRC-004`. Target waktu diukur pada volume data realistis sebelum M3 ditutup (TQ-06).
- Hasil simulasi recall disimpan di `tb_recall` dan `tb_recall_item` sebagai potret.

## 6. Pemetaan kebutuhan PRD ke tabel

| Modul PRD | Kebutuhan | Tabel utama |
|---|---|---|
| SLS | Master customer, produk, merek | `rf_customer`, `rf_customer_address`, `rf_item`, `rf_item_fg`, `rf_brand` |
| SLS | SO, baris, maklon, persetujuan, short close | `tb_sales_order`, `tb_sales_order_line`, `tb_sales_order_toll_material`, `tb_document_approval` |
| PRC | PR, PO, penerimaan parsial, karantina | `tb_purchase_request*`, `tb_purchase_order*`, `tb_po_line_pr_line`, `tb_goods_receipt*`, `tb_lot`, `tb_container` |
| PRC | Ledger, saldo, reservasi, FEFO | `tb_stock_ledger`, `tb_stock_balance`, `tb_stock_reservation` |
| PRC | Transfer, opname, pemusnahan, retur, label | `tb_stock_transfer*`, `tb_stock_adjustment*`, `tb_stock_count*`, `tb_disposal*`, `tb_supplier_return*`, `tb_label*` |
| MFG | Formula dan BOM berversi, kompatibilitas WIP | `tb_formula*`, `tb_bom_*`, `rf_wip_compatibility` |
| MFG | SPK, line clearance, Start dan Finish | `tb_production_order*`, `tb_line_clearance*`, `tb_status_history` |
| MFG | Penimbangan, mixing, hasil, yield | `tb_weighing_record`, `tb_process_*`, `tb_production_output`, `tb_stage_reconciliation` |
| MFG | WIP: saldo per batch dan drum, pemakaian parsial, sisa, gabung | `tb_batch`, `tb_container`, `tb_stock_balance`, `tb_batch_consumption`, `tb_wip_merge*`, `tb_batch_relation` |
| MFG | Filling dan packing | `tb_filling_record`, `tb_packaging_reconciliation`, `tb_label_verification`, `tb_carton`, `tb_pallet` |
| QMS | Spesifikasi, sampling, hasil uji, OOS | `tb_specification*`, `tb_qc_sample`, `tb_qc_inspection`, `tb_qc_result`, `tb_oos_investigation` |
| QMS | Approval QC dan QA terpisah, Rilis QA | `tb_quality_decision`, `tb_batch_review*`, `tb_esignature`, `tb_document_approval` |
| QMS | Deviasi, CAPA, komplain, recall | `tb_deviation*`, `tb_capa*`, `tb_complaint`, `tb_quality_link`, `tb_recall*` |
| DLV | Alokasi, DO, pengiriman parsial | `tb_delivery_order*`, `tb_delivery_pick`, `tb_stock_reservation` |
| DLV | DO sebelum SO dan pengaitan belakangan | `tb_do_so_link`, `tb_delivery_order.link_status` |
| FIN | Invoice parsial, AR, AP, pembayaran, clearance | `tb_sales_invoice*`, `tb_ar_receipt*`, `tb_supplier_bill*`, `tb_ap_payment*`, `tb_finance_period` |
| FIN | Ekspor Excel atau CSV berpipa | `rf_export_template`, `tb_data_export`, `tb_data_export_item` |
| SUP | HR, absensi, payroll, pengeluaran | Bagian 4.8 |
| DOC | Penomoran, snapshot, PDF, cetak ulang, label, file | `rf_document_type`, `tb_document_sequence`, `tb_document*`, `tb_file`, `tb_label*` |
| ADM | Akun, izin, persetujuan independen, audit, retensi | `um_*`, `um_group_menu_action`, `tb_document_approval`, `tb_status_history`, `tb_idempotency_key`, `rf_retention_policy`, `tb_legal_hold` |

## 7. Pemanfaatan komponen RyzCore

### 7.1 Dipakai apa adanya

`um_*` (akun, grup, menu, sesi), alur maker-checker `temp_*_pending`, parameter maintenance, `tb_notification` dan `tb_email_outbox`, `tb_audit_trail` dan `tb_log`, `rf_default_value`, `rf_files_upload_type`, `proc_seq` (hanya untuk keperluan framework).

### 7.2 Diperluas

| Komponen | Perluasan | Persetujuan |
|---|---|---|
| `IPermissionService` / `PermissionRules` | Membaca `um_group_menu_action` untuk aksi sensitif | Menyentuh framework: wajib gerbang bagian 3 AGENTS.md |
| `PermissionAction` | Tambahan nilai (`Post`, `Reverse`, `Adjust`, `Reprint`, `ManualEntry` pada M1) | Sama |
| Audit | Riwayat atomik kritis di database utama (`tb_status_history`, ledger, keputusan mutu) | Pola baru, bukan perubahan audit bawaan |
| Hangfire | Pekerjaan baru (render PDF, ekspor, verifikasi proyeksi, retensi, pembersihan idempotency, peringatan kedaluwarsa) | Menambah job |

### 7.3 Master yang didaftarkan ke parameter maintenance

Kartu baru di `ParameterSeeder.Cards`, `ParameterEngineService.AllowedTables`, dan stored procedure `usp_parameter_sytem_save` dan `usp_parameter_sytem_approval`: `rf_uom`, `rf_uom_conversion`, `rf_storage_condition`, `rf_brand`, `rf_supplier`, `rf_payment_term`, `rf_currency`, `rf_tax_code`, `rf_plant`, `rf_warehouse`, `rf_location`, `rf_equipment`, `rf_wip_compatibility`, `rf_receiving_check`, `rf_line_clearance_check`, `rf_test_parameter`, `rf_test_method`, `rf_sampling_plan`, `rf_batch_review_check`, `rf_deviation_class`, `rf_complaint_category`, `rf_bank_account`, `rf_reason_code`, `rf_document_type`, `rf_approval_rule`, `rf_retention_policy`, `rf_label_template`, `rf_export_template`.

Pengecualian halaman khusus (usulan, TQ-02): `rf_customer` (+ alamat), `rf_item` (+ konversi satuan dan bidang bersyarat). Dukungan **kunci komposit** pada Parameter Engine belum dipastikan; semua `rf_*` di atas memakai kunci tunggal (`*_code`) untuk menghindarinya.

### 7.4 Layanan dan stored procedure yang akan diusulkan

| Layanan | Tanggung jawab |
|---|---|
| `StockPostingService` | Posting ledger, saldo, reservasi, idempotency (2.8) |
| `DocumentNumberService` | Alokasi nomor (4.1) |
| `DocumentIssueService` | Penerbitan: snapshot, PDF (Playwright), penyimpanan, log cetak |
| `QualityDecisionService` | Transisi status mutu sah, pemisahan tugas, tanda tangan |
| `TraceabilityQueryService` | Kueri 5.2, simulasi recall |
| `DataExportService` | Ekspor Excel dan CSV berpipa dari `rf_export_template` |
| `ProjectionVerifier` (job) | Membandingkan kolom (P) dengan sumber (2.5) |

Daftar layar mengikuti pola `usp_v2_get_<entitas>_list` (paginasi di server) lewat query service; posting stok memakai kode C# dan pernyataan SQL berparameter, **bukan** dynamic SQL.

### 7.5 Penamaan menu dan izin

Pola `menu_unique`: `<MODUL>-<AREA>-<LST|MKR|APR>`, mis. `INV-STOCK-LST`, `QMS-DECISION-APR`. Menu keputusan penting (persetujuan QC dan QA) dipisah per grup (7.12b AGENTS.md). Penetapan daftar menu dan pemetaan grup dibahas di dokumen matriks izin.

## 8. Yang belum diverifikasi dan keputusan teknis terbuka

**Belum dilakukan.** Tidak ada build, migration, atau SQL yang dijalankan. Sintaks `CHECK`, indeks terfilter, trigger, `ISJSON`, dan kolom komputasi belum diuji pada SQL Server; versi SQL Server yang dipakai belum ditentukan (fitur-fitur ini membutuhkan SQL Server 2016 atau lebih baru).

| # | Hal | Keterangan |
|---|---|---|
| TQ-01 | Apakah produk **semi-solid** tetap ada, atau hanya liquid dan solid | `enum_physical_form` mendukung ketiganya |
| TQ-02 | Master kompleks (`rf_customer`, `rf_item`) memakai halaman khusus | Perlu persetujuan sebagai pengecualian terhadap aturan "parameter maintenance saja"; periksa dukungan kunci komposit pada Parameter Engine |
| TQ-03 | Presisi harga satuan | AGENTS.md menetapkan uang `decimal(18,2)`; harga per kg bahan baku mungkin butuh lebih banyak desimal |
| TQ-04 | Kolom audit dasar memakai `DateTime.Now`, bukan UTC | Kulla memakai kolom `*_at` UTC sendiri; perlu keputusan apakah kolom dasar diubah |
| TQ-05 | Alur maker-checker untuk `um_group_menu` belum dibaca | `um_group_menu_action` harus mengikutinya |
| TQ-06 | Volume dan partisi ledger, serta target waktu telusur | Diukur pada data realistis; partisi per tahun jika perlu |
| TQ-07 | Satu batch per palet | Asumsi; palet campuran batch membutuhkan tabel isi palet |
| TQ-08 | Toleransi kelebihan kirim terhadap SO | Saat ini `qty_delivered <= qty_ordered` |
| TQ-09 | Konstruksi `balance_key` | Satu fungsi tunggal, panjang maksimum 300, kolasi biner agar tidak ambigu |
| TQ-10 | Trigger dan migration EF | Trigger ditulis di dalam migration; uji pada database sekali pakai |
| TQ-11 | Ukuran snapshot JSON | Perlu pengukuran; kompresi atau pemisahan penyimpanan bila besar |
| TQ-12 | Skema Hangfire | Memakai skema bawaan di database utama atau skema terpisah |

**Pembaruan dokumen lain akibat perubahan nomor 1 (bagian 0):**

- **PRD bagian FIN:** `FR-FIN-040` sampai `FR-FIN-045` diganti dengan ekspor Excel/CSV berpipa, status ekspor, dan total kontrol; risiko R7 dan pertanyaan Q-02 diperbarui.
- **AGENTS.md 7.18 dan D7:** `IAccountingGateway` dan `ACC-001` sampai `ACC-006` diganti aturan ekspor berkas.

## 9. Lampiran: enumerasi dan seed

| Tabel | Nilai |
|---|---|
| `enum_quality_status` | `QUARANTINE` (Karantina), `PASSED` (Lolos), `HOLD`, `REJECTED` (Ditolak), `RELEASED` (Rilis) |
| `enum_quality_transition` | Pasangan `(from_status, to_status)` yang sah beserta `decision_type` dan aksi izin yang diperlukan: `QUARANTINE→PASSED/REJECTED/HOLD` (QC), `PASSED→HOLD` (QC atau QA), `HOLD→PASSED/REJECTED` (QA), `PASSED→RELEASED` untuk produk jadi (QA dengan tanda tangan). Menjadikan `QLT-001` berbasis data |
| `enum_ledger_txn_type` | `GR_RECEIPT`, `GR_REVERSAL`, `TRANSFER_OUT`, `TRANSFER_IN`, `STATUS_OUT`, `STATUS_IN`, `ISSUE_TO_PRODUCTION`, `CONSUME_WEIGH`, `SAMPLE`, `PRODUCE_BULK`, `WIP_ISSUE`, `WIP_RETURN`, `PACK_CONSUME`, `FG_RECEIPT`, `DELIVERY`, `CUSTOMER_RETURN`, `SUPPLIER_RETURN`, `ADJUST_PLUS`, `ADJUST_MINUS`, `COUNT_ADJUST`, `DESTROY`, `SPLIT`, `MERGE`, `REVERSAL` |
| `enum_doc_status` | Kunci `(status_group, status_code)`; kelompok `PR`, `PO`, `SPK`, `SO`, `DO`, `GR`, `INV`, dan seterusnya |
| `enum_item_type` | `RAW`, `PACK_PRIMARY`, `PACK_SECONDARY`, `PACK_TERTIARY`, `LABEL`, `BULK`, `FG`, `CONSUMABLE` |
| `enum_physical_form` | `LIQUID`, `SEMI_SOLID`, `SOLID`, `NA` |
| `enum_location_type` | `RAW`, `PACK`, `WIP`, `FG`, `QUARANTINE`, `REJECT`, `STAGING`, `PRODUCTION` |
| `enum_owner_type` | `OWN`, `CUSTOMER` |
| `enum_order_category` | `OWN`, `TOLL` |
| `enum_container_type` | `DRUM`, `IBC`, `BAG`, `PAIL`, `TOTE`, `CARBOY` |
| `enum_permission_action` | `POST`, `REVERSE`, `ADJUST`, `REPRINT`, `MANUAL_ENTRY`, `VERIFY`, `VIEW_CONFIDENTIAL`, `RELEASE`, `SIGN` |

### Riwayat revisi

| Versi | Tanggal | Catatan |
|---|---|---|
| 0.1 | 24 Nov 2026 | Draf awal rancangan tabel: konvensi, sekitar 160 tabel, ketertelusuran, pemetaan PRD, hal belum terverifikasi |
