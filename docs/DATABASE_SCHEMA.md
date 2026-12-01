# Kulla ERP — Database Schema & ERD

> **Sumber:** [`docs/TECH_DESIGN.md`](docs/TECH_DESIGN.md), terutama bagian 2–6 dan inventaris tabel bagian 3.  
> **Status:** ERD konseptual dari rancangan **DRAFT v0.3**. Belum menjadi skema SQL, belum ada migration yang dijalankan, dan relasi belum diverifikasi di SQL Server.

Dokumen ini memetakan hubungan utama antartabel dan aliran data lintas modul. Tujuannya memperlihatkan keterkaitan domain, bukan menggantikan spesifikasi kolom lengkap di `TECH_DESIGN.md`.

> Untuk tampilan interaktif yang menyorot proyeksi saldo dan reservasi, lihat [ERD saldo stok](.archify/erd-kulla-stock-balance-20261127/kulla-stock-balance-erd.html). ERD interaktif itu hanya tampilan fokus; diagram lengkap lintas modul ada di dokumen ini.

## Cara membaca

- `||--o{` berarti satu baris induk dapat memiliki nol atau banyak baris anak.
- `||--o|` berarti hubungan opsional satu-ke-satu.
- `o|` menandai sisi yang opsional.
- Garis ERD menunjukkan FK yang disebut di rancangan. Kolom dasar dari `BaseEntity` / `BaseAuditEntity` tidak ditampilkan.
- Relasi polimorfik seperti `(entity_type, entity_id)` atau `(doc_type, doc_id)` ditampilkan dalam catatan, bukan sebagai FK biasa.
- Status mutu disimpan pada saldo/proyeksi, sedangkan perubahan status dicatat sebagai keputusan dan mutasi ledger. `tb_prc_stock_balance` adalah proyeksi, bukan tabel transaksi.

## Peta alur bisnis utama

```mermaid
flowchart LR
    PR[Purchase Request] --> PO[Purchase Order]
    PO --> GR[Goods Receipt]
    GR --> LOT[Lot bahan]
    LOT --> C[Wadah / drum]
    C --> LEDGER[Stock Ledger]
    LEDGER --> BAL[Stock Balance projection]
    C --> WEIGH[Penimbangan / konsumsi]
    WEIGH --> BATCH[Batch bulk / produk jadi]
    BATCH --> WIP[Drum WIP]
    WIP --> FILL[Filling dan packing]
    FILL --> FG[Batch produk jadi]
    FG --> QC[QC dan keputusan mutu]
    QC --> RELEASE[Rilis QA]
    RELEASE --> DO[Delivery Order]
    DO --> SO_LINK[Pengaitan ke Sales Order]
    DO --> INV[Sales Invoice]
    INV --> AR[AR Receipt dan alokasi]
```

`tb_prc_stock_ledger` mencatat pergerakan stok yang terjadi pada penerimaan, pemakaian, produksi, transfer, retur, dan pengiriman. Hubungan ke dokumen sumber pada ledger memakai referensi bertipe (`ref_doc_type`, `ref_doc_id`, `ref_line_id`), bukan satu FK ke semua tabel dokumen.

## 1. Fondasi, persetujuan, dokumen, dan ekspor

```mermaid
erDiagram
    um_group_app ||--o{ um_group_menu_action : grants
    um_menu ||--o{ um_group_menu_action : scopes
    enum_permission_action ||--o{ um_group_menu_action : action
    rf_doc_type ||--o{ rf_adm_approval_rule : approval_rules
    rf_doc_type ||--o{ tb_doc_sequence : numbering
    rf_doc_type ||--o{ rf_doc_template : templates
    rf_doc_type ||--o{ tb_doc_document : document_type
    rf_adm_approval_rule o|--o{ tb_adm_document_approval : applies_rule
    tb_adm_esignature o|--o{ tb_adm_document_approval : decision_signature
    rf_doc_template ||--o{ tb_doc_document : rendered_with
    tb_doc_file o|--o{ tb_doc_document : issued_file
    tb_doc_document ||--|| tb_doc_snapshot : frozen_content
    tb_doc_document ||--o{ tb_doc_print_log : print_history
    tb_doc_document o|--o{ tb_doc_document : supersedes
    rf_doc_export_template ||--o{ tb_doc_export : configures
    tb_doc_file ||--o{ tb_doc_export : export_file
    tb_doc_export ||--o{ tb_doc_export_item : contains
```

