# TECH_DESIGN — Kulla ERP Manufacturing

> Status: **DRAFT v0.5** (24 Nov 2026) — rancangan database untuk ditinjau technical supervisor.
> Dasar: PRD Kulla v0.1, AGENTS.md v1.0, skill `ryzcore-skill`, dan `FRAMEWORK-REFERENCE.md` RyzCore.
> Cakupan dokumen ini: **rancangan tabel**. Belum ada kode, migration, atau stored procedure yang dibuat atau dijalankan.

## 0. Perubahan dari PRD v0.1 dan keputusan terbaru

| # | Perubahan | Dampak di dokumen ini |
|---|---|---|
| 1 | **Software akuntansi belum ditentukan, integrasi dibuang.** Diganti dengan **ekspor Excel atau CSV berdelimiter pipa (`\|`)** | Tidak ada `IAccountingGateway`, outbox akuntansi, atau tabel pemetaan akun. Diganti `rf_doc_export_template`, `tb_doc_export`, `tb_doc_export_item` (4.1). Rekonsiliasi menjadi laporan status ekspor dan total kontrol |
| 2 | **Bentuk fisik produk: liquid, semi-solid, dan solid** | `rf_prc_item.physical_form` mendukung `LIQUID`, `SEMI_SOLID`, `SOLID`. Densitas wajib hanya bila item dihitung massa-volume. **Dikonfirmasi:** semi-solid tetap ada (TQ-01) |
| 3 | Kategori regulasi (kosmetik, obat, pangan) **belum spesifik** (dijawab: manufaktur barang konsumsi) | Tidak mengubah struktur tabel. Sampel pertinggal dan sertifikat analisis produk jadi dibuat **opsional lewat flag** sampai kategori dikonfirmasi. Retensi memakai default 7.15 AGENTS.md, dikonfigurasi di `rf_adm_retention_policy` |
| 4 | **Penamaan tabel berawalan modul:** `tb_<modul>_*` dan `rf_<modul>_*` (AGENTS.md `DB-001` s.d. `DB-005`). **Perluasan ke `rf_*` disetujui** | Seluruh nama tabel di dokumen ini memakai pola itu (mis. `tb_sls_order`, `tb_prc_stock_ledger`, `rf_prc_item`). Tabel bawaan RyzCore (`um_*`, `tb_audit_trail`, dan seterusnya) tidak diganti |
| 5 | **Modul HRIS** menggantikan modul pendukung | Bagian 4.8 dirombak total dengan logika dari Phoenix: karyawan, kontrak, shift, absensi, buku besar cuti, lembur, payroll berbaris komponen, pinjaman, pelatihan dan kualifikasi, terminasi (`tb_hris_*`, `rf_hris_*`) |
| 6 | **Pengeluaran operasional dipindah ke FIN** | `tb_fin_expense_*` dan kas kecil di 4.8b, mengikuti letaknya di Phoenix |
| 7 | **Lembur dibayar lewat payroll saja** (tanpa konversi ke hari libur pengganti) | `tb_hris_overtime_request` tanpa kolom CDO; buku besar cuti tanpa `CDO_GRANT`; tarif lewat `rf_hris_overtime_rule` |
| 8 | **Payroll: catat dan ekspor saja**, tanpa rumus pajak | `tb_hris_payroll_tax` dan `rf_hris_ptkp` dihapus; pajak dicatat atau diimpor sebagai komponen manual (`HRS-009`) |
| 9 | **Absensi: impor berkas saja** (tanpa perangkat atau aplikasi mobile) | Log hanya bersumber `IMPORT` dan `MANUAL`; kolom lokasi dihapus; ditambah `rf_hris_attendance_import_template` |
| 10 | **Kualifikasi personel menjadi syarat** aksi produksi dan mutu | Ditambah `rf_hris_qualification_requirement` dan `tb_hris_qualification_denial`; tabel kualifikasi dipindah ke **M2** (HRIS minimal), bukan M6 |
| 11 | **Keputusan lanjutan 24 Nov 2026** (TQ-01 s.d. TQ-21, PRD Q-06 s.d. Q-29) | Harga satuan `decimal(18,4)`; penomoran tanpa celah untuk `INV`, `DO`, `SPK`, `GRN`; saldo awal lewat opname dan ledger (`OPENING_BALANCE`); input bobot manual sebagai jalur normal; nomor batch produk jadi turunan bulk; penggabungan batch bersyarat; aturan persetujuan dan kualifikasi diatur lewat menu; toleransi kelebihan kirim per customer; tagihan maklon per termin (`tb_sls_order_termin`); daftar harga sederhana IDR (`rf_sls_price_list`); pengaturan umum `rf_adm_setting`; impor Excel karyawan (`tb_hris_employee_import`) |

Dokumen terkait yang sudah diperbarui: PRD (HRIS 7.7, alur SDM 4.6, FIN, milestone) dan AGENTS.md v0.5 (penamaan, 7.18, 7.19). Lihat bagian 8.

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

### 2.2 Penamaan, prefix, dan pewarisan kelas

**Penamaan tabel:** `tb_<modul>_<entitas>` untuk transaksi dan `rf_<modul>_<entitas>` untuk master. Kode modul: `adm`, `doc`, `prc`, `mfg`, `qms`, `sls`, `dlv`, `fin`, `hris`. Modul pemilik adalah satu-satunya penulis tabelnya (`DB-002`); master yang dipakai lintas modul (item, lokasi, satuan) dimiliki `prc` (`DB-005`). Nama tidak mengulang kode modul di tengah (`tb_sls_order`, bukan `tb_sls_sales_order`).

| Kode | Modul | Contoh |
|---|---|---|
| `adm` | Administrasi | `tb_adm_document_approval`, `rf_adm_retention_policy` |
| `doc` | Dokumen, file, label, ekspor | `tb_doc_document`, `tb_doc_label` |
| `prc` | Procurement, gudang, stok, master item | `tb_prc_stock_ledger`, `rf_prc_item` |
| `mfg` | Produksi | `tb_mfg_batch`, `rf_mfg_equipment` |
| `qms` | Quality | `tb_qms_quality_decision` |
| `sls` | Sales | `tb_sls_order`, `rf_sls_customer` |
| `dlv` | Delivery | `tb_dlv_so_link` |
| `fin` | Finance operasional | `tb_fin_sales_invoice` |
| `hris` | Sumber daya manusia | `tb_hris_leave_ledger`, `rf_hris_shift` |

**Prefix dan pewarisan:**

| Prefix | Dipakai untuk | Pewarisan entity | Cara dikelola |
|---|---|---|---|
| `rf_` | Master dan referensi sederhana | `BaseEntity` | **Parameter maintenance** (maker dan approval) lewat `ParameterSeeder.Cards`; tidak ada halaman CRUD |
| `rf_` (kompleks) | Master dengan anak atau aturan khusus (mis. `rf_sls_customer` dengan alamat) | `BaseEntity` | Halaman khusus dengan maker-checker `temp_<nama>_pending`; **pengecualian yang diajukan** (TQ-02) |
| `tb_` dokumen | SO, PO, SPK, DO, invoice, dan sebagainya | `BaseEntity` (butuh persetujuan) atau `BaseAuditEntity` | Layanan dan halaman bisnis |
| `tb_` immutable | Ledger stok, riwayat status, tanda tangan, snapshot, log cetak | **Tanpa kelas dasar** | Hanya insert. `isDeleted` tidak dipakai (`AUD-005`) |
| `enum_` | Nilai enumerasi referensi | Mengikuti pola `enum_*` bawaan | Seeder |
| `temp_*_pending` | Staging maker-checker | Pola bawaan | Hanya untuk fitur CRUD yang memakainya |
| `um_` | Pengguna dan akses | Bawaan RyzCore | Hanya penambahan `um_module`,`um_group_module` dan `um_group_data_scope`. Penambahan kolom module_id pada table `um_menu` dan kolom action_code pada table `um_group_menu` |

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
| Uang (total) | `decimal(18,2)` | |
| Harga satuan | `decimal(18,4)` | Diputuskan (TQ-03); total tetap `(18,2)` |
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
| Trigger `INSTEAD OF UPDATE, DELETE` yang melempar error | `tb_prc_stock_ledger`, `tb_adm_status_history`, `tb_adm_esignature`, `tb_doc_snapshot`, `tb_doc_print_log`, `tb_doc_label_print_log`, `tb_qms_quality_decision` |
| `CHECK (qty_on_hand >= 0)`, `CHECK (qty_reserved >= 0 AND qty_reserved <= qty_on_hand)` | `tb_prc_stock_balance` (`STK-004`, `STK-006`) |
| `CHECK (qty_invoiced <= qty)` | `tb_dlv_order_line` (`DLV-004`) |
| `UNIQUE` | Nomor dokumen, label, kunci idempotency, pasangan penghubung |
| Hak akses akun aplikasi | Tidak diberi `UPDATE/DELETE` langsung pada tabel immutable (di luar migration) |

### 2.8 Konkurensi dan posting stok

Semua pergerakan stok melewati **satu layanan posting** (usulan `StockPostingService` di Application, implementasi di Infrastructure). Algoritma:

```text
1. Mulai transaksi (IUnitOfWork.BeginTransactionAsync).
2. Periksa tb_adm_idempotency_key (scope, key). Jika sudah sukses: kembalikan hasil lama.
3. Urutkan baris posting menurut balance_key (mencegah deadlock).
4. Untuk tiap baris:
   a. UPDATE tb_prc_stock_balance
        SET qty_on_hand = qty_on_hand + @delta, ...
      WHERE balance_key = @key AND qty_on_hand + @delta >= 0;
      -- satu pernyataan atomik; 0 baris terpengaruh = saldo tidak cukup -> tolak
   b. Jika baris saldo belum ada dan delta positif: INSERT dengan penanganan
      duplikat (UNIQUE balance_key), lalu ulangi 4a.
   c. INSERT tb_prc_stock_ledger (baris tak berubah) dengan balance_after.
5. Perbarui proyeksi terkait (mis. qty_received, qty_consumed) dan tb_adm_status_history.
6. Simpan hasil idempotency, commit.
7. Jika error 1205 (deadlock) atau konflik rowversion: ulangi dengan batas percobaan.
```

Dasar keputusan: `UPDATE ... WHERE qty_on_hand + @delta >= 0` adalah satu pernyataan atomik sehingga dua pengguna serentak tidak dapat melewati batas saldo, dan constraint `CHECK` menjadi pengaman kedua (`TRX-004`, `TRX-005`). Header dokumen yang diedit banyak orang memakai `row_version`.

### 2.9 Idempotency

`tb_adm_idempotency_key(scope, idem_key, user_id)` unik. Klien membawa kunci pada setiap aksi yang mengubah stok atau uang; kunci dibuat di sisi klien per niat pengguna (bukan per percobaan). Constraint unik di database yang menjadi jaminan, bukan cache (`TRX-002`). Kunci kedaluwarsa dibersihkan oleh job, bukan dihapus saat transaksi.

### 2.10 Migration dan seeding

- Migration baru di `Infrastructure/Migrations/Main`, satu per kelompok milestone (daftar 3.2). Tidak ada penyuntingan migration yang sudah diterapkan.
- Trigger, constraint `CHECK`, dan indeks yang tidak dapat diungkapkan di EF ditulis sebagai SQL di dalam migration (`migrationBuilder.Sql`).
- Seed: `enum_*`, `rf_adm_reason_code`, `rf_adm_setting` (`DLV.UNLINKED_DO_MAX_DAYS = 14`), `rf_doc_type` (`allow_gap = 0` untuk `INV`, `DO`, `SPK`, `GRN`), `rf_qms_deviation_class` (minor, major, kritis), `rf_hris_leave_type` (tahunan, sakit, izin, cuti bersama), `rf_adm_retention_policy`, `enum_permission_action`, dan kartu parameter lewat `ParameterSeeder`.
- Daftar kartu parameter harus sinkron di tiga tempat sesuai skill: `ParameterSeeder.Cards`, `ParameterEngineService.AllowedTables`, dan stored procedure `usp_parameter_sytem_save` dan `usp_parameter_sytem_approval`.

Ceklis untuk setiap tabel baru: file entity di `Domain/Entities/<nama>.cs`, `DbSet` dan `HasKey`/`HasIndex` di `KullaDbContext`, migration, kartu parameter (untuk `rf_*` sederhana), dan pengujian.

## 3. Peta tabel

### 3.1 Inventaris per modul

Jumlah tabel baru sekitar **197**. Tabel bertanda ★ dirinci kolomnya di bagian 4; sisanya diberi daftar kolom ringkas. Awalan mengikuti `DB-001` sampai `DB-005` (AGENTS.md bagian 5): `tb_<modul>_<entitas>` dan `rf_<modul>_<entitas>`.

| Modul | Tabel |
|---|---|
| **Fondasi dan ADM** | `um_group_menu`★, `um_group_data_scope`, `enum_permission_action`, `rf_adm_approval_rule`, `rf_adm_reason_code`, `rf_adm_setting`, `rf_adm_retention_policy`★, `tb_adm_document_approval`★, `tb_adm_esignature`★, `tb_adm_status_history`★, `tb_adm_idempotency_key`★, `tb_adm_outbox_message`, `tb_adm_legal_hold` |
| **Dokumen, label, file, ekspor (DOC)** | `rf_doc_type`★, `rf_doc_template`, `rf_doc_label_template`, `rf_doc_export_template`, `tb_doc_sequence`★, `tb_doc_document`★, `tb_doc_snapshot`★, `tb_doc_print_log`, `tb_doc_file`★, `tb_doc_label`★, `tb_doc_label_print_log`, `tb_doc_export`★, `tb_doc_export_item` |
| **PRC dan stok** | `rf_prc_uom`, `rf_prc_uom_conversion`, `rf_prc_storage_condition`, `rf_prc_item`★, `rf_prc_item_fg`, `rf_prc_supplier`, `rf_prc_plant`, `rf_prc_warehouse`, `rf_prc_location`★, `rf_prc_receiving_check`, `tb_prc_purchase_request`, `tb_prc_purchase_request_line`, `tb_prc_purchase_order`★, `tb_prc_purchase_order_line`★, `tb_prc_po_line_pr_line`, `tb_prc_goods_receipt`★, `tb_prc_goods_receipt_line`★, `tb_prc_goods_receipt_inspection`, `tb_prc_lot`★, `tb_prc_container`★, **`tb_prc_stock_ledger`★**, **`tb_prc_stock_balance`★**, `tb_prc_stock_reservation`★, `tb_prc_stock_transfer`, `tb_prc_stock_transfer_line`, `tb_prc_stock_adjustment`, `tb_prc_stock_adjustment_line`, `tb_prc_stock_count`, `tb_prc_stock_count_line`, `tb_prc_disposal`, `tb_prc_disposal_line`, `tb_prc_supplier_return`, `tb_prc_supplier_return_line` |
| **MFG** | `rf_mfg_equipment`, `rf_mfg_wip_compatibility`★, `rf_mfg_line_clearance_check`, `tb_mfg_formula`, `tb_mfg_formula_version`★, `tb_mfg_formula_ingredient`★, `tb_mfg_formula_process_step`, `tb_mfg_formula_version_spec`, `tb_mfg_bom_version`★, `tb_mfg_bom_component`, `tb_mfg_production_order`★, `tb_mfg_production_order_material`, `tb_mfg_line_clearance`, `tb_mfg_line_clearance_item`, `tb_mfg_batch`★, **`tb_mfg_batch_consumption`★**, `tb_mfg_batch_relation`★, `tb_mfg_weighing_record`★, `tb_mfg_process_step_record`, `tb_mfg_process_parameter_record`, `tb_mfg_production_output`★, `tb_mfg_wip_merge`, `tb_mfg_wip_merge_source`, `tb_mfg_filling_record`, `tb_mfg_packaging_reconciliation`, `tb_mfg_label_verification`, `tb_mfg_carton`, `tb_mfg_pallet`★, `tb_mfg_stage_reconciliation`★, `tb_mfg_equipment_cleaning_status` |
| **QMS** | `rf_qms_test_parameter`, `rf_qms_test_method`, `rf_qms_batch_review_check`, `rf_qms_deviation_class`, `rf_qms_complaint_category`, `rf_qms_sampling_plan`, `tb_qms_specification`, `tb_qms_specification_version`★, `tb_qms_specification_parameter`★, `tb_qms_qc_sample`★, `tb_qms_qc_inspection`★, `tb_qms_qc_result`★, `tb_qms_oos_investigation`, **`tb_qms_quality_decision`★**, `tb_qms_batch_review`★, `tb_qms_batch_review_item`, `tb_qms_deviation`★, `tb_qms_deviation_impact`, `tb_qms_capa`, `tb_qms_capa_action`, `tb_qms_capa_effectiveness_check`, `tb_qms_complaint`, `tb_qms_quality_link`, `tb_qms_recall`, `tb_qms_recall_item` |
| **SLS** | `rf_sls_brand`, `rf_sls_price_list`, `rf_sls_customer`★, `rf_sls_customer_address`, `tb_sls_order`★, `tb_sls_order_line`★, `tb_sls_order_toll_material`, `tb_sls_order_termin`★ |
| **DLV** | `tb_dlv_order`★, `tb_dlv_order_line`★, `tb_dlv_pick`, **`tb_dlv_so_link`★**, `tb_dlv_return`, `tb_dlv_return_line` |
| **FIN** | `rf_fin_payment_term`, `rf_fin_currency`, `rf_fin_tax_code`, `rf_fin_bank_account`, `rf_fin_expense_category`, `rf_fin_petty_cash_fund`, `tb_fin_period`, `tb_fin_sales_invoice`★, `tb_fin_sales_invoice_line`, `tb_fin_ar_receipt`★, `tb_fin_ar_receipt_allocation`, `tb_fin_supplier_bill`★, `tb_fin_supplier_bill_line`, `tb_fin_ap_payment`, `tb_fin_ap_payment_allocation`, `tb_fin_expense_claim`★, `tb_fin_expense_claim_line`, `tb_fin_petty_cash_transaction` |
| **HRIS (M2 minimal, M6 lengkap)** | `rf_hris_department`, `rf_hris_job_title`, `rf_hris_job_grade`, `rf_hris_employment_status`, `rf_hris_shift`, `rf_hris_holiday`, `rf_hris_leave_type`★, `rf_hris_payroll_component`, `rf_hris_payroll_group`, `rf_hris_payroll_group_component`, `rf_hris_bpjs_rule`, `rf_hris_payroll_cutoff`, `rf_hris_loan_category`, `rf_hris_training_course`, `rf_hris_qualification`★, `rf_hris_qualification_requirement`★, `rf_hris_overtime_rule`, `rf_hris_attendance_import_template`, `rf_hris_sanction_type`, `rf_hris_termination_type`, `tb_hris_employee`★, `tb_hris_employee_contract`★, `tb_hris_employee_family`, `tb_hris_employee_import`, `tb_hris_employee_movement`, `tb_hris_delegation`, `tb_hris_shift_roster`, `tb_hris_attendance_log`★, `tb_hris_attendance_import`, `tb_hris_attendance_daily`★, `tb_hris_attendance_correction`, `tb_hris_leave_request`★, `tb_hris_leave_ledger`★, `tb_hris_leave_balance`★, `tb_hris_mass_leave`, `tb_hris_mass_leave_detail`, `tb_hris_overtime_request`★, `tb_hris_salary_profile`★, `tb_hris_salary_profile_component`, `tb_hris_payroll_run`★, `tb_hris_payroll_item`★, `tb_hris_payroll_item_line`★, `tb_hris_employee_loan`★, `tb_hris_employee_loan_schedule`, `tb_hris_training_session`, `tb_hris_training_attendance`, `tb_hris_employee_qualification`★, `tb_hris_qualification_denial`, `tb_hris_sanction`, `tb_hris_termination`★, `tb_hris_termination_checklist` |

