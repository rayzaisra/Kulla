
# PERMISSION MATRIX — Kulla ERP Manufacturing

> **Status: DRAFT v0.1** (2 Desember 2026). Usulan untuk ditinjau — **belum disetujui, belum di-seed.**
> Memenuhi kebutuhan yang dirujuk oleh: `TECH_DESIGN.md` §7.5 ("Penetapan daftar menu dan pemetaan grup dibahas di dokumen matriks izin"), `API_CONTRACT.md` §7 butir 1 ("Daftar menu dan pemetaan grup per endpoint"), `TASKS.md` P2-08, M1-C02, M1-C03, M1-G02.
> Sumber aturan: AGENTS.md 7.12/7.12b (aksi sensitif), SEC-002..006, WSP-002..006, ADM-001/ADM-004, PRD.md §3 (role awal).
> ⚠️ Nilai di dokumen ini adalah **usulan seed**. Implementasi baru dilakukan setelah usulan disetujui lewat gerbang bagian 3 AGENTS.md dan tanda tangan `PermissionService`/`RequireMenuAccess` diverifikasi (`BASELINE.md` §4).

---

## 1. Model izin (ringkasan — sudah diputuskan di AGENTS.md)

Tiga lapis, diperiksa **selalu di server** (`SEC-002`):

| Lapis | Mekanisme | Untuk | Sumber tabel |
|---|---|---|---|
| 1. Modul | Filter carousel Workspace | Siapa boleh **membuka modul** | `um_group_module` (baru, P2-06). Modul SET **tidak pernah** punya baris (`WSP-003`) — hanya `group_id = 00` |
| 2. Menu + 3 flag | `[RequireMenuAccess(PermissionAction.X, "MENU-UNIK")]` | CRUD biasa per halaman (Lihat / Tambah-Ubah / Hapus) | `um_menu` + `um_group_menu` bawaan RyzCore |
| 3. Aksi sensitif | Grant per (grup × menu × `action_code`), diperiksa `IPermissionService` | `Post`, `Reverse`, `Adjust`, `Reprint`, `ManualEntry` (M1); `Verify`, `ViewConfidential`, `Release`, `Sign` (menyusul) | Kolom **`action_code varchar(30)` pada `um_group_menu`** (keputusan sudah sinkron di AGENTS.md 7.12b, TECH_DESIGN §4.1, ERD), UQ `(group_id, menu_id, action_code)`; daftar aksi valid di `enum_permission_action` |

Notasi flag di dokumen ini: **V** = `can_view`, **AE** = `can_add_edit`, **D** = `can_delete`.
`SEC-001` tetap berlaku: aksi sensitif **tidak boleh** dilayani lewat flag `can_add_edit` saja.

**Pemisahan tugas (`SEC-003`)** ditegakkan di service dan `CHECK` constraint — matriks ini hanya menetapkan *siapa boleh apa*; larangan *orang sama* ditegakkan terpisah.

---

## 2. Katalog grup (usulan seed `um_group_app`)

| Kode grup | Nama | Departemen | Tipe utama | Catatan |
|---|---|---|---|---|
| `00` | Super Administrator | — | admin | Bawaan RyzCore. Tidak mem-bypass SoD & tanda tangan (`SEC-006`). **Satu-satunya grup dengan akses modul SET** (`WSP-003`) |
| `SLS-STAFF` | Sales Officer | Sales | maker | |
| `SLS-MGR` | Manajer Sales | Sales | approver | Penyetuju SO (seed `ADM-004`) |
| `PRC-STAFF` | Purchasing Officer | Procurement | maker | |
| `PRC-MGR` | Manajer Purchasing | Procurement | approver | Penyetuju PR & PO (seed `ADM-004`) |
| `PPIC-PLANNER` | Perencana Produksi | PPIC | maker | Usulan SPK, reservasi |
| `GUD-STAFF` | Staf Gudang | Gudang | maker | Penerimaan, transfer, `Adjust`, `Reprint` |
| `GUD-SUP` | Supervisor Gudang | Gudang | approver | Penyetuju penyesuaian stok (seed `ADM-004`); verifikasi kedua `Adjust` |
| `MFG-STAFF` | Operator Produksi | Produksi | maker | Timbang, mixing, filling, packing; `ManualEntry`, `Verify` |
| `MFG-SUP` | Supervisor Produksi | Produksi | approver | Penyetuju SPK (seed `ADM-004`); line clearance `Verify` |
| `QC-STAFF` | Analis QC | Quality | maker | Input hasil uji, sampling |
| `QC-SUP` | Supervisor QC | Quality | approver | Keputusan mutu bahan/WIP (`Release` grant QC, M3) |
| `QA-REV` | Reviewer QA | Quality | approver | Tinjauan catatan batch |
| `QA-MGR` | Manajer QA | Quality | approver | Rilis QA (`Release` + `Sign`, M3) |
| `DLV-STAFF` | Staf Logistik | Delivery | maker | `Post` DO |
| `FIN-AR` | Staf AR | Finance | maker | Invoice, penerimaan pembayaran |
| `FIN-AP` | Staf AP | Finance | maker | Tagihan pemasok, pembayaran |
| `FIN-MGR` | Manajer Finance | Finance | approver | Penyetuju invoice & pembayaran (seed `ADM-004`); `Reverse` |
| `HR-STAFF` | HR Officer | HR | maker | |
| `HR-PAYROLL` | Payroll Officer | HR | maker | `ViewConfidential` (M6) |
| `IT-ADMIN` | Admin Sistem | Administrasi | admin | Kelola akun, izin, parameter |
| `MGMT` | Direktur / Manajemen | Manajemen | read-only | Dashboard & laporan |
| `AUDITOR` | Auditor Internal | — | read-only | Baca audit trail, tidak menulis apa pun |