**Catatan relasi:**

- `tb_adm_document_approval` dan `tb_doc_document` menunjuk dokumen sumber melalui pasangan tipe dan ID (`doc_type_code`, `doc_id` atau `source_entity_type`, `source_entity_id`). Relasi lintas jenis ini polimorfik.
- `tb_doc_export_item` menunjuk dokumen yang diekspor dengan `entity_type` dan `entity_id`, sehingga tidak memiliki satu FK tetap ke semua modul.
- `tb_adm_status_history` dan `tb_adm_legal_hold` juga memakai referensi entitas bertipe.
- `tb_adm_idempotency_key` mengikat satu aksi/request ke hasilnya; ia bukan pengganti FK dokumen bisnis.

## 2. Master data, pengadaan, gudang, dan persediaan

```mermaid
erDiagram
    rf_prc_plant ||--o{ rf_prc_warehouse : contains
    rf_prc_warehouse ||--o{ rf_prc_location : contains
    rf_prc_location o|--o{ rf_prc_location : parent_location
    rf_prc_uom ||--o{ rf_prc_item : base_unit
    rf_prc_storage_condition o|--o{ rf_prc_item : storage_rule
    rf_prc_item ||--o| rf_prc_item_fg : finished_good_details
    rf_sls_brand ||--o{ rf_prc_item_fg : branded_as
    rf_prc_item ||--o{ tb_prc_purchase_request_line : requested_item
    tb_prc_purchase_request ||--|{ tb_prc_purchase_request_line : has_lines
    rf_prc_supplier ||--o{ tb_prc_purchase_order : supplies
    tb_prc_purchase_order ||--|{ tb_prc_purchase_order_line : has_lines
    rf_prc_item ||--o{ tb_prc_purchase_order_line : ordered_item
    tb_prc_purchase_request_line ||--o{ tb_prc_po_line_pr_line : allocated_to
    tb_prc_purchase_order_line ||--o{ tb_prc_po_line_pr_line : fulfills
    rf_prc_supplier ||--o{ tb_prc_goods_receipt : received_from
    rf_prc_supplier ||--o{ tb_prc_lot : lot_supplier
    tb_prc_purchase_order o|--o{ tb_prc_goods_receipt : may_reference
    tb_prc_goods_receipt ||--|{ tb_prc_goods_receipt_line : has_lines
    tb_prc_purchase_order_line o|--o{ tb_prc_goods_receipt_line : received_against
    rf_prc_item ||--o{ tb_prc_goods_receipt_line : received_item
    tb_prc_goods_receipt_line ||--o{ tb_prc_goods_receipt_inspection : inspected_by_checks
    tb_prc_goods_receipt_line o|--o| tb_prc_lot : creates_lot
    tb_prc_lot ||--o{ tb_prc_container : packed_into
    rf_prc_item ||--o{ tb_prc_lot : lot_of_item
    rf_prc_location ||--o{ tb_prc_stock_ledger : movement_location
    rf_prc_item ||--o{ tb_prc_stock_ledger : item_movement
    tb_prc_lot o|--o{ tb_prc_stock_ledger : lot_movement
    tb_prc_container o|--o{ tb_prc_stock_ledger : container_movement
    tb_prc_container o|--o{ tb_prc_container : split_or_merge_parent
    tb_prc_stock_balance ||--o{ tb_prc_stock_reservation : reserved_balance
```

**Persediaan dan alur penerimaan:**