### 3.2 Tabel per milestone (migration)

| Migration | Milestone | Isi |
|---|---|---|
| `Kulla_M1_Foundation` | M1 | Enum, ADM tambahan (termasuk `rf_adm_setting`), saldo awal (`OPENING_BALANCE`), dokumen, file, label, ekspor, retensi, idempotency, master inti (`rf_prc_uom`, `rf_prc_item`, `rf_prc_location`, dan seterusnya), `tb_prc_lot`, `tb_prc_container`, ledger, saldo, reservasi |
| `Kulla_M2_Procurement_Production` | M2 | PR, PO, penerimaan, stok (transfer, penyesuaian, opname, pemusnahan, retur), spesifikasi dan QC bahan masuk, formula, BOM, SPK, batch, penimbangan, mixing, WIP, **dan HRIS minimal**: `tb_hris_employee`, `tb_hris_employee_import`, `rf_hris_department`, `rf_hris_training_course`, `rf_hris_qualification`, `rf_hris_qualification_requirement`, `tb_hris_training_session`, `tb_hris_training_attendance`, `tb_hris_employee_qualification`, `tb_hris_qualification_denial` |
| `Kulla_M3_Quality_Fill_Pack` | M3 | IPC, QC WIP dan FG, OOS, deviasi, CAPA, komplain, tinjauan batch dan Rilis QA, filling, packing, rekonsiliasi, recall |
| `Kulla_M4_Commercial` | M4 | SO, termin, daftar harga, DO, penghubung DO-SO, retur customer |
| `Kulla_M5_Finance` | M5 | Invoice, AR, AP, pembayaran, periode, pengeluaran operasional dan kas kecil |
| `Kulla_M6_Hris` | M6 | Sisa HRIS: kontrak, keluarga, mutasi, delegasi, shift, impor dan rekap absensi, cuti, lembur, payroll, pinjaman, sanksi, terminasi; kolom lengkap `tb_hris_employee` |

Catatan: master dan stok dibutuhkan sejak M1 karena ledger adalah fondasi. Ledger, saldo, dan label **tidak boleh** menunggu modul bisnis.

### 3.3 Kelas retensi per kelompok tabel

Mengikuti 7.15 AGENTS.md. Kolom ini menjadi acuan isi `rf_adm_retention_policy`.

| Kelas | Tabel |
|---|---|
| K1 Keuangan | `tb_fin_sales_invoice*`, `tb_fin_ar_*`, `tb_fin_supplier_bill*`, `tb_fin_ap_*`, `tb_prc_purchase_order*`, `tb_prc_goods_receipt*`, `tb_hris_payroll_*`, `tb_doc_export*` |
| K2 Batch dan mutu | `tb_mfg_batch*`, `tb_mfg_production_order*`, `tb_mfg_weighing_record`, `tb_mfg_process_*`, `tb_mfg_filling_record`, `tb_qms_qc_*`, `tb_qms_quality_decision`, `tb_qms_batch_review*`, `tb_qms_deviation*`, `tb_qms_capa*`, `tb_qms_complaint`, `tb_qms_recall*`, `tb_adm_esignature` |
| K3 Ledger dan ketertelusuran | `tb_prc_stock_ledger`, `tb_prc_lot`, `tb_prc_container`, `tb_mfg_batch_consumption`, `tb_mfg_batch_relation`, `tb_doc_label*`, `tb_mfg_carton`, `tb_mfg_pallet`, `tb_dlv_order*`, `tb_dlv_so_link` |
| K4 Lampiran | `tb_doc_file` (mengikuti pemilik) |
| K5 Audit | `tb_adm_status_history`, `tb_adm_document_approval`, audit bawaan |
| K6 Log | `tb_log`, `tb_log_activity`, `tb_adm_outbox_message` |
| K7 Master | `rf_*` (selama masih dirujuk) |
| K8 HR | `tb_hris_employee*`, `tb_hris_attendance_*`, `tb_hris_leave_*`, `tb_hris_overtime_request`, `tb_hris_termination*` (tidak dihapus otomatis, `RET-008`) |
| K9 Sementara | pratinjau dokumen, berkas karantina ditolak, `tb_adm_idempotency_key` kedaluwarsa |

## 4. Rancangan tabel

**Catatan notasi.** `PK` kunci primer, `FK` kunci asing, `UQ` unik, `(P)` kolom proyeksi (2.5), `BaseEntity` dan `BaseAuditEntity` berarti kolom dasar RyzCore **tidak ditulis ulang**. Kolom `row_version` ditulis sebagai `rowversion`. Tabel yang ditandai *immutable* tidak mewarisi kelas dasar dan hanya menerima `INSERT`.

### 4.1 Fondasi, administrasi, dokumen, label, file, dan ekspor

#### um_group_menu ★ (BaseEntity)

Izin aksi sensitif (D5, AGENTS.md 7.12b). Tabel baru di rumpun `um_*`; tidak mengubah `um_user_group` dan flag yang ada. Menambah kolom pada table um_group_menu

| Kolom | Tipe | Catatan |
|---|---|---|
| `action_code` | varchar(30) | FK `enum_permission_action` |

UQ `(group_id, menu_id, action_code)`. `IPermissionService` membaca tabel ini **hanya** untuk aksi bertanda sensitif. Grup `00` tidak mem-bypass pemisahan tugas dan tanda tangan (`SEC-006`). Cara perubahan izin masuk maker-checker mengikuti alur `um_group_menu` yang ada dan harus dibaca dulu sebelum desain final (TQ-05).

`enum_permission_action`: `action_code` PK varchar(30), `action_name`, `is_sensitive`, `requires_reauth`, `requires_second_approver`. Seed: `POST`, `REVERSE`, `ADJUST`, `REPRINT`, `MANUAL_ENTRY`, `VERIFY`, `VIEW_CONFIDENTIAL`, `RELEASE`, `SIGN`.

`um_group_data_scope` (BaseEntity): `id` PK, `group_id` FK, `scope_type` varchar(20) (`CUSTOMER`, `PLANT`), `scope_code` varchar(50); UQ `(group_id, scope_type, scope_code)`. Dipakai query service untuk membatasi formula dan data customer maklon (`SEC-004`).

`rf_adm_approval_rule` (BaseEntity, parameter maintenance): `approval_rule_code` PK, `doc_type_code` FK, `level_no` int, `min_amount` decimal(18,2) null, `max_amount` decimal(18,2) null, `approver_group_id` varchar(20), `requires_signature` bit. Aturan diisi **lewat menu** oleh pengguna yang diberi hak akses menu itu (maker-checker) ketika angka tersedia. Tanpa aturan berlaku **default satu tingkat** ke grup penyetuju yang ditetapkan per jenis dokumen; dokumen tanpa grup penyetuju tidak dapat diajukan (`ADM-001`).

`um_module` (Master Data Modul) :
   - `module_id` (PK, nvarchar,50)
   - `module_code` (nvarchar,10) -> Contoh: 'SLS', 'MFG', 'SET'
   - `module_name` (nvarchar,50) -> Contoh: 'Sales', 'Manufacturing'
   - `module_icon` (nvarchar,50)
   - `module_url` (nvarchar,255) -> Contoh: '/sales/dashboard'
   - `order` (int) -> Urutan carousel
   - *baseEntity class*

`um_group_module` (Mapping Hak Akses Modul) :
   - `group_module_id` (PK, nvarchar,50)
   - `group_id` (FK ke tabel Roles bawaan RyzCore)
   - `module_id` (FK ke tabel Modules)
   - *baseEntity class*

#### tb_adm_document_approval ★ (BaseAuditEntity)

Catatan persetujuan independen per dokumen, dipakai lintas modul (SO, PR, PO, SPK, invoice, penyesuaian stok).

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `doc_type_code` | varchar(20) | FK `rf_doc_type` |
| `doc_id` | bigint | ID dokumen sumber |
| `doc_no` | varchar(50) | Salinan nomor untuk pencarian |
| `level_no` | int | Tingkat persetujuan |
| `approval_rule_code` | varchar(50) null | FK `rf_adm_approval_rule` |
| `requested_by` | varchar(100) | Pembuat dokumen |
| `requested_at` | datetime2(3) | UTC |
| `approver_user_id` | varchar(100) null | |
| `decision` | varchar(20) | `PENDING`, `APPROVED`, `REJECTED`, `CANCELLED` |
| `decided_at` | datetime2(3) null | |
| `reason` | nvarchar(500) null | |
| `esignature_id` | bigint null | FK `tb_adm_esignature` |

UQ `(doc_type_code, doc_id, level_no)`. **`CHECK (approver_user_id IS NULL OR approver_user_id <> requested_by)`** menegakkan "pembuat tidak boleh menyetujui" di level database (`SEC-003`), selain di service.

#### tb_adm_esignature ★ (immutable)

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

#### tb_adm_status_history ★ (immutable)

Riwayat perubahan status entitas apa pun yang kritis, **ditulis dalam transaksi yang sama** dengan perubahannya (`AUD-002`).

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `entity_type` | varchar(50) | mis. `PRODUCTION_ORDER`, `SALES_ORDER` |
| `entity_id` | bigint | |
| `from_status`, `to_status` | varchar(30) | |
| `reason_code` | varchar(50) null | FK `rf_adm_reason_code` |
| `reason_text` | nvarchar(500) null | |
| `actor_user_id` | varchar(100) | |
| `changed_at` | datetime2(3) | UTC |
| `txn_id` | uniqueidentifier null | Mengikat ke transaksi ledger bila ada |

Indeks `(entity_type, entity_id, id)`. Perubahan **status mutu** memakai `tb_qms_quality_decision` (4.5), bukan tabel ini.

#### tb_adm_idempotency_key ★ (BaseAuditEntity)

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

`tb_adm_outbox_message` (tanpa kelas dasar): `id` PK, `message_type` varchar(80), `payload` nvarchar(max), `created_at`, `available_at`, `processed_at` null, `attempts` int, `last_error` nvarchar(2000) null, `status` varchar(15); indeks `(status, available_at)`. Dipakai untuk serah-terima transaksional ke Hangfire (`INF-002`).

`rf_adm_reason_code` (BaseEntity, parameter maintenance): `reason_code` PK, `reason_category` varchar(30) (`ADJUST`, `MANUAL_ENTRY`, `REPRINT`, `HOLD`, `REJECT`, `FEFO_OVERRIDE`, `CANCEL`, `SHORT_CLOSE`, `DISPOSAL`, `OTHER`), `reason_name`, `requires_text` bit.

`rf_adm_setting` (BaseEntity, parameter maintenance): `setting_code` PK (`<MODUL>.<NAMA>`), `module_code`, `setting_name`, `data_type` (`INT`, `DECIMAL`, `BOOL`, `TEXT`), `setting_value` nvarchar(200), `unit`, `description`. Menyimpan angka yang **dapat dikonfigurasi** tanpa perubahan kode. Seed awal: `DLV.UNLINKED_DO_MAX_DAYS = 14` (batas pengaitan DO ke SO), `HRIS.CONTRACT_EXPIRY_WARN_DAYS`, `QMS.RETAIN_SAMPLE_DEFAULT = 0`, `PRC.ALLOW_PO_WITHOUT_PR = 1`. Tidak dipakai untuk status mutu, saldo, atau reservasi (`INF-003`).

#### rf_adm_retention_policy ★ (BaseEntity, parameter maintenance)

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

`tb_adm_legal_hold` (BaseAuditEntity): `id` PK, `hold_no` UQ, `scope_type` varchar(20), `entity_type` null, `entity_id` null, `reason` nvarchar(500), `placed_by`, `placed_at`, `released_by` null, `released_at` null. Job penghapusan wajib memeriksa tabel ini (`RET-003`).

#### rf_doc_type ★ (BaseEntity, parameter maintenance)

| Kolom | Tipe | Catatan |
|---|---|---|
| `doc_type_code` | varchar(20) | PK: `PR`, `PO`, `GRN`, `SPK`, `SO`, `DO`, `INV`, `PAY`, `EXP`, dan seterusnya |
| `doc_type_name` | nvarchar(100) | |
| `prefix` | varchar(10) | |
| `number_format` | varchar(60) | mis. `{prefix}/{yyyy}/{seq:00000}` |
| `reset_period` | varchar(10) | `NONE`, `YEAR`, `MONTH` |
| `allow_gap` | bit | Penomoran boleh bercelah: **0 untuk `INV`, `DO`, `SPK`, `GRN`**, 1 untuk jenis lain (`ADM-002`) |
| `requires_snapshot` | bit | |
| `default_template_code` | varchar(50) null | |
| `default_language` | varchar(5) | `id` |

#### tb_doc_sequence ★ (tanpa kelas dasar)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `doc_type_code` | varchar(20) | FK |
| `period_key` | varchar(8) | `2026`, `202611`, atau `ALL` |
| `last_number` | bigint | |
| `row_version` | rowversion | |

UQ `(doc_type_code, period_key)`. Alokasi: `UPDATE ... SET last_number = last_number + 1 OUTPUT inserted.last_number`. Bila `allow_gap = 0`, nomor dialokasikan **di dalam transaksi yang sama** dengan penyisipan dokumen (rollback ikut mengembalikan nomor). Tabel `proc_seq` bawaan tidak dipakai untuk nomor dokumen karena tidak memiliki kunci unik per jenis dan periode.

`rf_doc_template`: `template_key` varchar(80) PK (`<kode>:<versi>`), `template_code`, `version` int, `doc_type_code` FK, `language` varchar(5), `content_checksum` char(64), `effective_from` date, `is_active`. Isi template (HTML dan CSS cetak) tersimpan di repositori dan dikirim bersama aplikasi; tabel mencatat versi dan checksum agar dokumen dapat merujuknya (`DOC-003`).

#### tb_doc_document ★ (immutable setelah terbit; tanpa kelas dasar)

Registri dokumen terbit.

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `doc_type_code` | varchar(20) | FK |
| `doc_no` | varchar(50) | |
| `revision_no` | int | 0 untuk terbitan pertama |
| `source_entity_type`, `source_entity_id` | varchar(50), bigint | Entitas sumber |
| `status` | varchar(15) | `ISSUED`, `SUPERSEDED`, `VOID` |
| `template_key` | varchar(80) | FK `rf_doc_template` |
| `language` | varchar(5) | Tercatat di snapshot (`I18N-004`) |
| `issued_at`, `issued_by` | datetime2(3), varchar(100) | |
| `file_id` | bigint null | FK `tb_doc_file` (PDF terbit) |
| `supersedes_document_id` | bigint null | FK diri sendiri (revisi) |
| `document_hash` | char(64) | |

UQ `(doc_type_code, doc_no, revision_no)`; indeks `(source_entity_type, source_entity_id)`. Koreksi berarti baris baru dengan `revision_no` lebih tinggi; baris lama menjadi `SUPERSEDED` (satu-satunya kolom yang boleh berubah, lewat prosedur khusus).

`tb_doc_snapshot` (immutable): `id` PK, `document_id` UQ FK, `schema_version` int, `snapshot_json` nvarchar(max) dengan `CHECK (ISJSON(snapshot_json)=1)`, `snapshot_hash` char(64), `created_at`. Isi: nama dan alamat customer, harga, versi formula, nomor lot, densitas, bahasa (`DOC-001`).

`tb_doc_print_log` (immutable): `id` PK, `document_id` FK, `action` varchar(15) (`PRINT`, `REPRINT`, `DOWNLOAD`), `reason_code` null, `user_id`, `at`, `ip_address`.

#### tb_doc_file ★ (BaseAuditEntity)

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