> Aturan penamaan: `<DEPT>-<PERAN>`, huruf besar, maksimal ±14 karakter, tidak bentrok dengan kode grup bawaan RyzCore. Nama final divalidasi terhadap `um_group` bawaan saat `BASELINE.md` §2 ditutup.

---

## 3. Pemetaan Modul → Grup (seed `um_group_module`) — untuk P2-08 / M1-C03

| Modul | Grup yang di-map (`WSP-002`) | Catatan |
|---|---|---|
| SLS | `SLS-STAFF`, `SLS-MGR`, `PPIC-PLANNER`, `FIN-AR`, `MGMT` | Finance baca untuk penagihan |
| PRC | `PRC-STAFF`, `PRC-MGR`, `PPIC-PLANNER`, `GUD-STAFF`, `GUD-SUP`, `QC-STAFF`, `QC-SUP`, `FIN-AP`, `MGMT` | QC mengelola status mutu stok; AP membaca penerimaan |
| MFG | `PPIC-PLANNER`, `MFG-STAFF`, `MFG-SUP`, `QC-STAFF`, `QA-REV`, `MGMT` | QA membaca catatan batch |
| QMS | `QC-STAFF`, `QC-SUP`, `QA-REV`, `QA-MGR`, `MFG-SUP`, `DLV-STAFF`, `MGMT` | Produksi & Delivery terkait IPC/hold/komplain |
| DLV | `DLV-STAFF`, `GUD-SUP`, `SLS-STAFF`, `QA-MGR`, `MGMT` | QA untuk hold & recall |
| FIN | `FIN-AR`, `FIN-AP`, `FIN-MGR`, `MGMT` | |
| HRIS | `HR-STAFF`, `HR-PAYROLL`, `MFG-SUP` (jadwal/lembur), `MGMT` | |
| DOC | **Semua grup operasional + `00`** | Mesin dokumen dipakai lintas modul |
| ADM | `IT-ADMIN`, `MGMT`, `AUDITOR` (baca) | Persetujuan, audit, retensi |
| **SET** | **TIDAK ADA BARIS** | Hanya `group_id = 00` via pengecualian eksklusif (`WSP-003`, `SEC-006`). Validator harus **menolak** insert `(grup manapun, SET)` ke `um_group_module` |

---

## 4. Registri menu M1 (seed `um_menu` + `um_group_menu`)

Konvensi `menu_unique`: `<MODUL>-<AREA>-<LST|MKR|APR>` (TECH_DESIGN §7.5). Setiap baris Kulla baru membawa `module_id` untuk filter sidebar (`WSP-006`). Menu bawaan RyzCore (`MNT-USER-LST`, `MNT-GROUP-LST`, `MNT-PARAM-MKR`, `MNT-PARAM-APR`, dan seterusnya) **tidak diubah**, hanya ditambah `module_id` (ADM/SET) dan tetap di-map ke `00`.

Master `rf_*` sederhana **tidak mendapat menu** (dikelola lewat Parameter Maintenance); hanya halaman khusus yang mendapat menu (`TQ-02`).