1. PR/PO/baris penerimaan merekam kebutuhan dan barang yang diterima. `tb_prc_po_line_pr_line` menjadi jembatan many-to-many antara baris PR dan PO.
2. Saat penerimaan diposting, baris penerimaan dapat membentuk `tb_prc_lot`; isi fisik disimpan per `tb_prc_container`.
3. Penerimaan masuk ke lokasi karantina. Keputusan QC mengubah status lewat `tb_qms_quality_decision` dan transaksi ledger terkait.
4. Setiap mutasi stok masuk sebagai baris baru di `tb_prc_stock_ledger`. `tb_prc_stock_balance` menyimpan proyeksi saldo per `balance_key`, bukan salinan detail dokumen.
5. `tb_prc_stock_reservation` mengikat alokasi ke `balance_id`; `ref_type`/`ref_id` menunjukkan pemilik reservasi seperti SPK atau DO.

Dokumen transfer, adjustment, stock count, disposal, dan supplier return memiliki header/baris sendiri. Baris yang diposting mereferensikan saldo/wadah dan menghasilkan ledger; saldo tidak disimpan langsung pada dokumen-dokumen tersebut.

## 3. Formula, produksi, batch, dan ketertelusuran

```mermaid
erDiagram
    rf_prc_item ||--o{ tb_mfg_formula : bulk_item
    tb_mfg_formula ||--|{ tb_mfg_formula_version : versions
    tb_mfg_formula_version ||--o{ tb_mfg_formula_ingredient : ingredients
    rf_prc_item ||--o{ tb_mfg_formula_ingredient : ingredient_item
    tb_mfg_formula_version ||--o{ tb_mfg_formula_process_step : process_steps
    tb_mfg_formula_version ||--o{ tb_mfg_formula_version_spec : references_specs
    tb_qms_specification_version ||--o{ tb_mfg_formula_version_spec : used_by_formula
    rf_prc_item ||--o{ tb_mfg_bom_version : finished_good
    tb_mfg_bom_version ||--o{ tb_mfg_bom_component : components
    rf_prc_item ||--o{ tb_mfg_bom_component : packaging_item
    tb_mfg_formula_version o|--o{ tb_mfg_production_order : locked_formula
    tb_mfg_bom_version o|--o{ tb_mfg_production_order : locked_bom
    rf_prc_plant ||--o{ tb_mfg_production_order : production_site
    tb_mfg_production_order ||--o{ tb_mfg_production_order_material : planned_materials
    rf_prc_item ||--o{ tb_mfg_production_order_material : material_item
    tb_mfg_production_order ||--o{ tb_mfg_line_clearance : clearances
    tb_mfg_line_clearance ||--o{ tb_mfg_line_clearance_item : checklist
    tb_mfg_production_order ||--o{ tb_mfg_weighing_record : weighing
    tb_mfg_production_order_material ||--o{ tb_mfg_weighing_record : measured_line
    tb_prc_container ||--o{ tb_mfg_weighing_record : source_container
    tb_mfg_production_order ||--o| tb_mfg_production_output : output
    tb_mfg_batch ||--o{ tb_mfg_batch_consumption : consumed_by
    tb_mfg_batch ||--o{ tb_mfg_batch_consumption : source_batch
    tb_prc_lot ||--o{ tb_mfg_batch_consumption : source_lot
    tb_prc_container ||--o{ tb_mfg_batch_consumption : source_container
    tb_prc_stock_ledger ||--o{ tb_mfg_batch_consumption : posted_movement
    tb_mfg_batch ||--o{ tb_mfg_batch_relation : parent_batch
    tb_mfg_batch ||--o{ tb_mfg_batch_relation : child_batch
    tb_mfg_batch ||--o{ tb_prc_container : batch_container
    tb_mfg_batch ||--o{ tb_mfg_pallet : packed_batch
    tb_mfg_batch ||--o{ tb_mfg_carton : carton_batch
    tb_mfg_pallet o|--o{ tb_mfg_carton : groups_cartons
    tb_mfg_production_order ||--o{ tb_mfg_stage_reconciliation : stage_totals
```

**Tepi ketertelusuran utama:** `tb_mfg_batch_consumption` menghubungkan batch pemakai ke sumbernya (lot atau batch), wadah sumber, dan baris ledger. `tb_mfg_batch_relation` menyimpan relasi batch induk/anak untuk split, merge, dan rework. Kombinasi ini memungkinkan penelusuran maju dan mundur tanpa menyimpulkan pemakaian dari dokumen saja.