#### tb_doc_label ★ (BaseAuditEntity)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `label_code` | varchar(40) | UQ; **satu-satunya isi QR** (`LBL-001`) |
| `label_type` | varchar(20) | `RAW_CONTAINER`, `WEIGHED_CONTAINER`, `WIP_DRUM`, `CARTON`, `PALLET`, `LOCATION` |
| `entity_type`, `entity_id` | varchar(50), bigint | Wadah, karton, palet, atau lokasi |
| `status` | varchar(10) | `ACTIVE`, `VOID`, `REPLACED` |
| `printed_count` | int | (P) dari `tb_doc_label_print_log` |
| `voided_at`, `voided_reason` | datetime2(3), nvarchar(200) null | Label rusak dinonaktifkan, tidak dihapus (`LBL-002`) |

UQ terfilter `(entity_type, entity_id, label_type) WHERE status = 'ACTIVE'`: satu label aktif per objek. `tb_doc_label_print_log` (immutable): `id`, `label_id` FK, `action` (`PRINT`, `REPRINT`), `reason_code`, `printer_code` null, `copies` int, `printed_by`, `printed_at`. `rf_doc_label_template` (BaseEntity): `label_template_code` PK, `label_type`, `width_mm`, `height_mm` decimal(9,2), `printer_profile`, `template_path`.

#### Ekspor Excel dan CSV berpipa (pengganti integrasi akuntansi)

`rf_doc_export_template` ★ (BaseEntity): `export_code` PK, `export_name`, `entity_type` varchar(30) (`SALES_INVOICE`, `SUPPLIER_BILL`, `AR_RECEIPT`, `AP_PAYMENT`, `STOCK_BALANCE`, ...), `file_format` varchar(10) (`XLSX`, `CSV_PIPE`), `delimiter` char(1) default `\|`, `include_header` bit, `encoding` varchar(20) default `UTF-8`, `decimal_separator` char(1), `date_format` varchar(20), `column_spec` nvarchar(max) JSON (urutan kolom, sumber field, judul, format). Mengubah kolom ekspor tidak membutuhkan perubahan kode.

#### tb_doc_export ★ (BaseAuditEntity)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `export_no` | varchar(50) | UQ; jenis dokumen `EXP` |
| `export_code` | varchar(50) | FK `rf_doc_export_template` |
| `period_from`, `period_to` | date | |
| `filter_json` | nvarchar(max) null | |
| `row_count` | int | Total kontrol |
| `control_total` | decimal(18,2) null | Jumlah nilai untuk verifikasi manual |
| `file_id` | bigint | FK `tb_doc_file` |
| `sha256` | char(64) | |
| `status` | varchar(15) | `GENERATED`, `FINAL`, `CANCELLED` |
| `exported_by`, `exported_at` | varchar(100), datetime2(3) | |
| `supersedes_export_id` | bigint null | Ekspor ulang menggantikan yang lama |

`tb_doc_export_item` (tanpa kelas dasar): `id`, `export_id` FK, `entity_type`, `entity_id`, `row_no` int; UQ `(export_id, entity_type, entity_id)`; indeks `(entity_type, entity_id)` untuk menjawab "dokumen ini sudah diekspor belum?". Laporan **status ekspor** dan **total kontrol** per periode menggantikan laporan rekonsiliasi dengan akuntansi (PRD `FR-FIN-043`).

### 4.2 Master data

Master sederhana (`rf_*`) dikelola lewat **parameter maintenance**: tidak ada halaman CRUD, masing-masing mendaftarkan kartu di `ParameterSeeder.Cards` dan `AllowedTables`. Kolom di bawah tidak mengulang kolom `BaseEntity`.

#### rf_prc_item ★

| Kolom | Tipe | Catatan |
|---|---|---|
| `item_code` | varchar(50) | PK |
| `item_name` | nvarchar(200) | |
| `item_type_code` | varchar(20) | FK `enum_item_type`: `RAW`, `PACK_PRIMARY`, `PACK_SECONDARY`, `PACK_TERTIARY`, `LABEL`, `BULK`, `FG`, `CONSUMABLE` |
| `physical_form_code` | varchar(15) | FK `enum_physical_form`: `LIQUID`, `SEMI_SOLID`, `SOLID`, `NA` (TQ-01) |
| `base_uom_code` | varchar(10) | FK `rf_prc_uom`; satu satuan dasar (`UNT-002`) |
| `uses_density` | bit | Benar bila item dihitung massa-volume; wajib `default_density` bila benar |
| `default_density` | decimal(18,6) null | Nilai default; densitas aktual per lot/batch |
| `shelf_life_months`, `retest_months` | int null | |
| `storage_condition_code` | varchar(20) null | FK `rf_prc_storage_condition` |
| `is_qc_required` | bit | Wajib QC sebelum Lolos (`FR-PRC-001`) |
| `is_container_tracked` | bit | Tiap wadah berlabel QR |
| `requires_retain_sample` | bit | Sampel pertinggal opsional per item sampai kategori regulasi dikonfirmasi (`QLT-007`) |
| `min_stock_qty` | decimal(18,4) null | |
| `default_owner_type_code` | varchar(10) | FK `enum_owner_type` |
| `is_confidential` | bit | Membatasi akses (`SEC-004`) |
| `gtin` | varchar(30) null | |

Indeks `(item_type_code, is_active)`. Konversi massa-volume **tidak** disimpan di sini; selalu memakai densitas batch (`UNT-003`).

`rf_prc_item_fg`: `item_code` PK dan FK `rf_prc_item`, `brand_code` FK `rf_sls_brand`, `pack_size` decimal(18,4), `pack_size_uom_code` FK, `pack_variant` nvarchar(100), `units_per_carton` int, `cartons_per_pallet` int. Alasan dipisah: produk jadi adalah item yang juga membawa atribut penjualan dan kemasan, sehingga ledger dan BOM tetap memakai satu tabel item.

#### rf_sls_customer ★ (BaseEntity, halaman khusus: TQ-02)

| Kolom | Tipe | Catatan |
|---|---|---|
| `customer_code` | varchar(50) | PK |
| `customer_name` | nvarchar(200) | |
| `relation_type` | varchar(10) | `PRODUCT`, `TOLL`, `BOTH` (PRD `FR-SLS-001`) |
| `payment_term_code` | varchar(20) null | FK `rf_fin_payment_term` |
| `tax_id` | varchar(30) null | Hanya dicatat; faktur pajak di luar Kulla |
| `credit_limit` | decimal(18,2) null | **Peringatan** (bukan blokir) pada SO dan DO bila piutang melewati batas atau jatuh tempo (`FIN-004`) |
| `over_delivery_tolerance_pct` | decimal(9,4) | Default 0; toleransi kelebihan kirim (TQ-08, `DLV-007`) |
| `requires_fg_coa` | bit | Sertifikat analisis produk jadi opsional per customer |
| `contact_name`, `phone`, `email` | nvarchar | |

`rf_sls_customer_address`: `address_code` PK, `customer_code` FK, `address_type` (`BILL`, `SHIP`), `address_name`, `address_line` nvarchar(500), `city`, `postal_code`, `is_default`. Staging: `temp_customer_pending` mengikuti pola `temp_user_app_pending`.

#### rf_prc_location ★

| Kolom | Tipe | Catatan |
|---|---|---|
| `location_code` | varchar(50) | PK |
| `warehouse_code` | varchar(20) | FK `rf_prc_warehouse` |
| `parent_location_code` | varchar(50) null | FK diri sendiri (gudang, zona, rak, bin) |
| `location_name` | nvarchar(100) | |
| `location_type_code` | varchar(15) | FK `enum_location_type`: `RAW`, `PACK`, `WIP`, `FG`, `QUARANTINE`, `REJECT`, `STAGING`, `PRODUCTION` |
| `storage_condition_code` | varchar(20) null | |
| `is_pickable` | bit | |
| `capacity_qty` | decimal(18,4) null | |

Gudang bahan, kemasan, WIP, barang jadi, karantina, dan reject adalah **lokasi**, bukan modul (PRD 4.5). Status mutu adalah atribut saldo, bukan lokasi.

#### rf_mfg_wip_compatibility ★

Sumber aturan `WIP-003`.

| Kolom | Tipe | Catatan |
|---|---|---|
| `compat_code` | varchar(150) | PK: `<bulk>:<target_type>:<target_code>:<valid_from>` |
| `bulk_item_code` | varchar(50) | FK `rf_prc_item` (item `BULK`) |
| `target_type` | varchar(10) | `BRAND` atau `ITEM` |
| `target_code` | varchar(50) | Kode merek atau item produk jadi |
| `valid_from`, `valid_to` | date, date null | |

Query service `IsCompatible(bulk, fgItem)` memeriksa aturan `ITEM` langsung dan aturan `BRAND` lewat `rf_prc_item_fg.brand_code`.

#### Master lain (kolom ringkas)

| Tabel | Kolom (selain `BaseEntity`) |
|---|---|
| `rf_prc_uom` | `uom_code` PK, `uom_name`, `uom_type` (`MASS`, `VOLUME`, `COUNT`), `to_canonical_factor` decimal(18,8) (ke kg atau L) |
| `rf_prc_uom_conversion` | `conversion_code` PK, `item_code` null (null = umum), `from_uom_code`, `to_uom_code`, `factor` decimal(18,8) |
| `rf_prc_storage_condition` | `storage_condition_code` PK, `name`, `temp_min`, `temp_max` decimal(9,2) null, `humidity_max_pct` decimal(9,4) null |
| `rf_sls_brand` | `brand_code` PK, `brand_name`, `owner_type_code`, `owner_customer_code` null |
| `rf_sls_price_list` | `price_code` PK (`<customer\|*>:<item>:<valid_from>`), `customer_code` null (null = umum), `item_code` FK, `unit_price` decimal(18,4), `valid_from` date, `valid_to` date null. **IDR saja**; diskon tidak dalam lingkup awal |
| `rf_prc_supplier` | `supplier_code` PK, `supplier_name`, `address`, `contact`, `payment_term_code`, `tax_id`, `qualification_status` (`APPROVED`, `CONDITIONAL`, `BLOCKED`, `NOT_ASSESSED`; diputuskan: status sederhana, PO ke `BLOCKED` ditolak dan `CONDITIONAL` memberi peringatan) |
| `rf_fin_payment_term` | `payment_term_code` PK, `name`, `due_days` int |
| `rf_fin_currency` | `currency_code` PK, `name`, `is_base` (**IDR saja**, diputuskan; kolom mata uang tetap ada untuk perluasan) |
| `rf_fin_tax_code` | `tax_code` PK, `name`, `rate_pct` decimal(9,4) (PPN **dicatat** per baris dengan kode dan tarif; faktur pajak di luar Kulla) |
| `rf_prc_plant`, `rf_prc_warehouse` | `plant_code` PK, `name`; `warehouse_code` PK, `plant_code` FK, `name` |
| `rf_mfg_equipment` | `equipment_code` PK, `plant_code`, `equipment_type` (`MIXER`, `TANK`, `FILLING_LINE`, `PACKING_LINE`, `SCALE`, `PRINTER`), `name`, `capacity_qty`, `capacity_uom_code`, `calibration_due` date null |
| `rf_prc_receiving_check` | `check_code` PK, `check_name`, `applies_item_type` null |
| `rf_mfg_line_clearance_check` | `check_code` PK, `check_name`, `stage` (`MIXING`, `FILLING`, `PACKING`) |
| `rf_qms_test_parameter` | `parameter_code` PK, `name`, `data_type` (`NUMERIC`, `TEXT`, `BOOLEAN`), `uom_code` null, `decimals` int |
| `rf_qms_test_method` | `method_code` PK, `method_name`, `reference_doc` |
| `rf_qms_sampling_plan` | `plan_code` PK, `stage`, `item_type_code` null, `item_code` null, `sample_basis` (`PER_LOT`, `PERCENT_CONTAINERS`, `FIXED`), `sample_qty` decimal(18,4), `sample_uom_code`, `containers_pct` decimal(9,4) null |
| `rf_qms_batch_review_check` | `check_code` PK, `check_name`, `source` (`AUTO`, `MANUAL`), `rule_code` null |
| `rf_qms_deviation_class` | `class_code` PK, `class_name`, `severity_rank` int, `requires_qa_approval` bit, `requires_capa` bit (tiga tingkat: minor, major, kritis, mengikuti SOP yang ada) |
| `rf_qms_complaint_category` | `category_code` PK, `name` |
| `rf_fin_bank_account` | `bank_code` PK, `name`, `account_no`, `account_type` (`BANK`, `CASH`), `currency_code` |

### 4.3 Procurement, gudang, dan stok (PRC)

#### Dokumen pengadaan

`tb_prc_purchase_request` (BaseEntity): `id` PK, `pr_no` UQ, `request_date` date, `source_type` (`MANUAL`, `SPK`, `MIN_STOCK`), `source_ref_id` null, `needed_date` date null, `status_code`, `notes`, `row_version`. `tb_prc_purchase_request_line`: `id`, `pr_id` FK, `line_no`, `item_code` FK, `qty` decimal(18,4), `uom_code`, `needed_date`, `qty_ordered` (P); UQ `(pr_id, line_no)`.

#### tb_prc_purchase_order ★ (BaseEntity)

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

`tb_prc_purchase_order_line` ★: `id`, `po_id` FK, `line_no`, `item_code` FK, `qty` decimal(18,4), `uom_code`, `unit_price` decimal(18,4), `amount` decimal(18,2), `tolerance_over_pct` decimal(9,4), `tolerance_under_pct` decimal(9,4), `qty_received` (P) decimal(18,4), `status_code`; UQ `(po_id, line_no)`; `CHECK (qty_received >= 0)`. Batas penerimaan (`FR-PRC-021`) diperiksa service terhadap `qty × (1 + tolerance_over_pct)`.

`tb_prc_po_line_pr_line`: `id`, `po_line_id` FK, `pr_line_id` FK, `qty_allocated` decimal(18,4); UQ `(po_line_id, pr_line_id)`. Menyatakan hubungan banyak-ke-banyak antara PR dan PO (`FR-PRC-012`).

#### tb_prc_goods_receipt ★ dan tb_prc_goods_receipt_line ★

| Kolom `tb_prc_goods_receipt` | Tipe | Catatan |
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

| Kolom `tb_prc_goods_receipt_line` | Tipe | Catatan |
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
| `lot_id` | bigint null | FK `tb_prc_lot`, diisi saat posting |
| `coa_file_id` | bigint null | FK `tb_doc_file` |

`tb_prc_goods_receipt_inspection`: `id`, `gr_line_id` FK, `check_code` FK `rf_prc_receiving_check`, `result` (`OK`, `NOK`, `NA`), `note`, `checked_by`, `checked_at`. Semua penerimaan otomatis masuk status mutu `QUARANTINE` (`FR-PRC-024`).

#### tb_prc_lot ★ (BaseAuditEntity)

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

#### tb_prc_container ★ (BaseAuditEntity)

Wadah atau drum fisik berlabel QR. Satu wadah milik **tepat satu** lot (bahan, kemasan) **atau** satu batch (bulk/WIP, produk jadi).

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `container_no` | varchar(50) | UQ |
| `container_type_code` | varchar(15) | FK `enum_container_type`: `DRUM`, `IBC`, `BAG`, `PAIL`, `TOTE`, `CARBOY` |
| `item_code` | varchar(50) | FK |
| `lot_id` | bigint null | FK `tb_prc_lot` |
| `batch_id` | bigint null | FK `tb_mfg_batch` |
| `owner_type_code`, `owner_customer_code` | varchar | |
| `nominal_qty` | decimal(18,4) | Kapasitas atau isi awal |
| `uom_code` | varchar(10) | Satuan dasar |
| `current_location_code` | varchar(50) | (P) dari ledger |
| `current_quality_status_code` | varchar(15) | (P) |
| `status_code` | varchar(15) | `ACTIVE`, `EMPTY`, `DISPOSED`, `VOID` |
| `origin_type` | varchar(20) | `GR_LINE`, `MIXING`, `FILLING_RETURN`, `SPLIT`, `MERGE` |
| `parent_container_id` | bigint null | FK diri sendiri (pecahan atau gabungan) |

`CHECK ((lot_id IS NULL) <> (batch_id IS NULL))`. Indeks `(lot_id)`, `(batch_id)`, `(item_code, status_code)`.

#### tb_prc_stock_ledger ★ (immutable)

Buku besar stok: **satu-satunya sumber** semua saldo (`STK-001`).

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `txn_id` | uniqueidentifier | Mengelompokkan baris satu transaksi bisnis |
| `txn_type_code` | varchar(25) | FK `enum_ledger_txn_type` (bagian 9) |
| `txn_at` | datetime2(3) | UTC server |
| `posting_date` | date | Tanggal bisnis |
| `balance_key` | varchar(300) | Kunci saldo (lihat `tb_prc_stock_balance`) |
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
| `reason_code` | varchar(50) null | FK `rf_adm_reason_code` |
| `posted_by` | varchar(100) | |
| `idempotency_key` | varchar(100) null | |

Indeks: `(balance_key, id)`, `(ref_doc_type, ref_doc_id)`, `(lot_id)`, `(batch_id)`, `(container_id)`, `(item_code, txn_at)`. UQ terfilter `(idempotency_key, ref_line_id)` bila `idempotency_key IS NOT NULL`. Trigger `INSTEAD OF UPDATE, DELETE` menolak perubahan (2.7). Untuk volume besar, partisi per tahun posting dapat dipertimbangkan (TQ-06).

#### tb_prc_stock_balance ★ (tanpa kelas dasar)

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