| menu_unique | Modul | Halaman / URL | Grup (flag) | Aksi sensitif (grant) |
|---|---|---|---|---|
| `ADM-ACTION-LST` | ADM | Pemetaan aksi per grup (M1-C02) | `IT-ADMIN` (V/AE/D) | — |
| `ADM-MODULE-MAP-LST` | ADM | Pemetaan Modul↔Grup untuk carousel (M1-C03) | `IT-ADMIN` (V/AE/D) | — |
| `PRC-ITEM-LST` | PRC | Master item `rf_prc_item` (M1-D03) | `PRC-STAFF` (V/AE), `PRC-MGR` (V + approval), `PPIC-PLANNER` (V), `GUD-STAFF` (V), `QC-STAFF` (V), `MGMT` (V) | — |
| `SLS-CUST-LST` | SLS | Master customer `rf_sls_customer` (M1-D05) | `SLS-STAFF` (V/AE), `SLS-MGR` (V + approval), `FIN-AR` (V), `MGMT` (V) | — |
| `PRC-STOCK-LST` | PRC | Saldo & kartu stok, baca saja (M1-E07) | `GUD-STAFF` (V), `GUD-SUP` (V), `PPIC-PLANNER` (V), `QC-STAFF` (V), `FIN-MGR` (V), `MGMT` (V) | — |
| `PRC-COUNT-LST` | PRC | Opname / stock count (M1-E06) | `GUD-STAFF` (V/AE), `GUD-SUP` (V + approval) | `Post` → `GUD-SUP`; `Adjust` → `GUD-STAFF` (butuh persetujuan kedua oleh `GUD-SUP`); `ManualEntry` → `GUD-STAFF` |
| `DOC-FILE-LST` | DOC | Unggah/unduh berkas (M1-F01/02) | Semua grup operasional (V/AE pada entitas miliknya) | — |
| `DOC-DOC-LST` | DOC | Dokumen terbit & cetak ulang (M1-F06) | Semua grup operasional (V) | `Post` (penerbitan) → grup maker per modul sumber; `Reprint` → `GUD-STAFF`, `DLV-STAFF`, `FIN-AR`, `FIN-AP` (selalu tercatat, `LBL-002`) |
| `DOC-LABEL-LST` | DOC | Cetak label QR 3 ukuran (M1-F07) | `GUD-STAFF` (V/AE), `MFG-STAFF` (V/AE), `DLV-STAFF` (V) | `Reprint` → `GUD-STAFF`, `MFG-STAFF` |
| `DOC-STATUS-LBL-LST` | DOC | Cetak stiker status mutu berwarna (`LBL-005`) | `QC-STAFF`, `QC-SUP`, `QA-MGR` (V/AE) | `Reprint` → `QC-STAFF` |
| `MNT-MENU-KULLA-LST` | ADM | Seeder/menu maintenance modul Kulla (M1-G02) | `IT-ADMIN` (V/AE/D) | — |

> `Reverse`, `Verify`, `ViewConfidential`, `Release`, `Sign` **belum di-grant di M1** — grant-nya dibuat saat menu modulnya ada (M2–M6), sesuai desain bertahap 7.12b.

---

## 5. Matriks aksi sensitif × grup (ringkas, M1)

| Aksi (`enum_permission_action`) | Menu | Grup di-grant | SoD yang ditegakkan service |
|---|---|---|---|
| `Post` | `PRC-COUNT-LST` | `GUD-SUP` | Pembuat count ≠ poster |
| `Post` | `DOC-DOC-LST` | (per modul sumber, diisi saat menu dokumen modul dibuat) | Pembuat ≠ penyetuju |
| `Adjust` | `PRC-COUNT-LST` | `GUD-STAFF` | **Selalu butuh persetujuan kedua** (7.12b) |
| `Reprint` | `DOC-DOC-LST`, `DOC-LABEL-LST`, `DOC-STATUS-LBL-LST` | lihat §4 | Selalu tercatat: siapa, kapan, alasan |
| `ManualEntry` | `PRC-COUNT-LST` | `GUD-STAFF` | Tercatat, beralasan (`LBL-004`) |

Grup `00` **tidak** otomatis punya grant aksi sensitif dari matriks ini; super-admin yang melakukan aksi sensitif tetap wajib punya grant dan tetap tunduk SoD (`SEC-006`).

---

## 6. Grup penyetuju per jenis dokumen (seed `rf_adm_approval_rule`, `ADM-004`)

| Jenis dokumen | Grup penyetuju default (1 tingkat) | Catatan |
|---|---|---|
| SO | `SLS-MGR` | |
| PR, PO | `PRC-MGR` | |
| SPK | `MFG-SUP` | ⚠️ `ADM-004` menulis "Manajer <departemen>", PRD memakai Supervisor Produksi — **perlu keputusan** (lihat §9) |
| Penyesuaian stok | `GUD-SUP` | Idem ⚠️ |
| Rilis QA | `QA-MGR` | + `Sign` (M3) |
| Invoice, pembayaran | `FIN-MGR` | |