`tb_mfg_production_order` mengunci versi formula/BOM tertentu. Baris material, penimbangan, langkah proses, output, filling, packing, dan rekonsiliasi mengikuti SPK tersebut. Hubungan ke `tb_sls_order_line` bersifat opsional karena SPK tidak selalu berasal dari Sales Order.

## 4. Quality Management (QMS)

```mermaid
erDiagram
    tb_qms_specification ||--|{ tb_qms_specification_version : versions
    tb_qms_specification_version ||--o{ tb_qms_specification_parameter : limits
    rf_qms_test_parameter ||--o{ tb_qms_specification_parameter : parameter
    rf_qms_test_method o|--o{ tb_qms_specification_parameter : method
    tb_qms_qc_sample o|--o{ tb_qms_qc_inspection : inspected_sample
    tb_qms_specification_version ||--o{ tb_qms_qc_inspection : tested_against
    tb_qms_qc_inspection ||--o{ tb_qms_qc_result : results
    tb_qms_specification_parameter ||--o{ tb_qms_qc_result : result_for
    tb_qms_qc_inspection ||--o{ tb_qms_oos_investigation : investigated
    tb_qms_qc_result ||--o{ tb_qms_oos_investigation : out_of_spec
    tb_mfg_batch ||--o{ tb_qms_batch_review : reviewed_batch
    tb_qms_batch_review ||--o{ tb_qms_batch_review_item : checklist
    tb_doc_document o|--o{ tb_qms_batch_review : batch_record
    tb_qms_quality_decision o|--o{ tb_qms_batch_review : release_decision
    tb_qms_qc_inspection o|--o{ tb_qms_quality_decision : decision_basis
    tb_mfg_batch o|--o{ tb_qms_quality_decision : batch_status
    tb_prc_lot o|--o{ tb_qms_quality_decision : lot_status
    tb_prc_container o|--o{ tb_qms_quality_decision : container_status
    tb_mfg_production_order o|--o{ tb_qms_deviation : affected_order
    tb_mfg_batch o|--o{ tb_qms_deviation : affected_batch
    tb_qms_deviation ||--o{ tb_qms_deviation_impact : impact_snapshot
    tb_qms_capa ||--o{ tb_qms_capa_action : corrective_actions
    tb_qms_capa ||--o{ tb_qms_capa_effectiveness_check : effectiveness_checks
    tb_qms_recall ||--o{ tb_qms_recall_item : traced_items
    tb_sls_customer ||--o{ tb_qms_complaint : reports
```

`tb_qms_quality_decision` adalah catatan immutable bagi keputusan mutu; perubahan status stok juga menghasilkan baris ledger. `tb_qms_quality_link` menghubungkan deviasi, CAPA, komplain, dan recall secara polimorfik menggunakan `from_type/from_id` dan `to_type/to_id`. Dampak deviasi dan item recall menyimpan hasil ketertelusuran sebagai snapshot.

## 5. Sales, Delivery, dan Finance operasional

```mermaid
erDiagram
    rf_sls_customer ||--o{ rf_sls_customer_address : addresses
    rf_sls_customer ||--o{ tb_sls_order : places
    rf_sls_customer_address o|--o{ tb_sls_order : ship_to
    tb_sls_order ||--|{ tb_sls_order_line : lines
    rf_prc_item ||--o{ tb_sls_order_line : ordered_product
    tb_sls_order_line ||--o{ tb_sls_order_toll_material : customer_materials
    rf_sls_customer ||--o{ tb_dlv_order : receives
    tb_dlv_order ||--|{ tb_dlv_order_line : lines
    rf_prc_item ||--o{ tb_dlv_order_line : shipped_product
    tb_mfg_batch ||--o{ tb_dlv_order_line : released_batch
    tb_dlv_order_line ||--o{ tb_dlv_so_link : linked_delivery
    tb_sls_order_line ||--o{ tb_dlv_so_link : linked_order
    tb_dlv_order_line ||--o{ tb_dlv_pick : picked_units
    tb_mfg_pallet o|--o{ tb_dlv_pick : picked_pallet
    tb_mfg_carton o|--o{ tb_dlv_pick : picked_carton
    tb_dlv_order ||--o{ tb_dlv_return : returned_against
    tb_dlv_return ||--o{ tb_dlv_return_line : return_lines
    tb_fin_period ||--o{ tb_fin_sales_invoice : posting_period
    tb_dlv_order_line o|--o{ tb_fin_sales_invoice_line : billed_delivery
    tb_sls_order_line o|--o{ tb_fin_sales_invoice_line : billed_order_line
    tb_fin_sales_invoice ||--o{ tb_fin_sales_invoice_line : lines
    tb_fin_sales_invoice ||--o{ tb_fin_ar_receipt_allocation : receipt_allocations
    tb_fin_ar_receipt ||--o{ tb_fin_ar_receipt_allocation : allocates_receipt
    rf_prc_supplier ||--o{ tb_fin_supplier_bill : billed_by_supplier
    tb_fin_supplier_bill ||--o{ tb_fin_supplier_bill_line : bill_lines
    tb_prc_purchase_order o|--o{ tb_fin_supplier_bill : three_way_match_po
    tb_fin_supplier_bill ||--o{ tb_fin_ap_payment_allocation : payment_allocations
    tb_fin_ap_payment ||--o{ tb_fin_ap_payment_allocation : allocates_payment
```