#### tb_prc_stock_reservation ★ (BaseAuditEntity)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `ref_type` | varchar(30) | `PRODUCTION_ORDER`, `DELIVERY_ORDER`, `MANUAL` |
| `ref_id`, `ref_line_id` | bigint, bigint null | |
| `balance_id` | bigint | FK `tb_prc_stock_balance` |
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
| `tb_prc_stock_transfer` | `id`, `transfer_no` UQ, `from_location_code`, `to_location_code`, `status_code`, `posted_at`, `row_version` |
| `tb_prc_stock_transfer_line` | `id`, `transfer_id`, `line_no`, `container_id`, `qty` decimal(18,4) |
| `tb_prc_stock_adjustment` | `id`, `adjustment_no` UQ, `reason_code` FK, `status_code`, `posted_at`; persetujuan kedua lewat `tb_adm_document_approval` (`FR-PRC-052`) |
| `tb_prc_stock_adjustment_line` | `id`, `adjustment_id`, `balance_id`, `qty_delta` decimal(18,4), `ledger_id` null |
| `tb_prc_stock_count` | `id`, `count_no` UQ, `count_type` (`FULL`, `CYCLE`, `OPENING`), `location_scope`, `status_code`, `counted_at` |
| `tb_prc_stock_count_line` | `id`, `count_id`, `balance_id`, `system_qty`, `counted_qty`, `variance_qty` decimal(18,4), `adjustment_line_id` null |
| `tb_prc_disposal` / `tb_prc_disposal_line` | `disposal_no` UQ, `reason_code`, `status_code`, persetujuan; baris: `container_id`, `qty`, `ledger_id` |
| `tb_prc_supplier_return` / `tb_prc_supplier_return_line` | `return_no` UQ, `supplier_code`, `gr_id` null, `status_code`; baris: `container_id`, `qty`, `reason_code`, `ledger_id` |

#### Saldo awal (keputusan Q-21)

Saldo awal masuk sebagai hasil **opname penuh**: `tb_prc_stock_count` bertipe `OPENING` menghasilkan baris ledger `OPENING_BALANCE` per lot, wadah, lokasi, status mutu, dan pemilik melalui `StockPostingService`; **tidak ada input langsung ke saldo** (`STK-009`). Lot dan wadah yang belum ada dibuat saat opname beserta label QR baru. Bahan yang status mutunya belum diketahui masuk `QUARANTINE`.

### 4.4 Produksi (MFG)

#### Formula dan BOM berversi

`tb_mfg_formula` (BaseEntity): `id` PK, `formula_code` UQ, `formula_name`, `bulk_item_code` FK `rf_prc_item` (item `BULK`), `owner_type_code`, `owner_customer_code` null, `is_confidential` bit. Menyimpan identitas formula; isi resep ada di versi.

#### tb_mfg_formula_version ★ (BaseAuditEntity)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `formula_id` | bigint | FK `tb_mfg_formula` |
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

UQ terfilter `(formula_id) WHERE status_code = 'ACTIVE'`: satu versi aktif per formula. Persetujuan memakai `tb_adm_document_approval` (penyusun ≠ penyetuju, QA menyetujui). **Trigger pada anak** (`tb_mfg_formula_ingredient`, `tb_mfg_formula_process_step`, `tb_mfg_formula_version_spec`) menolak `INSERT/UPDATE/DELETE` bila induknya berstatus selain `DRAFT` (`QLT-006`, `FR-MFG-004`).

`tb_mfg_formula_ingredient` ★: `id`, `formula_version_id` FK, `line_no`, `item_code` FK, `qty_per_std_batch` decimal(18,4), `uom_code`, `tol_minus_pct` decimal(9,4), `tol_plus_pct` decimal(9,4), `is_critical` bit (memicu verifikasi kedua), `add_step_no` int null, `phase_code` varchar(10) null; UQ `(formula_version_id, line_no)`.

`tb_mfg_formula_process_step`: `id`, `formula_version_id`, `step_no`, `step_type` (`ADD`, `MIX`, `HEAT`, `COOL`, `HOLD`, `SAMPLE`, `TRANSFER`), `instruction` nvarchar(1000), `equipment_type`, `temp_min`, `temp_target`, `temp_max` decimal(9,2) null, `speed_min`, `speed_max` decimal(9,2) null, `duration_min` decimal(9,2) null, `requires_ipc` bit; UQ `(formula_version_id, step_no)`. Untuk produk **solid** langkah yang sama dipakai sebagai proses blending; tidak ada perubahan skema.

`tb_mfg_formula_version_spec`: `id`, `formula_version_id`, `spec_version_id` FK `tb_qms_specification_version`, `stage_code` (`IPC_MIXING`, `WIP_QC`).

#### tb_mfg_bom_version ★ (BaseAuditEntity)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `fg_item_code` | varchar(50) | FK `rf_prc_item` (`FG`) |
| `version_no` | int | UQ bersama `fg_item_code` |
| `status_code` | varchar(15) | Sama dengan versi formula |
| `bulk_item_code` | varchar(50) | FK; bulk yang dipakai (kompatibilitas diperiksa di `rf_mfg_wip_compatibility`) |
| `fill_qty_per_unit` | decimal(18,4) | |
| `fill_uom_code` | varchar(10) | |
| `units_per_carton`, `cartons_per_pallet` | int | |
| `effective_from` | date null | |

`tb_mfg_bom_component`: `id`, `bom_version_id` FK, `line_no`, `component_item_code` FK, `component_role` (`PRIMARY_PACK`, `SECONDARY_PACK`, `TERTIARY_PACK`, `LABEL`), `qty_per_basis` decimal(18,4), `basis` (`UNIT`, `CARTON`, `PALLET`), `uom_code`; UQ `(bom_version_id, line_no)`.

#### SPK

#### tb_mfg_production_order ★ (BaseEntity)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `spk_no` | varchar(50) | UQ |
| `spk_type` | varchar(10) | `BULK`, `FILL_PACK`, `REWORK` |
| `plant_code` | varchar(20) | FK `rf_prc_plant` |
| `item_code` | varchar(50) | Bulk untuk `BULK`; produk jadi untuk `FILL_PACK` |
| `formula_version_id` | bigint null | FK; **mengunci versi** (`FR-MFG-012`) |
| `bom_version_id` | bigint null | FK |
| `planned_qty` | decimal(18,4) | |
| `planned_uom_code` | varchar(10) | |
| `order_category_code` | varchar(10) | `OWN` atau `TOLL` |
| `owner_customer_code` | varchar(50) null | FK; wajib bila `TOLL` |
| `sales_order_line_id` | bigint null | FK `tb_sls_order_line` |
| `batch_id` | bigint null | FK `tb_mfg_batch`; diisi saat nomor batch dialokasikan |
| `planned_start_date`, `planned_end_date` | date null | |
| `main_equipment_code` | varchar(50) null | FK |
| `status_code` | varchar(20) | `DRAFT`, `APPROVED`, `MATERIAL_RESERVED`, `RELEASED`, `IN_PROGRESS`, `COMPLETED`, `CLOSED`, `CANCELLED` |
| `started_at`, `finished_at` | datetime2(3) null | **Otomatis** dari server (`FR-MFG-021`) |
| `closed_by`, `closed_at` | varchar, datetime2(3) null | |
| `parent_order_id` | bigint null | FK diri sendiri (rework) |
| `rework_of_batch_id` | bigint null | FK `tb_mfg_batch` |
| `row_version` | rowversion | |

Indeks `(status_code, planned_start_date)`, `(sales_order_line_id)`. **Start** = tindakan sah pertama setelah line clearance terverifikasi; **Finish** = konfirmasi hasil aktual (`MFG-001`); keduanya diisi server. `CHECK (order_category_code <> 'TOLL' OR owner_customer_code IS NOT NULL)`.

`tb_mfg_production_order_material`: `id`, `order_id` FK, `line_no`, `item_code` FK, `planned_qty` decimal(18,4), `uom_code`, `tol_minus_pct`, `tol_plus_pct`, `is_critical` bit, `qty_consumed` decimal(18,4) (P); UQ `(order_id, line_no)`. Disalin dari formula yang diskalakan saat SPK disetujui.

`tb_mfg_line_clearance`: `id`, `order_id` FK, `stage_code`, `status_code` (`OPEN`, `DONE`, `VERIFIED`, `REJECTED`), `done_by`, `done_at`, `verified_by` null, `verified_at` null; `CHECK (verified_by IS NULL OR verified_by <> done_by)` (`SEC-003`). `tb_mfg_line_clearance_item`: `id`, `clearance_id` FK, `check_code` FK, `result` (`OK`, `NOK`, `NA`), `note`. `tb_mfg_equipment_cleaning_status` (Should, **[TERBUKA]**): `equipment_code` PK, `status_code` (`CLEAN`, `DIRTY`), `cleaned_at`, `valid_until` null, `last_batch_id` null, `cleaned_by`, `verified_by` null.

#### Batch dan ketertelusuran produksi

#### tb_mfg_batch ★ (BaseAuditEntity)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `batch_no` | varchar(50) | UQ; batch produk jadi bernomor sendiri, **diturunkan dari nomor bulk** (`MFG-003`) |
| `batch_type` | varchar(10) | `BULK` atau `FG` |
| `primary_bulk_batch_id` | bigint null | FK diri sendiri; bulk utama untuk batch `FG` |
| `fill_seq` | int null | Urutan filling dari bulk utama |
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

Indeks `(item_code, batch_type)`, `(production_order_id)`. `batch_no` produk jadi = nomor bulk utama + akhiran urutan filling, unik. Bila satu batch produk jadi memakai lebih dari satu batch bulk, hubungannya tercatat di `tb_mfg_batch_consumption`.

#### tb_mfg_batch_consumption ★ (immutable)

Tabel **tepi ketertelusuran utama**: apa yang dipakai oleh batch mana. Mencakup bahan (penimbangan), WIP (filling), kemasan primer, sekunder, tersier, dan label.

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `batch_id` | bigint | Batch **pemakai** (bulk atau produk jadi); FK `tb_mfg_batch` |
| `consumption_type` | varchar(15) | `MATERIAL`, `WIP`, `PRIMARY_PACK`, `SECONDARY_PACK`, `TERTIARY_PACK`, `LABEL`, `WIP_RETURN` |
| `item_code` | varchar(50) | |
| `source_lot_id` | bigint null | Sumber berupa lot (bahan, kemasan) |
| `source_batch_id` | bigint null | Sumber berupa batch (WIP) |
| `source_container_id` | bigint null | Wadah asal |
| `qty` | decimal(18,4) | Positif; `WIP_RETURN` dihitung sebagai pengurang |
| `uom_code` | varchar(10) | |
| `ledger_id` | bigint | FK `tb_prc_stock_ledger` |
| `production_order_id` | bigint | FK |
| `step_ref_type`, `step_ref_id` | varchar(20), bigint | `WEIGHING`, `FILLING`, `PACKING` |
| `consumed_at`, `consumed_by` | datetime2(3), varchar(100) | |

`CHECK ((source_lot_id IS NOT NULL) <> (source_batch_id IS NOT NULL))`. Indeks `(batch_id)`, `(source_lot_id)`, `(source_batch_id)`, `(source_container_id)`; semuanya mendukung penelusuran maju dan mundur (bagian 5). Kegagalan menulis baris ini membatalkan transaksi konsumsi.

`tb_mfg_batch_relation` ★ (immutable): `id`, `parent_batch_id` FK, `child_batch_id` FK, `relation_type` (`MERGE`, `REWORK`, `SPLIT`), `qty` decimal(18,4), `uom_code`, `via_doc_type`, `via_doc_id`, `created_at`, `created_by`; UQ `(parent_batch_id, child_batch_id, relation_type, via_doc_id)`. Menjaga relasi induk-anak saat penggabungan atau rework (`WIP-005`, `TRC-003`).

#### Eksekusi: timbang, mixing, hasil

#### tb_mfg_weighing_record ★ (BaseAuditEntity)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `order_id` | bigint | FK |
| `order_material_id` | bigint | FK `tb_mfg_production_order_material` |
| `seq_no` | int | Urutan timbang untuk satu bahan |
| `source_container_id` | bigint | FK; hanya wadah berstatus `PASSED` (`QLT-002`) |
| `lot_id` | bigint | FK; turunan wadah |
| `target_qty`, `limit_min_qty`, `limit_max_qty` | decimal(18,4) | **Snapshot** target dan toleransi saat timbang |
| `tare_qty`, `gross_qty`, `net_qty` | decimal(18,4) | |
| `uom_code` | varchar(10) | |
| `entry_method` | varchar(10) | `MANUAL` (default) atau `SCALE` (fase lanjut) |
| `manual_reason_code` | varchar(50) null | Opsional |
| `scale_equipment_code` | varchar(50) null | |
| `is_out_of_tolerance` | bit | |
| `deviation_id` | bigint null | FK `tb_qms_deviation` bila dilanjutkan |
| `verify_required` | bit | Dari `is_critical` |
| `weighed_by`, `weighed_at` | varchar(100), datetime2(3) | |
| `verified_by`, `verified_at` | varchar(100), datetime2(3) null | |
| `dispensed_container_id` | bigint null | Wadah hasil timbang berlabel |
| `ledger_id` | bigint null | Konsumsi tercatat |
| `status_code` | varchar(10) | `WEIGHED`, `VERIFIED`, `VOID` |

`CHECK (verified_by IS NULL OR verified_by <> weighed_by)`. Input **manual adalah jalur normal** (diputuskan, `MFG-002`): `manual_reason_code` opsional, dan bahan kritis wajib diverifikasi orang kedua (`verify_required = 1`). Indeks `(order_id)`, `(source_container_id)`. Idempotency lewat `tb_adm_idempotency_key`.

`tb_mfg_process_step_record`: `id`, `order_id` FK, `stage_code` (`MIXING`, `FILLING`, `PACKING`), `formula_step_id` null, `step_no`, `equipment_code` null, `started_at`, `completed_at` null, `status_code`, `performed_by`, `verified_by` null. `tb_mfg_process_parameter_record`: `id`, `step_record_id` FK, `parameter_code`, `target_value`, `limit_min`, `limit_max` decimal(18,4) null (snapshot), `actual_value` decimal(18,4), `uom_code`, `within_limits` bit, `recorded_by`, `recorded_at`, `deviation_id` null.

#### tb_mfg_production_output ★ (BaseAuditEntity)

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

Konfirmasi membuat batch bulk berstatus `QUARANTINE`, drum (`tb_prc_container` + label `WIP_DRUM`), dan baris ledger `PRODUCE_BULK` dalam satu transaksi (`FR-MFG-044`).

#### WIP: penggabungan, filling, packing, rekonsiliasi

`tb_mfg_wip_merge` ★ (BaseEntity): `id`, `merge_no` UQ, `target_batch_id` FK, `target_container_id` FK, `reason_code`, `status_code`; persetujuan QA lewat `tb_adm_document_approval` (diputuskan: produk sama, status `PASSED`, persetujuan QA; `WIP-008`). `tb_mfg_wip_merge_source`: `id`, `merge_id` FK, `source_container_id` FK, `qty` decimal(18,4), `ledger_id`. Penggabungan menulis `tb_mfg_batch_relation` bertipe `MERGE`.

`tb_mfg_filling_record`: `id`, `order_id` FK, `fg_batch_id` FK, `equipment_code`, `started_at`, `ended_at` null, `filled_units` bigint, `reject_units` bigint, `sample_units` bigint, `wip_issued_qty` decimal(18,4) (P), `wip_returned_qty` decimal(18,4) (P), `status_code`.

`tb_mfg_packaging_reconciliation`: `id`, `order_id` FK, `item_code`, `lot_id` null, `issued_qty`, `used_qty`, `reject_qty`, `returned_qty`, `destroyed_qty` decimal(18,4), `variance_qty` computed (`issued - used - reject - returned - destroyed`), `threshold_qty` decimal(18,4), `within_limits` bit, `reconciled_by`, `reconciled_at`. `tb_mfg_label_verification`: `id`, `order_id`, `label_item_code`, `lot_id`, `printed_batch_no`, `printed_expiry_date` date, `printed_product_code`, `result` (`OK`, `NOK`), `verified_by`, `verified_at`.

#### tb_mfg_pallet ★ dan tb_mfg_carton

| Kolom `tb_mfg_pallet` | Tipe | Catatan |
|---|---|---|
| `id` | bigint | PK |
| `pallet_no` | varchar(50) | UQ; label QR `PALLET` |
| `fg_batch_id` | bigint | FK; **satu batch per palet** (diputuskan, TQ-07) |
| `status_code` | varchar(15) | `PACKED`, `ALLOCATED`, `SHIPPED`, `VOID` |
| `current_location_code` | varchar(50) | (P) |
| `carton_count`, `unit_count` | bigint | (P) |

`tb_mfg_carton`: `id`, `carton_no` UQ, `fg_batch_id` FK, `pallet_id` null FK, `units_count` bigint, `status_code`. Stok produk jadi **dihitung per batch dan lokasi** (satuan unit) di `tb_prc_stock_balance`; karton dan palet adalah unit penanganan untuk picking dan pengiriman, bukan kunci saldo.

#### tb_mfg_stage_reconciliation ★ (BaseAuditEntity)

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

`tb_qms_specification` (BaseAuditEntity): `id` PK, `spec_code` UQ, `applies_to` (`ITEM`, `BULK_FORMULA`, `FG`), `item_code` FK, `formula_id` null FK, `status_code`.

#### tb_qms_specification_version ★ dan tb_qms_specification_parameter ★

`tb_qms_specification_version`: `id`, `specification_id` FK, `version_no` (UQ bersama), `status_code` (`DRAFT`, `IN_REVIEW`, `APPROVED`, `ACTIVE`, `INACTIVE`), `effective_from`, `content_hash` char(64) null, `row_version`; UQ terfilter satu versi `ACTIVE` per spesifikasi; persetujuan QA lewat `tb_adm_document_approval`. Anak dikunci trigger setelah bukan `DRAFT`.