Dokumen tanpa grup penyetuju **tidak dapat diajukan** (`ADM-001`). `Adjust` di luar aturan ini selalu butuh persetujuan kedua.

---

## 7. Pasangan pemisahan tugas (ditegakkan service + `CHECK`, bukan matriks menu)

Merujuk 7.12b dan PRD §3 — diperiksa pada dokumen yang sama:

| Pasangan | Fase |
|---|---|
| Pembuat ≠ penyetuju (semua dokumen) | M1 |
| Penimbang ≠ `Verify` | M2 |
| Produksi/filling ≠ `Release` | M3 |
| Approval QC ≠ Rilis QA (QC ≠ QA) | M2–M3 |
| `Adjust` selalu butuh persetujuan kedua | M1 |
| `Reverse` atas posting sendiri butuh persetujuan orang lain | M1 |

---

## 8. Lingkup data (`um_group_data_scope`) — placeholder

| Lingkup | Grup terdampak | Fase |
|---|---|---|
| Formula maklon (`MKL-003`, `SEC-004`) | Hanya grup terkait maklon | M2 |
| Data gaji (`HRS-005`, `ViewConfidential`) | `HR-PAYROLL`, `FIN-MGR` | M6 |
| Laporan per unit bisnis | `MGMT` semua; lainnya per plant | Ditinjau saat multi-plant |

Ditegakkan di **query service**, bukan UI (`SEC-004`).

---

## 9. Pertanyaan terbuka (perlu keputusan sebelum seed)

1. **Penyetuju SPK & penyesuaian stok:** `ADM-004` menyebut grup "Manajer <departemen>" tetapi PRD memakai Supervisor (SPK → Supervisor Produksi; penyesuaian → Supervisor Gudang). Gunakan Supervisor (usulan tabel §6) atau konsisten "Manajer"? Keputusannya adalah gunakan Kata "Supervisor". Pada ADM-004 memang dituliskan "Manajer", tapi secara definisi ini sederajat. Jadi Gunakan istilah kata "Supervisor" sesuai dengan PRD
3. **Klaim grup di JWT:** bagaimana `group_id = 00` dideteksi — klaim JWT, lookup DB, atau keduanya? Menunggu `BASELINE.md` §4.  Keputusannya adalah Tunggu hasil dari BASELINE.md
4. **Auditor internal:** dibutuhkan sejak M1 atau boleh dibuat saat audit pertama?  Keputusannya adalah seed sejak M1
5. **Modul DOC untuk semua grup operasional:** terlalu luas?   Keputusannya adalah semua grup operasional dapat mengakses DOC, tapi hanya DOC yang terkait dengan departemennya dan hak aksesnya, jadi grup xxx tidak bisa mengakses doc milik group yyy
6. **SoD lintas grup:** user dengan dua grup (mis. `GUD-STAFF` + `GUD-SUP`) berpotensi mem-bypass SoD.  Keputusannya adalah **satu user hanya boleh punya satu grup operasional**
7. **Dashboard modul** (`/{moduleCode}/dashboard`): tidak memerlukan baris `um_menu`, cukup `[RequireModuleAccess]`? Keputusannya adalah harus konsisten dengan `WORKSPACE_SPEC.md` §b.

---

## 10. Hubungan ke task & gerbang

| Konsumen | Yang diambil dari dokumen ini |
|---|---|
| P2-08 / P2-09 | Seed `um_group_module` (§3), pengecualian SET |
| M1-C02 | Seed `enum_permission_action`, kolom `action_code`, grant M1 (§5) |
| M1-C03 | Halaman pemetaan modul & aksi (menu `ADM-MODULE-MAP-LST`, `ADM-ACTION-LST`) |
| M1-C05 | Seed `rf_adm_approval_rule` (§6) |
| M1-G02 | Registri menu (§4) untuk MenuSeeder |
| M1-G05 / AGENTS 11.1 | Skenario izin uji kontrak (401/403/grant/SoD) |

**Gerbang:** seluruh seed di atas diimplementasikan lewat migration + seeder baru (tidak mengedit migration terpasang), setelah §9 dijawab dan usulan ini disetujui supervisor. Jika `BASELINE.md` §4 menemukan signature `PermissionService`/`RequireMenuAccess` yang berbeda dari asumsi, matriks ini direvisi **sebelum** M1-C02 dimulai.

## Riwayat revisi

| Versi | Tanggal | Catatan |
|---|---|---|
| 0.1 | 2026-12-02 | Draft awal: model 3 lapis, katalog grup, seed modul→grup, registri menu M1, grant aksi sensitif M1, aturan penyetuju default, pertanyaan terbuka |