`tb_dlv_so_link` hanya mengaitkan kuantitas DO dan SO. Rancangan secara eksplisit menyatakan tabel ini **tidak** menulis ledger dan tidak membuat mutasi stok kedua. Invoice parsial merujuk baris DO/SO; penerimaan AR dan pembayaran AP memakai tabel alokasi agar satu pembayaran dapat dibagi ke beberapa invoice/bill.

## 6. HRIS

```mermaid
erDiagram
    rf_hris_department ||--o{ tb_hris_employee : department
    rf_hris_job_title ||--o{ tb_hris_employee : job_title
    rf_hris_job_grade ||--o{ tb_hris_employee : grade
    rf_hris_employment_status ||--o{ tb_hris_employee : employment_status
    rf_hris_shift o|--o{ tb_hris_employee : default_shift
    tb_hris_employee o|--o{ tb_hris_employee : supervisor
    tb_hris_employee ||--o{ tb_hris_employee_contract : contracts
    tb_hris_employee ||--o{ tb_hris_employee_family : family
    tb_hris_employee ||--o{ tb_hris_shift_roster : roster
    rf_hris_shift ||--o{ tb_hris_shift_roster : assigned_shift
    rf_hris_attendance_import_template ||--o{ tb_hris_attendance_import : template
    tb_hris_attendance_import ||--o{ tb_hris_attendance_log : imported_logs
    tb_hris_employee ||--o{ tb_hris_attendance_log : punches
    tb_hris_employee ||--o{ tb_hris_attendance_daily : daily_summary
    tb_hris_employee ||--o{ tb_hris_leave_request : requests_leave
    rf_hris_leave_type ||--o{ tb_hris_leave_request : leave_type
    tb_hris_employee ||--o{ tb_hris_leave_ledger : leave_transactions
    tb_hris_employee ||--o{ tb_hris_overtime_request : requests_overtime
    tb_mfg_production_order o|--o{ tb_hris_overtime_request : related_spk
    tb_fin_period ||--o{ tb_hris_payroll_run : payroll_period
    tb_hris_payroll_run ||--o{ tb_hris_payroll_item : employees_in_run
    tb_hris_employee ||--o{ tb_hris_payroll_item : payroll_history
    tb_hris_payroll_item ||--o{ tb_hris_payroll_item_line : components
    tb_hris_overtime_request o|--o| tb_hris_payroll_item_line : paid_once
    tb_hris_employee ||--o{ tb_hris_salary_profile : salary_versions
    tb_hris_salary_profile ||--o{ tb_hris_salary_profile_component : salary_components
    rf_hris_payroll_component ||--o{ tb_hris_salary_profile_component : component
    tb_hris_employee ||--o{ tb_hris_employee_loan : loans
    tb_hris_employee_loan ||--o{ tb_hris_employee_loan_schedule : installments
    tb_hris_training_session ||--o{ tb_hris_training_attendance : attendees
    tb_hris_employee ||--o{ tb_hris_training_attendance : training_record
    rf_hris_qualification ||--o{ tb_hris_employee_qualification : qualification
    tb_hris_employee ||--o{ tb_hris_employee_qualification : holds
    rf_hris_qualification ||--o{ rf_hris_qualification_requirement : required_qualification
```