| Kolom `tb_qms_specification_parameter` | Tipe | Catatan |
|---|---|---|
| `id`, `spec_version_id`, `line_no` | | UQ `(spec_version_id, line_no)` |
| `stage_code` | varchar(15) | `RECEIVING`, `IPC_MIXING`, `WIP_QC`, `IPC_FILLING`, `IPC_PACKING`, `FG_QC` |
| `parameter_code` | varchar(50) | FK `rf_qms_test_parameter` |
| `method_code` | varchar(50) null | FK `rf_qms_test_method` |
| `limit_type` | varchar(10) | `RANGE`, `MIN`, `MAX`, `EXACT`, `TEXT`, `BOOLEAN` |
| `min_value`, `max_value`, `target_value` | decimal(18,4) null | |
| `text_limit` | nvarchar(200) null | |
| `uom_code` | varchar(10) null | |
| `is_mandatory` | bit | |

#### Sampling, inspeksi, dan hasil uji

`tb_qms_qc_sample` ★ (BaseAuditEntity): `id`, `sample_no` UQ, `stage_code`, `subject_type` (`LOT`, `BATCH`), `lot_id` null, `batch_id` null, `container_id` null, `production_order_id` null, `qty_taken` decimal(18,4), `uom_code`, `ledger_id` null (pengurangan saldo, `FR-PRC-037`), `sample_type` (`QC`, `RETAIN`), `taken_by`, `taken_at`, `status_code`. Sampel pertinggal **opsional per item** (`rf_prc_item.requires_retain_sample`) sampai kategori regulasi spesifik dikonfirmasi.

#### tb_qms_qc_inspection ★ (BaseAuditEntity)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `inspection_no` | varchar(50) | UQ |
| `stage_code` | varchar(15) | |
| `subject_type` | varchar(10) | `LOT` atau `BATCH` |
| `lot_id`, `batch_id` | bigint null | Tepat satu terisi |
| `sample_id` | bigint null | FK `tb_qms_qc_sample` |
| `spec_version_id` | bigint | FK; **mengunci versi spesifikasi** |
| `status_code` | varchar(20) | `OPEN`, `RESULTS_ENTERED`, `QC_APPROVED`, `CANCELLED` |
| `result_summary` | varchar(10) null | `PASS`, `FAIL`, `HOLD` |
| `entered_by`, `entered_at` | varchar(100), datetime2(3) null | Analis |
| `approved_by`, `approved_at` | varchar(100), datetime2(3) null | Supervisor QC |
| `esignature_id` | bigint null | FK |
| `row_version` | rowversion | |

**`CHECK (approved_by IS NULL OR approved_by <> entered_by)`** (`QLT-003`, `SEC-003`). `tb_qms_qc_result` ★: `id`, `inspection_id` FK, `spec_parameter_id` FK, `parameter_code`, `method_code` null, `result_numeric` decimal(18,4) null, `result_text` nvarchar(200) null, `result_bool` bit null, `limit_min`, `limit_max`, `limit_target` decimal(18,4) null (**snapshot**), `is_oos` bit (diisi service), `retest_seq` int default 0, `tested_by`, `tested_at`, `instrument_code` null; UQ `(inspection_id, spec_parameter_id, retest_seq)`.

`tb_qms_oos_investigation`: `id`, `oos_no` UQ, `inspection_id` FK, `result_id` FK, `phase_code` (`PHASE1_LAB`, `PHASE2_FULL`; prosedur mengikuti SOP yang ada), `status_code`, `root_cause` nvarchar(max), `retest_allowed` bit, `conclusion` nvarchar(1000), `qa_approved_by`, `qa_approved_at`, `opened_at`, `closed_at`. Dibuat otomatis oleh `is_oos = 1` (`QLT-004`).

#### tb_qms_quality_decision ★ (immutable)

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

`CHECK (decision_type <> 'QA_RELEASE' OR esignature_id IS NOT NULL)`: Rilis QA wajib bertanda tangan elektronik (`AUD-003`). Indeks `(lot_id)`, `(batch_id)`, `(decided_at)`. Tidak ada cache atas status ini (`QLT-005`): sistem membaca `tb_prc_stock_balance.quality_status_code`.

#### Tinjauan batch dan Rilis QA

`tb_qms_batch_review` ★ (BaseAuditEntity): `id`, `review_no` UQ, `batch_id` FK (UQ untuk satu tinjauan aktif per batch), `status_code` (`OPEN`, `IN_REVIEW`, `DECIDED`), `compiled_at`, `record_document_id` null FK `tb_doc_document` (catatan batch terkompilasi), `record_hash` char(64), `reviewer_user`, `decision` (`RELEASE`, `REJECT`, `HOLD`) null, `decided_at` null, `quality_decision_id` null FK, `open_deviation_count` int (P). Rilis ditolak service bila `open_deviation_count > 0` (`FR-QMS-043`). Pemisahan tugas reviewer terhadap orang yang memproduksi atau menguji batch ditegakkan di service (`SEC-003`). `tb_qms_batch_review_item`: `id`, `review_id` FK, `check_code` FK `rf_qms_batch_review_check`, `result` (`OK`, `NOK`, `NA`), `auto_evaluated` bit, `note`, `checked_by`.

#### Deviasi, CAPA, komplain, recall

#### tb_qms_deviation ★ (BaseEntity)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `deviation_no` | varchar(50) | UQ |
| `source_type` | varchar(20) | `MANUAL`, `WEIGH_TOLERANCE`, `YIELD`, `RECONCILIATION`, `OOS`, `PROCESS_PARAM` |
| `source_ref_type`, `source_ref_id` | varchar(30), bigint null | Pembuatan otomatis (`FR-QMS-041`) |
| `category_code` | varchar(10) | `PLANNED`, `UNPLANNED` |
| `class_code` | varchar(20) null | FK `rf_qms_deviation_class` (tiga tingkat, mengikuti SOP) |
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

Indeks `(batch_id, status_code)` untuk memeriksa deviasi terbuka sebelum rilis. `tb_qms_deviation_impact`: `id`, `deviation_id` FK, `impact_type` (`LOT`, `BATCH`, `CUSTOMER`), `lot_id` null, `batch_id` null, `customer_code` null, `qty` decimal(18,4) null, `assessed_by` (`AUTO` atau pengguna), `assessed_at`; diisi dari penelusuran (`FR-QMS-042`).

CAPA: `tb_qms_capa` (`id`, `capa_no` UQ, `source_type`, `source_id`, `title`, `description`, `status_code`, `owner_user`, `due_date`, `closed_at`); `tb_qms_capa_action` (`id`, `capa_id`, `action_no`, `action_type` `CORRECTIVE`/`PREVENTIVE`, `description`, `owner_user`, `due_date`, `completed_at`, `evidence_file_id`, `status_code`); `tb_qms_capa_effectiveness_check` (`id`, `capa_id`, `check_due_date`, `checked_at`, `checked_by`, `result` `EFFECTIVE`/`INEFFECTIVE`, `note`).

Komplain: `tb_qms_complaint` (`id`, `complaint_no` UQ, `received_date`, `customer_code`, `item_code`, `batch_id` null, `delivery_order_id` null, `category_code`, `severity_rank` int, `description`, `status_code`, `investigation_summary`, `response_text`, `response_sent_at`, `closed_at`). Lampiran lewat `tb_doc_file`.

`tb_qms_quality_link`: `id`, `from_type`, `from_id`, `to_type`, `to_id`, `relation` (`DEVIATION_CAPA`, `COMPLAINT_DEVIATION`, `COMPLAINT_CAPA`, `RECALL_COMPLAINT`); UQ pasangan lengkap.

#### tb_qms_recall ★ dan tb_qms_recall_item

`tb_qms_recall`: `id`, `recall_no` UQ, `mode` (`SIMULATION`, `ACTUAL`), `trigger_type`, `trigger_ref_type`, `trigger_ref_id`, `root_lot_id` null, `root_batch_id` null, `status_code`, `requested_by`, `requested_at`, `report_file_id` null, `result_hash` char(64). `tb_qms_recall_item`: `id`, `recall_id` FK, `direction` (`FORWARD`, `BACKWARD`), `batch_id`, `delivery_order_id` null, `delivery_order_line_id` null, `customer_code` null, `qty_shipped` decimal(18,4), `qty_on_hand` decimal(18,4), `tree_depth` int. Hasil telusur **disimpan sebagai potret** supaya laporan recall dapat dicetak ulang identik (`TRC-004`).

### 4.6 Sales dan Delivery (SLS, DLV)

#### tb_sls_order ★ dan tb_sls_order_line ★

| Kolom `tb_sls_order` | Tipe | Catatan |
|---|---|---|
| `id` | bigint | PK (BaseEntity) |
| `so_no` | varchar(50) | UQ |
| `revision_no` | int | Revisi setelah disetujui menjadi versi baru dengan snapshot (`FR-SLS-015`) |
| `customer_code` | varchar(50) | FK `rf_sls_customer` |
| `order_category_code` | varchar(10) | `OWN` atau `TOLL` (`enum_order_category`) |
| `customer_po_no` | varchar(50) null | |
| `order_date`, `requested_date` | date | |
| `ship_to_address_code` | varchar(50) null | FK `rf_sls_customer_address` |
| `payment_term_code`, `currency_code` | varchar | |
| `status_code` | varchar(15) | `DRAFT`, `SUBMITTED`, `APPROVED`, `PARTIAL`, `COMPLETED`, `CANCELLED` |
| `row_version` | rowversion | |

| Kolom `tb_sls_order_line` | Tipe | Catatan |
|---|---|---|
| `id`, `so_id`, `line_no` | | UQ `(so_id, line_no)` |
| `item_code` | varchar(50) | FK; item `FG` |
| `qty_ordered` | decimal(18,4) | |
| `uom_code` | varchar(10) | |
| `unit_price` | decimal(18,4) null | Dari `rf_sls_price_list` (IDR saja) |
| `requested_date` | date null | |
| `qty_delivered` | decimal(18,4) | (P) jumlah `tb_dlv_so_link` aktif pada DO terkonfirmasi (`DLV-003`) |
| `qty_invoiced` | decimal(18,4) | (P) |
| `qty_remaining` | computed | `qty_ordered - qty_delivered` |
| `max_deliverable_qty` | decimal(18,4) | (P) `qty_ordered × (1 + toleransi customer)`, di-snapshot saat SO disetujui |
| `status_code` | varchar(15) | `OPEN`, `CLOSED`, `SHORT_CLOSED`, `CANCELLED` |
| `short_close_reason_code` | varchar(50) null | Wajib bila `SHORT_CLOSED` |

`CHECK (qty_delivered >= 0)`, `CHECK (qty_delivered <= max_deliverable_qty)`; toleransi per customer, default 0 (TQ-08). Persetujuan SO lewat `tb_adm_document_approval` (`FR-SLS-013`). `tb_sls_order_toll_material` (maklon): `id`, `so_line_id` FK, `item_code`, `qty_expected` decimal(18,4), `uom_code`, `owner_customer_code`, `qty_received` (P).

#### tb_sls_order_termin ★ (BaseAuditEntity)

Termin penagihan pesanan **maklon** (keputusan Q-13); uang muka diperlakukan sebagai termin tipe `ADVANCE`.

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `so_id` | bigint | FK `tb_sls_order` |
| `termin_no` | int | UQ bersama `so_id` |
| `description` | nvarchar(200) | |
| `billing_pct` | decimal(9,4) null | |
| `billing_amount` | decimal(18,2) | `CHECK (billing_amount > 0)`; pembagian total memakai alokasi sisa (`UNT-008`) |
| `trigger_event` | varchar(20) | `ADVANCE`, `SO_APPROVED`, `MATERIAL_RECEIVED`, `PRODUCTION_DONE`, `DELIVERED`, `MANUAL` |
| `due_date` | date null | |
| `status_code` | varchar(12) | `PLANNED`, `READY`, `INVOICED`, `CANCELLED` |
| `invoice_id` | bigint null | FK `tb_fin_sales_invoice` |


#### tb_dlv_order ★ dan tb_dlv_order_line ★

| Kolom `tb_dlv_order` | Tipe | Catatan |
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
| `pod_file_id` | bigint null | FK `tb_doc_file` |
| `row_version` | rowversion | |

Indeks `(link_status, do_date)` untuk daftar kerja "DO belum terkait SO" (`FR-DLV-021`) dan `(customer_code, do_date)`.

| Kolom `tb_dlv_order_line` | Tipe | Catatan |
|---|---|---|
| `id`, `do_id`, `line_no` | | UQ `(do_id, line_no)` |
| `item_code` | varchar(50) | FK `FG` |
| `fg_batch_id` | bigint | FK `tb_mfg_batch`; hanya batch berstatus `RELEASED` (`DLV-005`) |
| `qty` | decimal(18,4) | |
| `uom_code` | varchar(10) | |
| `qty_linked` | decimal(18,4) | (P) jumlah penghubung aktif ke SO |
| `qty_invoiced` | decimal(18,4) | (P); **`CHECK (qty_invoiced <= qty)`** (`DLV-004`) |
| `ledger_id` | bigint null | |

`CHECK (qty_linked >= 0 AND qty_linked <= qty)`. `tb_dlv_pick`: `id`, `do_line_id` FK, `pallet_id` null FK, `carton_id` null FK, `units` bigint, `picked_by`, `picked_at`; `CHECK (pallet_id IS NOT NULL OR carton_id IS NOT NULL)`.

#### tb_dlv_so_link ★ (BaseAuditEntity)

**Penghubung DO dan SO** (`DLV-002`): memungkinkan DO mendahului SO tanpa transaksi stok kedua.

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `do_line_id` | bigint | FK `tb_dlv_order_line` |
| `so_line_id` | bigint | FK `tb_sls_order_line` |
| `qty_linked` | decimal(18,4) | `CHECK (qty_linked > 0)` |
| `status_code` | varchar(10) | `ACTIVE`, `UNLINKED` |
| `linked_by`, `linked_at` | varchar(100), datetime2(3) | |
| `unlinked_by`, `unlinked_at` | varchar(100), datetime2(3) null | |
| `unlink_approval_id` | bigint null | FK `tb_adm_document_approval` (`FR-DLV-024`) |

UQ terfilter `(do_line_id, so_line_id) WHERE status_code = 'ACTIVE'`. **Tabel ini sengaja tidak memiliki hubungan ke ledger.** Tes wajib memastikan pengaitan tidak menambah baris `tb_prc_stock_ledger` (`AC-DLV-03`). Layanan pengaitan memvalidasi pelanggan yang sama, produk yang sama, dan `qty_linked` tidak melebihi sisa DO maupun sisa SO, lalu memperbarui `tb_dlv_order_line.qty_linked`, `tb_sls_order_line.qty_delivered`, dan `tb_dlv_order.link_status` dalam satu transaksi. Pengaitan satu DO ke beberapa SO didukung skema (banyak penghubung per baris DO) dan **diizinkan dengan persetujuan** (`tb_adm_document_approval`); batas waktu pengaitan default 14 hari lewat `rf_adm_setting` (`DLV.UNLINKED_DO_MAX_DAYS`, PRD Q-12 diputuskan).

`tb_dlv_return` (BaseEntity): `id`, `return_no` UQ, `customer_code`, `do_id` null, `status_code`, `received_at`. `tb_dlv_return_line`: `id`, `return_id` FK, `line_no`, `item_code`, `fg_batch_id`, `qty` decimal(18,4), `reason_code`, `disposition` (`QUARANTINE`, `HOLD`, `REJECT`), `ledger_id`. Barang retur masuk berstatus mutu `QUARANTINE`/`HOLD` (`FR-DLV-030`).

### 4.7 Finance operasional (FIN)

Tanpa integrasi akuntansi. Dokumen disimpan di Kulla dan dikeluarkan lewat ekspor (4.1). Penguncian periode dikelola **lokal** karena belum ada sumber status periode dari software akuntansi.

`tb_fin_period` (BaseAuditEntity): `id`, `period_code` UQ (`YYYYMM`), `start_date`, `end_date`, `status_code` (`OPEN`, `CLOSED`), `closed_by`, `closed_at`. Layanan posting menolak dokumen di periode `CLOSED` (`FR-FIN-044`).

#### tb_fin_sales_invoice ★ dan tb_fin_sales_invoice_line

| Kolom `tb_fin_sales_invoice` | Tipe | Catatan |
|---|---|---|
| `id`, `invoice_no` | bigint, varchar(50) | PK, UQ |
| `invoice_type` | varchar(15) | `GOODS`, `TOLL_SERVICE`, `CREDIT_NOTE` (`MKL-002`) |
| `original_invoice_id` | bigint null | FK diri sendiri (nota kredit) |
| `customer_code` | varchar(50) | FK |
| `so_id` | bigint null | |
| `invoice_date`, `due_date` | date | |
| `trigger_type` | varchar(15) | `PER_DELIVERY` (produk sendiri) atau `TERMIN` (maklon); faktur pajak di luar Kulla (`FIN-001`) |
| `status_code` | varchar(15) | `DRAFT`, `APPROVED`, `ISSUED`, `PARTIAL_PAID`, `PAID`, `CANCELLED` |
| `subtotal`, `tax_amount`, `total_amount` | decimal(18,2) | |
| `outstanding_amount` | decimal(18,2) | (P) |
| `period_code` | varchar(6) | FK `tb_fin_period.period_code` |
| `row_version` | rowversion | |

`CHECK (outstanding_amount >= 0 AND outstanding_amount <= total_amount)`. `tb_fin_sales_invoice_line`: `id`, `invoice_id`, `line_no`, `source_type` (`DO_LINE`, `SO_LINE`, `TERMIN`, `SERVICE`), `do_line_id` null FK, `termin_id` null FK `tb_sls_order_termin`, `so_line_id` null FK, `item_code` null, `description` nvarchar(300), `qty` decimal(18,4), `uom_code`, `unit_price` decimal(18,4), `amount` decimal(18,2), `tax_code` null. Setiap baris bersumber `DO_LINE` menambah `tb_dlv_order_line.qty_invoiced` dalam transaksi yang sama; `CHECK` pada kolom itu mencegah penagihan ganda atau berlebih. Nota kredit mengurangi `qty_invoiced`.

#### Pembayaran dan clearance

`tb_fin_ar_receipt` ★ (BaseEntity): `id`, `receipt_no` UQ, `customer_code`, `receipt_date`, `bank_code` FK, `amount` decimal(18,2), `method` (`TRANSFER`, `CASH`, `CHEQUE`), `reference_no`, `status_code` (`RECEIVED`, `CLEARED`, `BOUNCED`, `CANCELLED`), `cleared_at`, `cleared_by`, `unallocated_amount` decimal(18,2) (P); `CHECK (unallocated_amount >= 0 AND unallocated_amount <= amount)`. `tb_fin_ar_receipt_allocation`: `id`, `receipt_id` FK, `invoice_id` FK, `amount` decimal(18,2); pembagian ke banyak invoice memakai **alokasi sisa** agar jumlah tepat (`UNT-008`). `outstanding_amount` invoice berkurang hanya oleh penerimaan berstatus `CLEARED` (`FR-FIN-018`; ditandai manual oleh Finance dengan tanggal clear).

#### tb_fin_supplier_bill ★ dan pembayaran pemasok

`tb_fin_supplier_bill` (BaseEntity): `id`, `bill_no` UQ, `supplier_invoice_no`, `supplier_code`, `po_id` null, `bill_type` (`BILL`, `DEBIT_NOTE`), `original_bill_id` null, `bill_date`, `due_date`, `status_code`, `match_status` (`MATCHED`, `VARIANCE`, `VARIANCE_APPROVED`, `NOT_APPLICABLE`), `subtotal`, `tax_amount`, `total_amount` decimal(18,2), `outstanding_amount` (P); **UQ `(supplier_code, supplier_invoice_no)`** mencegah faktur pemasok ganda. `tb_fin_supplier_bill_line`: `id`, `bill_id`, `line_no`, `po_line_id` null, `gr_line_id` null, `item_code`, `qty` decimal(18,4), `unit_price` decimal(18,4), `amount` decimal(18,2), `price_variance` decimal(18,2), `qty_variance` decimal(18,4) (pencocokan tiga arah, `FR-FIN-030`).

`tb_fin_ap_payment` (BaseEntity): `id`, `payment_no` UQ, `supplier_code`, `payment_date`, `bank_code` FK, `amount` decimal(18,2), `status_code` (`DRAFT`, `APPROVED`, `PAID`, `CLEARED`), `cleared_at`; persetujuan independen lewat `tb_adm_document_approval`. `tb_fin_ap_payment_allocation`: `id`, `payment_id` FK, `bill_id` FK, `amount` decimal(18,2).

### 4.8 Sumber daya manusia (HRIS)

Dirancang dari logika modul HRIS PhoenixERP (PRD 7.7) dan disesuaikan dengan konvensi Kulla. Perbedaan utama terhadap Phoenix:

| Hal | Phoenix | Rancangan Kulla |
|---|---|---|
| Saldo cuti | Baris saldo per tahun diubah langsung; pengurangan tidak dicegah bila saldo kurang | **Buku besar cuti tak berubah** (`tb_hris_leave_ledger`) dengan proyeksi saldo dan `CHECK` tidak negatif (`HRS-001`, `HRS-002`) |
| Komponen gaji | Kolom bernama komponen tertentu pada tabel hasil proses | **Baris komponen** (`tb_hris_payroll_item_line`) (`HRS-007`) |
| Absensi | Rekap dihitung dari data klik masuk dan keluar | Log mentah **tidak diubah**, rekap dihitung ulang, dan terkunci setelah payroll (`HRS-008`) |
| Lembur | Lembur disetujui menjadi saldo hari libur pengganti (CDO) | **Dibayar lewat payroll saja** (keputusan 24 Nov 2026); tidak ada CDO. Tarif lewat `rf_hris_overtime_rule`; satu lembur dibayar tepat sekali |
| Profil gaji | Profil per karyawan | **Berversi menurut tanggal efektif** (`HRS-004`) |
| Kunci domain | Skema `hr` dengan banyak tabel besar | `tb_hris_*` dan `rf_hris_*` mengikuti `DB-001` |

Rumus pajak penghasilan Phoenix berada di prosedur tersimpan yang tidak ada di repositori, dan keputusan Kulla adalah **payroll hanya mencatat dan mengekspor, tanpa rumus pajak** (`HRS-009`). Pajak dicatat atau diimpor sebagai komponen manual. Potongan jaminan sosial hanya memakai aturan persentase berbatas (`rf_hris_bpjs_rule`) bila dipakai.

#### Master HRIS (`rf_hris_*`, BaseEntity, parameter maintenance)

| Tabel | Kolom (selain `BaseEntity`) |
|---|---|
| `rf_hris_department` | `department_code` PK, `department_name`, `parent_department_code` null, `is_production` bit |
| `rf_hris_job_title` | `job_title_code` PK, `job_title_name`, `job_level` int |
| `rf_hris_job_grade` | `job_grade_code` PK, `job_grade_name`, `sort_order` int |
| `rf_hris_employment_status` | `employment_status_code` PK, `name` (mis. tetap, kontrak, percobaan, magang, harian) |
| `rf_hris_shift` | `shift_code` PK, `shift_name`, `time_in`, `time_out` time(0), `crosses_midnight` bit, `late_tolerance_minutes` int, `break_minutes` int, `work_days` varchar(7) (`1111100`), `is_default` bit |
| `rf_hris_holiday` | `holiday_code` PK (`YYYYMMDD`), `holiday_date` date UQ, `holiday_name`, `holiday_type` (`NATIONAL`, `COMPANY`, `MASS_LEAVE`) |
| `rf_hris_leave_type` ★ | `leave_type_code` PK, `leave_type_name`, `reduces_balance` bit, `is_paid` bit, `min_work_months` int, `min_duration_days`, `max_duration_days` decimal(9,2) null, `annual_quota_days` decimal(9,2), `is_carry_over` bit, `carry_over_valid_months` int null, `max_days_per_month` decimal(9,2) null, `applies_job_grade_code` null, `requires_attachment` bit |
| `rf_hris_payroll_component` | `component_code` PK, `component_name`, `component_type` (`EARNING`, `DEDUCTION`, `EMPLOYER_CONTRIBUTION`), `calc_type` (`FIXED`, `PERCENT_OF_BASIC`, `MANUAL`), `is_taxable` bit, `is_prorate` bit, `show_on_payslip` bit, `sort_order` int |
| `rf_hris_payroll_group` | `payroll_group_code` PK, `group_name` |
| `rf_hris_payroll_group_component` | `group_component_code` PK (`<grup>:<komponen>`), `payroll_group_code` FK, `component_code` FK, `amount` decimal(18,2) null, `percent` decimal(9,4) null; `CHECK (amount IS NULL OR percent IS NULL)` |
| `rf_hris_bpjs_rule` | `bpjs_rule_code` PK, `rule_name`, `employee_pct`, `employer_pct` decimal(9,4), `salary_cap` decimal(18,2) null, `is_taxable` bit, `effective_from` date, `effective_to` date null (nilai mengikuti ketentuan yang berlaku, diisi HR dan Finance) |
| `rf_hris_payroll_cutoff` | `cutoff_code` PK, `cutoff_name`, `start_day`, `end_day` int |
| `rf_hris_loan_category` | `loan_category_code` PK, `name`, `interest_pct_month` decimal(9,4), `is_corporate` bit |
| `rf_hris_training_course` | `training_course_code` PK, `course_name`, `category` (`SOP`, `GMP`, `SAFETY`, `TECHNICAL`, `OTHER`), `validity_months` int null, `requires_exam` bit |
| `rf_hris_qualification` ★ | `qualification_code` PK, `qualification_name`, `stage_code` (`WEIGH`, `MIXING`, `FILLING`, `PACKING`, `QC`, `QA_RELEASE`, `OTHER`), `requires_course_code` null FK, `validity_months` int null |
| `rf_hris_qualification_requirement` ★ | `requirement_code` PK, `action_code` (`WEIGH`, `WEIGH_VERIFY`, `MIX_STEP`, `FILL`, `PACK`, `QC_ENTER_RESULT`, `QC_APPROVE`, `QA_RELEASE`, `LINE_CLEARANCE_VERIFY`), `item_code` null FK, `equipment_code` null FK, `qualification_code` FK, `is_active` bit. Memetakan **aksi produksi atau mutu** ke kualifikasi yang disyaratkan (`FR-HRIS-064`); `item_code` dan `equipment_code` null berarti berlaku umum |
| `rf_hris_overtime_rule` | `overtime_rule_code` PK, `day_type` (`WORKDAY`, `OFFDAY`, `HOLIDAY`), `from_hour`, `to_hour` decimal(9,2), `multiplier` decimal(9,4), `hourly_divisor` decimal(9,2) null, `effective_from` date, `effective_to` date null (nilai diisi HR dan Finance lewat menu) |
| `rf_hris_attendance_import_template` | `import_template_code` PK, `template_name`, `file_format` (`CSV_PIPE`, `CSV`, `XLSX`), `delimiter` char(1), `has_header` bit, `date_format`, `time_format`, `column_map` nvarchar(max) JSON (kolom berkas ke kolom log), `employee_key` (`EMPLOYEE_CODE`, `MACHINE_ID`), `is_active` bit |
| `rf_hris_sanction_type`, `rf_hris_termination_type` |

Seed awal `rf_hris_leave_type`: tahunan, sakit, izin, dan cuti bersama; angka jatah diisi HR lewat menu (PRD Q-26). Pemetaan `rf_hris_qualification_requirement` dan aturan persetujuan juga diisi lewat menu oleh pengguna yang diberi hak akses menu tersebut (PRD Q-29, Q-17).

#### tb_hris_employee ★ (BaseAuditEntity)

Data karyawan. **Tidak pernah dihapus** (`HRS-006`); sebagian kolom sensitif (`HRS-005`).

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `employee_code` | varchar(30) | UQ |
| `user_id` | varchar(100) null | Tautan ke akun RyzCore; UQ terfilter bila tidak null. Nama tabel akun dikonfirmasi saat proposal (TQ-14) |
| `full_name`, `nick_name` | nvarchar | |
| `gender` | char(1) | |
| `birth_place`, `birth_date` | nvarchar(100), date | Sensitif |
| `marital_status_code` | varchar(10) | |
| `national_id_no`, `family_card_no`, `tax_id_no` | varchar(30) null | **Sensitif** |
| `bpjs_health_no`, `bpjs_employment_no` | varchar(30) null | **Sensitif** |
| `address`, `phone`, `email` | nvarchar | |
| `department_code`, `job_title_code`, `job_grade_code`, `employment_status_code` | varchar | FK ke master HRIS |
| `supervisor_employee_id` | bigint null | FK diri sendiri; **atasan langsung**, dasar persetujuan |
| `default_shift_code` | varchar(20) null | FK `rf_hris_shift` |
| `join_date`, `probation_end_date` | date, date null | |
| `working_status` | varchar(12) | `ACTIVE`, `TERMINATED` |
| `termination_date` | date null | |
| `bank_name`, `bank_account_no`, `bank_account_name` | nvarchar | **Sensitif** |
| `payroll_group_code` | varchar(20) null | FK |
| `row_version` | rowversion | |

Indeks `(working_status, department_code)`, `(supervisor_employee_id)`. Perlindungan: enkripsi database dan masking di aplikasi, tanpa enkripsi kolom (TQ-13, `HRS-005`).

`tb_hris_employee_contract` ★ (BaseAuditEntity): `id`, `employee_id` FK, `contract_no`, `contract_type_code` (`PKWT`, `PKWTT`, `PROBATION`, `INTERN`), `start_date`, `end_date` null, `status_code` (`ACTIVE`, `ENDED`, `TERMINATED`), `file_id` null FK `tb_doc_file`, `notes`; `CHECK (end_date IS NULL OR end_date >= start_date)`; UQ terfilter satu kontrak `ACTIVE` per karyawan; indeks `(end_date)` untuk peringatan kontrak berakhir (`FR-HRIS-003`).

`tb_hris_employee_family` (BaseEntity): `id`, `employee_id`, `family_name`, `relation_code` (`SPOUSE`, `CHILD`, `PARENT`, `OTHER`), `birth_date`, `is_tax_dependent` bit, `is_health_insured` bit, `id_no` null.
`tb_hris_employee_import` (BaseEntity): `id`, `import_no` UQ, `file_id` FK `tb_doc_file`, `file_sha256` char(64), `row_count`, `accepted_count`, `rejected_count`, `rejected_detail_file_id` null, `status_code` (`UPLOADED`, `VALIDATED`, `IMPORTED`, `REJECTED`), `imported_by`, `imported_at`. Impor **Excel** data karyawan (PRD Q-27), dimulai dengan kolom minimal di M2.

`tb_hris_employee_movement` (BaseEntity): `id`, `movement_no` UQ, `employee_id`, `movement_type` (`PROMOTION`, `DEMOTION`, `ROTATION`), `effective_date`, kolom asal dan tujuan (`from_/to_department_code`, `from_/to_job_title_code`, `from_/to_job_grade_code`), `reason`, `status_code`. Saat disetujui, layanan memperbarui `tb_hris_employee` dan menulis `tb_adm_status_history` dalam satu transaksi.

`tb_hris_delegation` (BaseEntity): `id`, `delegator_employee_id`, `delegate_employee_id`, `from_date`, `to_date`, `scope_doc_types` nvarchar(500) null (null = semua), `reason`, `status_code`; `CHECK (to_date >= from_date AND delegator_employee_id <> delegate_employee_id)`. Dibaca alur persetujuan (`FR-ADM-006`).

#### Jadwal dan absensi

`tb_hris_shift_roster` (BaseEntity): `id`, `employee_id`, `work_date`, `shift_code`, `source` (`PLAN`, `SWAP`); UQ `(employee_id, work_date)`.

#### tb_hris_attendance_log ★ (immutable)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `employee_id` | bigint | FK |
| `punch_at` | datetime2(3) | UTC |
| `punch_type` | varchar(5) | `IN`, `OUT`, `AUTO` |
| `source` | varchar(10) | `IMPORT` atau `MANUAL` (tanpa perangkat atau aplikasi mobile) |
| `device_code` | varchar(50) null | Dari berkas impor |
| `import_id` | bigint null | FK `tb_hris_attendance_import` |
| `manual_reason_code` | varchar(50) null | Wajib bila `MANUAL` |
| `entered_by` | varchar(100) null | |

`CHECK (source <> 'MANUAL' OR manual_reason_code IS NOT NULL)`; UQ `(employee_id, punch_at, source, device_code)` agar impor ulang tidak menggandakan; indeks `(employee_id, punch_at)`. Hanya `INSERT` (`HRS-008`). `tb_hris_attendance_import`: `id`, `import_no` UQ, `import_template_code` FK `rf_hris_attendance_import_template`, `file_id` FK `tb_doc_file`, `file_sha256` char(64) (berkas yang sama tidak diimpor dua kali), `row_count`, `accepted_count`, `rejected_count`, `rejected_detail_file_id` null, `status_code` (`UPLOADED`, `VALIDATED`, `IMPORTED`, `REJECTED`), `imported_by`, `imported_at`. Baris yang ditolak (karyawan tidak dikenal, format salah, duplikat) dicatat dan dapat diunduh.

#### tb_hris_attendance_daily ★ (BaseAuditEntity)

Rekap harian: **hasil hitung** dari log, shift, cuti, dan hari libur.

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `employee_id`, `work_date` | bigint, date | UQ bersama |
| `shift_code` | varchar(20) null | Shift yang berlaku |
| `scheduled_in_at`, `scheduled_out_at` | datetime2(3) null | UTC; mendukung shift lintas tengah malam |
| `first_in_at`, `last_out_at` | datetime2(3) null | |
| `late_minutes`, `early_leave_minutes`, `worked_minutes` | int | (P) |
| `overtime_candidate_minutes` | int | (P) pulang melewati jam keluar, tanpa pengajuan lembur |
| `status_code` | varchar(10) | `PRESENT`, `ABSENT`, `LEAVE`, `HOLIDAY`, `SICK`, `OFF` |
| `is_missing_clock_out` | bit | |
| `leave_request_id` | bigint null | |
| `is_locked` | bit | Terkunci setelah payroll (`HRS-008`) |
| `locked_by_run_id` | bigint null | FK `tb_hris_payroll_run` |
| `recomputed_at` | datetime2(3) | |

`tb_hris_attendance_correction` (BaseEntity): `id`, `correction_no` UQ, `employee_id`, `work_date`, `requested_in_at`, `requested_out_at` null, `reason`, `status_code`; persetujuan atasan lewat `tb_adm_document_approval`. Saat disetujui, layanan menulis log `MANUAL` beralasan dan menghitung ulang rekap hari itu.

#### Cuti

#### tb_hris_leave_request ★ (BaseEntity)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id`, `leave_no` | bigint, varchar(50) | PK, UQ |
| `employee_id` | bigint | FK |
| `leave_type_code` | varchar(20) | FK `rf_hris_leave_type` |
| `start_date`, `end_date` | date | `CHECK (end_date >= start_date)` |
| `total_days` | decimal(9,2) | Dihitung otomatis, mengecualikan hari libur dan hari non-kerja menurut shift (`FR-HRIS-021`) |
| `reason` | nvarchar(500) null | |
| `delegate_employee_id` | bigint null | Pengganti tugas |
| `file_id` | bigint null | Lampiran |
| `status_code` | varchar(12) | `DRAFT`, `SUBMITTED`, `APPROVED`, `REJECTED`, `CANCELLED` |
| `decided_at` | datetime2(3) null | |
| `row_version` | rowversion | |

Larangan tumpang tindih (`FR-HRIS-027`) ditegakkan layanan dan diuji; skema tidak memiliki constraint untuk itu (TQ-16).

#### tb_hris_leave_ledger ★ (immutable) dan tb_hris_leave_balance ★