**Catatan HRIS:**

- `tb_hris_attendance_daily` adalah proyeksi dari log, shift, cuti, dan hari libur. `tb_hris_attendance_log` bersifat immutable; impor disimpan pada `tb_hris_attendance_import` dengan checksum.
- `tb_hris_attendance_import.imported_by` adalah identitas pengguna, bukan FK karyawan; karena itu tidak digambarkan sebagai hubungan ke `tb_hris_employee`.
- Buku besar `tb_hris_leave_ledger` adalah sumber pergerakan cuti, sedangkan `tb_hris_leave_balance` adalah proyeksi per karyawan/jenis/tahun. Relasi konseptualnya melalui kunci saldo, tidak dijelaskan sebagai FK langsung pada tabel ledger.
- `tb_hris_overtime_request.payroll_item_line_id` membatasi pembayaran lembur agar satu permintaan dibayar tepat sekali.
- `rf_hris_qualification_requirement` memetakan aksi produksi/mutu ke kualifikasi. Pemeriksaan wajib terjadi di server; penolakan dicatat di `tb_hris_qualification_denial`.
- `tb_hris_payroll_run.period_code` merujuk `tb_fin_period`; hasil payroll berisi baris komponen agar komponen manual/impor (termasuk pajak) dapat dicatat dan diekspor tanpa perhitungan pajak.

## 7. Relasi yang bersifat polimorfik atau proyeksi

| Area | Bentuk relasi | Cara membaca |
|---|---|---|
| Persetujuan dokumen | `doc_type_code + doc_id` | Persetujuan dapat menunjuk banyak tabel transaksi; tidak ada satu FK generik ke semua dokumen. |
| Riwayat status/legal hold | `entity_type + entity_id` | Referensi bertipe ke entitas bisnis. |
| Dokumen terbit | `source_entity_type + source_entity_id` | Registry dokumen menunjuk sumber, sedangkan snapshot dan file mempunyai FK khusus. |
| Export item | `entity_type + entity_id` | Menandai dokumen sumber yang diekspor. |
| Ledger | `ref_doc_type + ref_doc_id + ref_line_id` | Menghubungkan mutasi ke transaksi sumber; koreksi memakai `reverses_ledger_id`. |
| Saldo stok | `balance_key` | Proyeksi pada kombinasi item/lot/batch/container/location/status/owner; bukan FK ke satu header transaksi. |
| Batch consumption | `batch_id` + salah satu `source_lot_id` / `source_batch_id` | Tepi utama penelusuran bahan/WIP. `ledger_id` mengikat mutasi stoknya. |
| Quality link | `from_type/from_id + to_type/to_id` | Menghubungkan deviasi, CAPA, komplain, dan recall secara fleksibel. |
| Payroll/leave projections | kunci bisnis (run/employee; employee/type/year) | Saldo dan total adalah proyeksi dari baris transaksi/ledger, bukan input bebas. |

## 8. Catatan cakupan dan keputusan terbuka

- Nama dan kolom mengikuti rancangan di `TECH_DESIGN.md`; tabel referensi RyzCore (`um_*`, `enum_*`, audit/log) hanya ditampilkan saat diperlukan untuk menjelaskan hubungan Kulla.
- Beberapa tabel pendukung diringkas dalam diagram. Daftar inventaris lengkap per milestone ada di `TECH_DESIGN.md` bagian 3.1–3.2, dan definisi kolom ada di bagian 4.
- Relasi opsional, pemetaan polimorfik, FK ke master eksternal, serta tabel berbasis proyeksi perlu dikonfirmasi saat entity dan migration dibuat.
- ERD ini belum menyelesaikan keputusan terbuka di `TECH_DESIGN.md` bagian 8, termasuk bentuk produk semi-solid, harga, kolom audit UTC, volume ledger, palet campuran batch, dan relasi yang masih berupa asumsi.