| Kolom `tb_hris_leave_ledger` | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `employee_id`, `leave_type_code`, `balance_year` | bigint, varchar, int | Kunci saldo |
| `txn_type` | varchar(12) | `GRANT`, `CONSUME`, `EXPIRE`, `ADJUST`, `REVERSAL` |
| `days_delta` | decimal(9,2) | Bertanda |
| `ref_type`, `ref_id` | varchar(30), bigint null | mis. `LEAVE_REQUEST`, `MASS_LEAVE` |
| `reverses_ledger_id` | bigint null | FK diri sendiri |
| `reason_code` | varchar(50) null | |
| `txn_at` | datetime2(3) | UTC |
| `posted_by` | varchar(100) | |
| `idempotency_key` | varchar(100) null | UQ terfilter |

| Kolom `tb_hris_leave_balance` | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `employee_id`, `leave_type_code`, `balance_year` | | UQ bersama |
| `entitled_days`, `used_days`, `expired_days`, `adjusted_days` | decimal(9,2) | (P) |
| `remaining_days` | computed | `entitled + adjusted - used - expired` |
| `expires_on` | date null | Berlaku untuk carry-over dan jatah tahun berjalan |
| `row_version` | rowversion | |

`CHECK (remaining_days >= 0)`. **Aturan pengurangan** (mengikuti Phoenix): saat persetujuan akhir, layanan mengonsumsi saldo dengan urutan `expires_on` paling awal, sehingga carry-over tahun lalu terpakai lebih dulu, lalu jatah tahun berjalan. Satu baris `CONSUME` per saldo yang dipakai, semuanya dalam satu transaksi. Pembatalan menulis `REVERSAL` ke saldo asal. Kedaluwarsa dibuat job idempoten yang menulis `EXPIRE`.

`tb_hris_mass_leave` (BaseEntity): `id`, `mass_leave_no` UQ, `leave_type_code`, `leave_from`, `leave_to`, `total_days`, `reason`, `scope_type` (`ALL`, `DEPARTMENT`), `scope_code` null, `status_code`. `tb_hris_mass_leave_detail`: `id`, `mass_leave_id` FK, `employee_id`, `leave_request_id` null, `applied_at` null; UQ `(mass_leave_id, employee_id)`. Penerapan massal berjalan sebagai job idempoten.

#### Lembur

#### tb_hris_overtime_request ★ (BaseEntity)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id`, `overtime_no` | bigint, varchar(50) | PK, UQ |
| `employee_id` | bigint | FK |
| `overtime_date` | date | |
| `planned_start_time`, `planned_end_time` | time(0) | |
| `planned_hours` | decimal(9,2) | |
| `reason` | nvarchar(500) | |
| `production_order_id` | bigint null | FK `tb_mfg_production_order` (opsional) |
| `status_code` | varchar(12) | `DRAFT`, `SUBMITTED`, `APPROVED`, `REJECTED`, `CANCELLED` |
| `actual_minutes` | int null | (P) dari absensi |
| `payroll_item_line_id` | bigint null | FK `tb_hris_payroll_item_line` setelah dibayar |
| `row_version` | rowversion | |

UQ terfilter `(payroll_item_line_id) WHERE payroll_item_line_id IS NOT NULL`: satu baris payroll hanya untuk satu lembur, sehingga lembur dibayar **tepat sekali** (`FR-HRIS-033`). UQ `(employee_id, overtime_date, planned_start_time)`. Nilai upah lembur memakai `rf_hris_overtime_rule` dan menjadi baris komponen `OVERTIME` pada payroll.

#### Payroll

#### tb_hris_salary_profile ★ (BaseAuditEntity)

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `employee_id` | bigint | FK |
| `effective_from`, `effective_to` | date, date null | Berversi menurut tanggal efektif (`HRS-004`) |
| `basic_salary` | decimal(18,2) | **Sensitif** |
| `payroll_group_code` | varchar(20) | FK |
| `cutoff_code` | varchar(20) | FK |
| `status_code` | varchar(12) | `ACTIVE`, `SUPERSEDED` |

UQ terfilter `(employee_id) WHERE effective_to IS NULL`. Perubahan gaji membuat profil baru, bukan mengedit; persetujuan lewat `tb_adm_document_approval`. `tb_hris_salary_profile_component`: `id`, `profile_id` FK, `component_code` FK, `amount` decimal(18,2) null, `percent` decimal(9,4) null.

#### tb_hris_payroll_run ★, tb_hris_payroll_item ★, tb_hris_payroll_item_line ★

| Kolom `tb_hris_payroll_run` | Tipe | Catatan |
|---|---|---|
| `id`, `run_no` | bigint, varchar(50) | PK, UQ |
| `run_type` | varchar(12) | `REGULAR`, `SUPPLEMENTARY`, `BONUS` |
| `period_code` | varchar(6) | FK `tb_fin_period.period_code` |
| `cutoff_start`, `cutoff_end` | date | |
| `status_code` | varchar(12) | `DRAFT`, `CALCULATED`, `APPROVED`, `PAID`, `CLOSED`, `CANCELLED` |
| `is_preview` | bit | Pratinjau dapat dihitung ulang |
| `calculated_at`, `approved_at` | datetime2(3) null | |
| `row_version` | rowversion | |

UQ terfilter `(period_code, run_type) WHERE is_preview = 0 AND status_code <> 'CANCELLED'`. Setelah `APPROVED`, trigger menolak perubahan pada `tb_hris_payroll_item` dan `tb_hris_payroll_item_line` (`HRS-003`).

| Kolom `tb_hris_payroll_item` | Tipe | Catatan |
|---|---|---|
| `id`, `run_id`, `employee_id` | | UQ `(run_id, employee_id)` |
| `work_days`, `present_days`, `absent_days` | decimal(9,2) | Dari rekap absensi |
| `proration_ratio` | decimal(9,6) | Presisi lebih tinggi untuk prorata (TQ-15) |
| `gross_amount`, `total_earning`, `total_deduction`, `employee_contribution`, `employer_contribution`, `tax_amount`, `net_pay` | decimal(18,2) | |
| `status_code` | varchar(12) | |
| `snapshot_hash` | char(64) | |
| `payslip_document_id` | bigint null | FK `tb_doc_document` (slip dari snapshot) |

`tb_hris_payroll_item_line`: `id`, `item_id` FK, `line_no`, `component_code`, `component_name` (snapshot), `line_type` (`EARNING`, `DEDUCTION`, `EMPLOYER_CONTRIBUTION`), `amount` decimal(18,2), `is_taxable` bit, `source_type` (`PROFILE`, `OVERTIME`, `LOAN`, `ABSENCE`, `BPJS`, `TAX`, `MANUAL`, `IMPORT`), `source_ref_id` null; UQ `(item_id, line_no)`. Tabel inilah yang memenuhi `HRS-007`.

Pajak penghasilan **tidak dihitung** (`HRS-009`): `tb_hris_payroll_item.tax_amount` dan baris komponen bersumber `MANUAL` atau `IMPORT` hanya mencatat nilai yang dimasukkan atau diimpor, lalu ikut diekspor lewat `tb_doc_export` (jenis `PAYROLL_RUN`).

#### Pinjaman karyawan

`tb_hris_employee_loan` ★ (BaseEntity): `id`, `loan_no` UQ, `employee_id`, `loan_category_code` FK, `loan_date`, `principal` decimal(18,2), `interest_pct_month` decimal(9,4), `installment_count` int, `installment_amount` decimal(18,2), `repayment_start_period` varchar(6), `remaining_amount` decimal(18,2) (P), `status_code` (`DRAFT`, `APPROVED`, `ACTIVE`, `PAID_OFF`, `CANCELLED`); `CHECK (remaining_amount >= 0)`. `tb_hris_employee_loan_schedule`: `id`, `loan_id` FK, `installment_no`, `due_period` varchar(6), `amount` decimal(18,2), `paid_amount` decimal(18,2) (P), `paid_item_line_id` null FK, `paid_at` null, `status_code` (`DUE`, `PAID`, `EARLY_PAID`, `SKIPPED`); UQ `(loan_id, installment_no)`. Potongan payroll mengubah `paid_amount`, `remaining_amount`, dan menulis baris item dalam satu transaksi.

#### Pelatihan dan kualifikasi personel

`tb_hris_training_session` (BaseEntity): `id`, `session_no` UQ, `training_course_code` FK, `session_date`, `trainer`, `venue`, `status_code` (`PLANNED`, `DONE`, `CANCELLED`). `tb_hris_training_attendance`: `id`, `session_id` FK, `employee_id` FK, `result_code` (`PASS`, `FAIL`, `ATTENDED`, `ABSENT`), `score` decimal(9,2) null, `certificate_file_id` null, `valid_until` null; UQ `(session_id, employee_id)`.

#### tb_hris_employee_qualification ★ (BaseAuditEntity)

Kualifikasi personel yang dapat diperiksa modul produksi dan mutu (`FR-HRIS-062`).

| Kolom | Tipe | Catatan |
|---|---|---|
| `id` | bigint identity | PK |
| `employee_id` | bigint | FK |
| `qualification_code` | varchar(30) | FK `rf_hris_qualification` |
| `status_code` | varchar(10) | `ACTIVE`, `EXPIRED`, `REVOKED` |
| `granted_at` | date | |
| `valid_until` | date null | |
| `basis_attendance_id` | bigint null | FK `tb_hris_training_attendance` |
| `granted_by` | varchar(100) | |
| `revoked_reason` | nvarchar(300) null | |

UQ terfilter `(employee_id, qualification_code) WHERE status_code = 'ACTIVE'`; indeks `(valid_until)` untuk peringatan. Modul lain memakai satu layanan `QualificationService.HasActive(employee, qualification)`, bukan membaca tabel langsung (`DB-002`). Kualifikasi adalah **syarat** (keputusan 24 Nov 2026): sebelum menjalankan aksi yang tercantum di `rf_hris_qualification_requirement`, layanan produksi dan mutu memanggil `QualificationService.Require(user, action, context)`. Pengguna dipetakan ke karyawan lewat `tb_hris_employee.user_id`. Pemeriksaan **dilakukan di server**, tidak dapat dilewati dari UI, dan super-admin tidak mem-bypass (`HRS-010`).

`tb_hris_qualification_denial` ★ (immutable): `id`, `user_id`, `employee_id` null, `action_code`, `context_ref_type`, `context_ref_id` null, `qualification_code`, `reason_code` (`NO_QUALIFICATION`, `EXPIRED`, `REVOKED`, `NOT_LINKED_TO_EMPLOYEE`), `denied_at`. Setiap penolakan tercatat untuk audit dan tinjauan pelatihan. Pengguna tanpa tautan karyawan ditolak pada aksi yang mensyaratkan kualifikasi.

Karena kualifikasi dipakai sejak penimbangan, tabel ini, `tb_hris_employee` (kolom minimal), dan master terkait dibuat di migration **M2**, bukan M6.

#### Sanksi dan terminasi

`tb_hris_sanction` (BaseEntity): `id`, `employee_id`, `sanction_type_code` FK, `issued_date`, `valid_until` null, `reason`, `status_code`.

`tb_hris_termination` ★ (BaseEntity): `id`, `termination_no` UQ, `employee_id`, `termination_type_code` FK, `request_date`, `last_working_date`, `reason`, `status_code` (`DRAFT`, `APPROVED`, `EXECUTED`, `CANCELLED`), `executed_at` null. `tb_hris_termination_checklist`: `id`, `termination_id` FK, `item_code` (`ACCOUNT_DEACTIVATED`, `ASSETS_RETURNED`, `FINAL_PAY_PROCESSED`, `HANDOVER`), `is_done` bit, `done_by`, `done_at`. Eksekusi terminasi dalam satu transaksi: `working_status = TERMINATED`, kontrak ditutup, akun pengguna dinonaktifkan, dan riwayat status ditulis. Setelah `last_working_date`, persetujuan oleh karyawan tersebut ditolak (`AC-HRIS-09`).

#### Ditunda (Could, belum dirinci)

`tb_hris_employee_education`, `tb_hris_employee_experience`, `tb_hris_employee_emergency_contact`, `tb_hris_health_insurance` dan anggotanya, `tb_hris_service_request`, `tb_hris_exit_interview`. Dirinci sebelum M6 bila prioritasnya naik. Penilaian kinerja (PDR), dokumen legal, dan rekrutmen dari Phoenix tidak dimodelkan.

### 4.8b Pengeluaran operasional (dipindah ke FIN)

Dulu bagian modul pendukung; sekarang milik Finance sesuai Phoenix (kas kecil dan uang muka berada di modul Finance).

`rf_fin_expense_category` (BaseEntity): `expense_category_code` PK, `name`, `requires_receipt` bit, `approval_limit` decimal(18,2) null (diisi lewat menu). `rf_fin_petty_cash_fund`: `fund_code` PK, `fund_name`, `custodian_employee_id` null, `imprest_amount` decimal(18,2).

`tb_fin_expense_claim` ★ (BaseEntity): `id`, `claim_no` UQ, `claim_type` (`REIMBURSEMENT`, `CASH_ADVANCE`, `PETTY_CASH`), `employee_id` FK `tb_hris_employee`, `claim_date`, `total_amount` decimal(18,2) (P), `status_code`, `settled_at` null; persetujuan independen lewat `tb_adm_document_approval`. `tb_fin_expense_claim_line`: `id`, `claim_id` FK, `line_no`, `expense_category_code` FK, `expense_date`, `description`, `amount` decimal(18,2), `receipt_file_id` null. `tb_fin_petty_cash_transaction` (immutable): `id`, `fund_code` FK, `txn_type` (`TOPUP`, `EXPENSE`, `REPLENISH`, `SETTLEMENT`), `amount` decimal(18,2), `claim_id` null, `balance_after` decimal(18,2), `txn_at`, `posted_by`; saldo dana dihitung dari tabel ini.

## 5. Ketertelusuran: model dan kueri

### 5.1 Rantai tepi

| Tepi | Tabel |
|---|---|
| Lot → wadah | `tb_prc_container.lot_id` |
| Lot atau wadah → batch bulk (penimbangan) | `tb_mfg_batch_consumption` (`MATERIAL`) |
| Batch bulk → drum WIP | `tb_prc_container.batch_id` |
| Drum atau batch WIP → batch produk jadi (filling) | `tb_mfg_batch_consumption` (`WIP`, `WIP_RETURN`) |
| Lot kemasan dan label → batch produk jadi | `tb_mfg_batch_consumption` (`PRIMARY_PACK`, `SECONDARY_PACK`, `TERTIARY_PACK`, `LABEL`) |
| Batch → batch (gabung, rework, pecah) | `tb_mfg_batch_relation` |
| Batch produk jadi → karton dan palet | `tb_mfg_carton.fg_batch_id`, `tb_mfg_pallet.fg_batch_id` |
| Batch produk jadi → DO → customer | `tb_dlv_order_line.fg_batch_id` → `tb_dlv_order` |

### 5.2 Kueri contoh (ilustratif; belum dijalankan)

Mundur, dari batch produk jadi ke lot bahan:

```sql
WITH up AS (
    SELECT c.batch_id, c.source_lot_id, c.source_batch_id, 1 AS depth
    FROM tb_mfg_batch_consumption c
    WHERE c.batch_id = @fg_batch_id
    UNION ALL
    SELECT c.batch_id, c.source_lot_id, c.source_batch_id, up.depth + 1
    FROM up
    JOIN tb_mfg_batch_consumption c ON c.batch_id = up.source_batch_id
    WHERE up.source_batch_id IS NOT NULL AND up.depth < 10
)
SELECT DISTINCT l.lot_no, l.item_code, l.supplier_lot_no
FROM up
JOIN tb_prc_lot l ON l.id = up.source_lot_id
WHERE up.source_lot_id IS NOT NULL;
```

Maju, dari satu lot ke customer:

```sql
WITH down AS (
    SELECT c.batch_id, 1 AS depth
    FROM tb_mfg_batch_consumption c
    WHERE c.source_lot_id = @lot_id
    UNION ALL
    SELECT c.batch_id, d.depth + 1
    FROM down d
    JOIN tb_mfg_batch_consumption c ON c.source_batch_id = d.batch_id
    WHERE d.depth < 10
)
SELECT DISTINCT dh.do_no, dh.customer_code, dl.item_code, dl.fg_batch_id, dl.qty
FROM down d
JOIN tb_dlv_order_line dl ON dl.fg_batch_id = d.batch_id
JOIN tb_dlv_order dh ON dh.id = dl.do_id
WHERE dh.status_code IN ('CONFIRMED', 'DELIVERED');
```

Catatan desain kueri:

- Kueri nyata juga mengikuti `tb_mfg_batch_relation` (gabung dan rework) agar rantai tidak putus (`TRC-003`), dan menetralkan `WIP_RETURN`.
- Batas kedalaman dan `OPTION (MAXRECURSION)` mencegah siklus tak terduga.
- Indeks pada `tb_mfg_batch_consumption` (`batch_id`, `source_lot_id`, `source_batch_id`, `source_container_id`) dan `tb_dlv_order_line (fg_batch_id)` adalah syarat performa `TRC-004`. Target waktu diukur pada volume data realistis sebelum M3 ditutup (TQ-06).
- Hasil simulasi recall disimpan di `tb_qms_recall` dan `tb_qms_recall_item` sebagai potret.

## 6. Pemetaan kebutuhan PRD ke tabel

| Modul PRD | Kebutuhan | Tabel utama |
|---|---|---|
| SLS | Master customer, produk, merek | `rf_sls_customer`, `rf_sls_customer_address`, `rf_prc_item`, `rf_prc_item_fg`, `rf_sls_brand` |
| SLS | SO, baris, maklon, persetujuan, short close | `tb_sls_order`, `tb_sls_order_line`, `tb_sls_order_toll_material`, `tb_sls_order_termin`, `rf_sls_price_list`, `tb_adm_document_approval` |
| PRC | PR, PO, penerimaan parsial, karantina | `tb_prc_purchase_request*`, `tb_prc_purchase_order*`, `tb_prc_po_line_pr_line`, `tb_prc_goods_receipt*`, `tb_prc_lot`, `tb_prc_container` |
| PRC | Ledger, saldo, reservasi, FEFO | `tb_prc_stock_ledger`, `tb_prc_stock_balance`, `tb_prc_stock_reservation` |
| PRC | Transfer, opname, pemusnahan, retur, label | `tb_prc_stock_transfer*`, `tb_prc_stock_adjustment*`, `tb_prc_stock_count*`, `tb_prc_disposal*`, `tb_prc_supplier_return*`, `tb_doc_label*` |
| MFG | Formula dan BOM berversi, kompatibilitas WIP | `tb_mfg_formula*`, `tb_mfg_bom_*`, `rf_mfg_wip_compatibility` |
| MFG | SPK, line clearance, Start dan Finish | `tb_mfg_production_order*`, `tb_mfg_line_clearance*`, `tb_adm_status_history` |
| MFG | Penimbangan, mixing, hasil, yield | `tb_mfg_weighing_record`, `tb_mfg_process_*`, `tb_mfg_production_output`, `tb_mfg_stage_reconciliation` |
| MFG | WIP: saldo per batch dan drum, pemakaian parsial, sisa, gabung | `tb_mfg_batch`, `tb_prc_container`, `tb_prc_stock_balance`, `tb_mfg_batch_consumption`, `tb_mfg_wip_merge*`, `tb_mfg_batch_relation` |
| MFG | Filling dan packing | `tb_mfg_filling_record`, `tb_mfg_packaging_reconciliation`, `tb_mfg_label_verification`, `tb_mfg_carton`, `tb_mfg_pallet` |
| QMS | Spesifikasi, sampling, hasil uji, OOS | `tb_qms_specification*`, `tb_qms_qc_sample`, `tb_qms_qc_inspection`, `tb_qms_qc_result`, `tb_qms_oos_investigation` |
| QMS | Approval QC dan QA terpisah, Rilis QA | `tb_qms_quality_decision`, `tb_qms_batch_review*`, `tb_adm_esignature`, `tb_adm_document_approval` |
| QMS | Deviasi, CAPA, komplain, recall | `tb_qms_deviation*`, `tb_qms_capa*`, `tb_qms_complaint`, `tb_qms_quality_link`, `tb_qms_recall*` |
| DLV | Alokasi, DO, pengiriman parsial | `tb_dlv_order*`, `tb_dlv_pick`, `tb_prc_stock_reservation` |
| DLV | DO sebelum SO dan pengaitan belakangan | `tb_dlv_so_link`, `tb_dlv_order.link_status` |
| FIN | Invoice parsial, AR, AP, pembayaran, clearance | `tb_fin_sales_invoice*`, `tb_fin_ar_receipt*`, `tb_fin_supplier_bill*`, `tb_fin_ap_payment*`, `tb_fin_period` |
| FIN | Ekspor Excel atau CSV berpipa | `rf_doc_export_template`, `tb_doc_export`, `tb_doc_export_item` |
| HRIS | Karyawan, kontrak, organisasi, atasan langsung | `tb_hris_employee*`, `rf_hris_department`, `rf_hris_job_title`, `rf_hris_job_grade`, `tb_hris_employee_movement`, `tb_hris_delegation` |
| HRIS | Shift, hari libur, impor absensi | `rf_hris_shift`, `rf_hris_holiday`, `rf_hris_attendance_import_template`, `tb_hris_shift_roster`, `tb_hris_attendance_import`, `tb_hris_attendance_log`, `tb_hris_attendance_daily`, `tb_hris_attendance_correction` |
| HRIS | Cuti dan cuti bersama | `rf_hris_leave_type`, `tb_hris_leave_request`, `tb_hris_leave_ledger`, `tb_hris_leave_balance`, `tb_hris_mass_leave*` |
| HRIS | Lembur (dibayar lewat payroll) | `rf_hris_overtime_rule`, `tb_hris_overtime_request` |
| HRIS | Payroll, pinjaman | `rf_hris_payroll_*`, `rf_hris_bpjs_rule`, `tb_hris_salary_profile*`, `tb_hris_payroll_run`, `tb_hris_payroll_item*`, `tb_hris_employee_loan*` |
| HRIS | Pelatihan dan kualifikasi personel (syarat aksi) | `rf_hris_training_course`, `rf_hris_qualification`, `rf_hris_qualification_requirement`, `tb_hris_training_*`, `tb_hris_employee_qualification`, `tb_hris_qualification_denial` |
| HRIS | Sanksi dan terminasi | `tb_hris_sanction`, `tb_hris_termination*` |
| FIN | Pengeluaran operasional, kas kecil | `rf_fin_expense_category`, `rf_fin_petty_cash_fund`, `tb_fin_expense_claim*`, `tb_fin_petty_cash_transaction` |
| DOC | Penomoran, snapshot, PDF, cetak ulang, label, file | `rf_doc_type`, `tb_doc_sequence`, `tb_doc_*`, `tb_doc_file`, `tb_doc_label*` |
| ADM | Akun, izin, persetujuan independen, audit, retensi | `um_*`, `um_group_menu`, `tb_adm_document_approval`, `tb_adm_status_history`, `tb_adm_idempotency_key`, `rf_adm_retention_policy`, `tb_adm_legal_hold` |

## 7. Pemanfaatan komponen RyzCore

### 7.1 Dipakai apa adanya

`um_*` (akun, grup, menu, sesi), alur maker-checker `temp_*_pending`, parameter maintenance, `tb_notification` dan `tb_email_outbox`, `tb_audit_trail` dan `tb_log`, `rf_default_value`, `rf_files_upload_type`, `proc_seq` (hanya untuk keperluan framework).

### 7.2 Diperluas

| Komponen | Perluasan | Persetujuan |
|---|---|---|
| `IPermissionService` / `PermissionRules` | Membaca `um_group_menu` untuk aksi sensitif | Menyentuh framework: wajib gerbang bagian 3 AGENTS.md |
| `PermissionAction` | Tambahan nilai (`Post`, `Reverse`, `Adjust`, `Reprint`, `ManualEntry` pada M1) | Sama |
| Audit | Riwayat atomik kritis di database utama (`tb_adm_status_history`, ledger, keputusan mutu) | Pola baru, bukan perubahan audit bawaan |
| Hangfire | Pekerjaan baru (render PDF, ekspor, verifikasi proyeksi, retensi, pembersihan idempotency, peringatan kedaluwarsa) | Menambah job |

### 7.3 Master yang didaftarkan ke parameter maintenance

Kartu baru di `ParameterSeeder.Cards`, `ParameterEngineService.AllowedTables`, dan stored procedure `usp_parameter_sytem_save` dan `usp_parameter_sytem_approval`: `rf_prc_uom`, `rf_prc_uom_conversion`, `rf_prc_storage_condition`, `rf_sls_brand`, `rf_prc_supplier`, `rf_fin_payment_term`, `rf_fin_currency`, `rf_fin_tax_code`, `rf_prc_plant`, `rf_prc_warehouse`, `rf_prc_location`, `rf_mfg_equipment`, `rf_mfg_wip_compatibility`, `rf_prc_receiving_check`, `rf_mfg_line_clearance_check`, `rf_qms_test_parameter`, `rf_qms_test_method`, `rf_qms_sampling_plan`, `rf_qms_batch_review_check`, `rf_qms_deviation_class`, `rf_qms_complaint_category`, `rf_fin_bank_account`, `rf_adm_reason_code`, `rf_adm_setting`, `rf_sls_price_list`, `rf_doc_type`, `rf_adm_approval_rule`, `rf_adm_retention_policy`, `rf_doc_label_template`, `rf_doc_export_template`, `rf_fin_expense_category`, `rf_fin_petty_cash_fund`, serta master HRIS: `rf_hris_department`, `rf_hris_job_title`, `rf_hris_job_grade`, `rf_hris_employment_status`, `rf_hris_shift`, `rf_hris_holiday`, `rf_hris_leave_type`, `rf_hris_payroll_component`, `rf_hris_payroll_group`, `rf_hris_payroll_group_component`, `rf_hris_bpjs_rule`, `rf_hris_payroll_cutoff`, `rf_hris_loan_category`, `rf_hris_training_course`, `rf_hris_qualification`, `rf_hris_qualification_requirement`, `rf_hris_overtime_rule`, `rf_hris_attendance_import_template`, `rf_hris_sanction_type`, `rf_hris_termination_type`.

Pengecualian halaman khusus (usulan, TQ-02): `rf_sls_customer` (+ alamat), `rf_prc_item` (+ konversi satuan dan bidang bersyarat). Dukungan **kunci komposit** pada Parameter Engine belum dipastikan; semua `rf_*` di atas memakai kunci tunggal (`*_code`) untuk menghindarinya.

### 7.4 Layanan dan stored procedure yang akan diusulkan

| Layanan | Tanggung jawab |
|---|---|
| `StockPostingService` | Posting ledger, saldo, reservasi, idempotency (2.8) |
| `DocumentNumberService` | Alokasi nomor (4.1) |
| `DocumentIssueService` | Penerbitan: snapshot, PDF (Playwright), penyimpanan, log cetak |
| `QualityDecisionService` | Transisi status mutu sah, pemisahan tugas, tanda tangan |
| `TraceabilityQueryService` | Kueri 5.2, simulasi recall |
| `DataExportService` | Ekspor Excel dan CSV berpipa dari `rf_doc_export_template` |
| `ProjectionVerifier` (job) | Membandingkan kolom (P) dengan sumber (2.5), termasuk saldo cuti dan sisa pinjaman |
| `LeavePostingService` | Posting buku besar cuti: urutan pengurangan, saldo tidak negatif, pembatalan, kedaluwarsa (4.8) |
| `AttendanceRecapService` | Menghitung ulang rekap harian dari log, shift, cuti, dan hari libur |
| `PayrollRunService` | Proses payroll: pratinjau, hitung, setujui, kunci rekap absensi, slip, ekspor |
| `QualificationService` | `Require(user, action, context)`: menolak aksi MFG dan QMS tanpa kualifikasi aktif, mencatat penolakan |
| `AttendanceImportService` | Validasi dan impor berkas absensi dengan templat pemetaan, idempoten per checksum berkas |

Daftar layar mengikuti pola `usp_v2_get_<entitas>_list` (paginasi di server) lewat query service; posting stok memakai kode C# dan pernyataan SQL berparameter, **bukan** dynamic SQL.

### 7.5 Penamaan menu dan izin

Pola `menu_unique`: `<MODUL>-<AREA>-<LST|MKR|APR>`, mis. `INV-STOCK-LST`, `QMS-DECISION-APR`. Menu keputusan penting (persetujuan QC dan QA) dipisah per grup (7.12b AGENTS.md). Penetapan daftar menu dan pemetaan grup dibahas di dokumen matriks izin.

## 8. Yang belum diverifikasi dan keputusan teknis terbuka

**Belum dilakukan.** Tidak ada build, migration, atau SQL yang dijalankan. Sintaks `CHECK`, indeks terfilter, trigger, `ISJSON`, dan kolom komputasi belum diuji pada SQL Server; versi SQL Server yang dipakai belum ditentukan (fitur-fitur ini membutuhkan SQL Server 2016 atau lebih baru).

| # | Hal | Keterangan |
|---|---|---|
| TQ-01 | Produk semi-solid | **Diputuskan:** tetap ada; `enum_physical_form` mendukung ketiganya |
| TQ-02 | Master kompleks (`rf_sls_customer`, `rf_prc_item`) | **Diputuskan:** halaman khusus diajukan sebagai pengecualian; dukungan kunci komposit Parameter Engine tetap diperiksa saat proposal |
| TQ-03 | Presisi harga satuan | **Diputuskan:** `(18,4)`; total tetap `(18,2)` |
| TQ-04 | `DateTime.Now` pada audit bawaan | **Diputuskan:** dibiarkan; kolom bisnis `*_at` memakai UTC |
| TQ-05 | Alur maker-checker `um_group_menu` | **Pekerjaan:** dibaca saat proposal M1 |
| TQ-06 | Volume ledger dan partisi, target waktu telusur | **Dijadwalkan:** diukur pada data realistis |
| TQ-07 | Palet campuran batch | **Diputuskan:** satu batch per palet |
| TQ-08 | Toleransi kelebihan kirim | **Diputuskan:** persen per customer, default 0 |
| TQ-09 | Konstruksi `balance_key` | **Teknis:** satu fungsi tunggal, panjang maksimum 300, kolasi biner |
| TQ-10 | Trigger dan migration EF | **Pekerjaan:** diuji pada database sekali pakai |
| TQ-11 | Ukuran snapshot JSON | **Dijadwalkan:** diukur pada data realistis |
| TQ-12 | Skema Hangfire | **Diputuskan:** skema bawaan di database utama |
| TQ-13 | Data sensitif karyawan | **Diputuskan:** enkripsi database dan masking di aplikasi, tanpa enkripsi kolom |
| TQ-14 | Nama tabel akun pengguna RyzCore | **Pekerjaan:** dikonfirmasi saat proposal |
| TQ-15 | Presisi prorata gaji | **Diputuskan:** `decimal(9,6)`; pembulatan `UNT-007` |
| TQ-16 | Cuti tumpang tindih | **Diputuskan:** ditegakkan layanan |
| TQ-17 | Rumus pajak penghasilan | **Diputuskan:** tidak dihitung (`HRS-009`) |
| TQ-18 | Awalan modul pada `rf_*` | **Disetujui** |
| TQ-19 | Dasar upah lembur | **Diputuskan:** nilai diisi HR dan Finance lewat menu (`rf_hris_overtime_rule`) |
| TQ-20 | `tb_hris_employee` di M2 | **Diputuskan:** kolom minimal, lainnya nullable, dilengkapi di M6 |
| TQ-21 | Format berkas absensi dari mesin | **Fase berikutnya:** templat dibuat saat contoh berkas tersedia |
| TQ-22 | Skala dan jaringan pabrik | **Diputuskan (K1, K2):** satu server di LAN pabrik; asumsi 1 pabrik, 3 lini, 25 pengguna serentak |
| TQ-23 | PO tanpa PR dan diskon | **Diputuskan (K5):** PO tanpa PR diizinkan dengan alasan dan persetujuan (`PRC.ALLOW_PO_WITHOUT_PR`); tanpa diskon |

**Dokumen lain yang sudah diperbarui:**

- **PRD:** `FR-FIN-040` s.d. `FR-FIN-045` menjadi ekspor berkas; modul pendukung menjadi **HRIS** (7.7 dengan `FR-HRIS-*`), alur SDM `H01`–`H07` (4.6), pengeluaran operasional di FIN (`FR-FIN-050` s.d. `052`), milestone, risiko, dan pertanyaan Q-23 s.d. Q-27.
- **AGENTS.md v0.5:** penamaan `tb_<modul>_*` (`DB-001`–`DB-005`), 7.18 ekspor berkas, 7.19 aturan HRIS (`HRS-001`–`HRS-008`).

## 9. Lampiran: enumerasi dan seed

| Tabel | Nilai |
|---|---|
| `enum_quality_status` | `QUARANTINE` (Karantina), `PASSED` (Lolos), `HOLD`, `REJECTED` (Ditolak), `RELEASED` (Rilis) |
| `enum_quality_transition` | Pasangan `(from_status, to_status)` yang sah beserta `decision_type` dan aksi izin yang diperlukan: `QUARANTINE→PASSED/REJECTED/HOLD` (QC), `PASSED→HOLD` (QC atau QA), `HOLD→PASSED/REJECTED` (QA), `PASSED→RELEASED` untuk produk jadi (QA dengan tanda tangan). Menjadikan `QLT-001` berbasis data |
| `enum_ledger_txn_type` | `OPENING_BALANCE`, `GR_RECEIPT`, `GR_REVERSAL`, `TRANSFER_OUT`, `TRANSFER_IN`, `STATUS_OUT`, `STATUS_IN`, `ISSUE_TO_PRODUCTION`, `CONSUME_WEIGH`, `SAMPLE`, `PRODUCE_BULK`, `WIP_ISSUE`, `WIP_RETURN`, `PACK_CONSUME`, `FG_RECEIPT`, `DELIVERY`, `CUSTOMER_RETURN`, `SUPPLIER_RETURN`, `ADJUST_PLUS`, `ADJUST_MINUS`, `COUNT_ADJUST`, `DESTROY`, `SPLIT`, `MERGE`, `REVERSAL` |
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
| 0.1 | 24 Nov 2026 | Draf awal rancangan tabel: konvensi, ketertelusuran, pemetaan PRD, hal belum terverifikasi |
| 0.2 | 24 Nov 2026 | Penamaan tabel berawalan modul; modul HRIS dirinci dari logika Phoenix; pengeluaran operasional dipindah ke FIN; daftar TQ diperluas |
| 0.3 | 24 Nov 2026 | Keputusan HRIS: lembur dibayar lewat payroll, payroll catat dan ekspor, absensi impor berkas, kualifikasi menjadi syarat (HRIS minimal di M2); prefix `rf_*` disetujui |
| 0.4 | 24 Nov 2026 | Keputusan lanjutan: harga satuan `(18,4)`, saldo awal lewat ledger, bobot manual, nomor batch turunan, termin maklon, daftar harga, `rf_adm_setting`, impor karyawan; daftar TQ diperbarui |
| 0.5 | 24 Nov 2026 | Seluruh hal terbuka ditutup dengan keputusan sederhana (K1 s.d. K9, AGENTS.md 4.2); TQ-22 dan TQ-23 ditutup; rancangan formulir di `DOCUMENT_FORMS.md` |
