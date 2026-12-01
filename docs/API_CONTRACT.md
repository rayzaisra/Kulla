# API_CONTRACT — Kulla ERP Manufacturing

> Status: **DRAFT v0.1** (24 Nov 2026) — kontrak API untuk ditinjau technical supervisor.
> Dasar: `FRAMEWORK-REFERENCE.md` bagian 8 dan skill `ryzcore-skill` (`api.md`, `backend-api-style.md`), AGENTS.md v0.8, `TECH_DESIGN.md` v0.5, PRD v0.4.
> Cakupan: **kontrak** (konvensi, amplop, izin, kesalahan, katalog endpoint, contoh). Belum ada kode controller. Perubahan yang menyentuh kode framework tercantum di bagian 8 dan harus melalui gerbang bagian 3 AGENTS.md.

## 1. Prinsip

1. **Seragam:** semua endpoint memakai amplop, paginasi, dan pola aksi RyzCore yang sama. Tidak ada bentuk respons khusus per modul.
2. **Aman secara bawaan:** setiap endpoint butuh autentikasi dan izin menu; aksi sensitif butuh izin aksi tambahan; pemisahan tugas dan kualifikasi diperiksa **di server**.
3. **Aman diulang:** setiap aksi yang mengubah stok atau uang membawa kunci idempotency, dan pengeditan bersamaan dikendalikan token versi.
4. **Tidak membocorkan model data:** hanya DTO, tidak pernah entity EF. Klien tidak pernah menentukan status, nomor, atau kolom audit.
5. **Aditif:** perubahan kontrak hanya menambah; perubahan yang memutus klien dibuat sebagai endpoint baru.

## 2. Konvensi umum

### 2.1 Penamaan controller dan route

Mengikuti framework: `[ApiController]`, `[Route("api/[controller]")]`, `[Authorize]`. Nama controller **berawalan kode modul** agar selaras dengan nama tabel (`DB-001`):

| Pola | Contoh controller | Route |
|---|---|---|
| `<Modul><Entitas>Controller` | `PrcPurchaseOrderController` | `api/PrcPurchaseOrder` |
| | `MfgWeighingController` | `api/MfgWeighing` |
| | `HrisLeaveRequestController` | `api/HrisLeaveRequest` |

Kode modul: `Adm`, `Doc`, `Prc`, `Mfg`, `Qms`, `Sls`, `Dlv`, `Fin`, `Hris`. Controller bawaan RyzCore (`Auth`, `User`, `Group`, `Menu`, `Parameter`, dan seterusnya) tidak diganti nama.

### 2.2 Pola aksi

Daftar memakai **`POST list`** dengan body (aturan framework). Aksi bisnis memakai **`POST {id}/{aksi}`**, bukan `PUT` bergaya status.

| Aksi | Metode dan route | Izin | Catatan |
|---|---|---|---|
| Daftar | `POST list` | `Load` | `KullaListRequestDto` (2.4); mengembalikan `PaginatedResponse` |
| Detail | `GET {id}` | `Load` | `NotFound` bila tidak ada atau di luar lingkup data |
| Buat | `POST` | `AddEdit` | Selalu berstatus Draft; server mengisi nomor dan audit |
| Ubah | `PUT {id}` | `AddEdit` | Hanya Draft; wajib `rowVersion` |
| Hapus | `DELETE {id}` | `Delete` | Hanya Draft dan master yang belum dirujuk; selain itu ditolak |
| Ajukan | `POST {id}/submit` | `AddEdit` | Gagal bila grup penyetuju belum ditetapkan (`ADM-001`) |
| Setujui, tolak | `POST {id}/approve`, `POST {id}/reject` | `Approve` pada menu `*-APR` | Pembuat tidak boleh menyetujui (`SEC-003`) |
| Batalkan | `POST {id}/cancel` | `AddEdit` | Alasan wajib |
| Posting | `POST {id}/post` | **`Post`** (sensitif) | `Idempotency-Key` wajib |
| Koreksi | `POST {id}/reverse` | **`Reverse`** (sensitif) | Alasan wajib; membuat transaksi balik |
| Lookup | `GET lookup` | `Load` | Hanya kode dan nama; tidak memuat data admin atau rahasia |

Aksi sensitif (`Post`, `Reverse`, `Adjust`, `Reprint`, `ManualEntry`, `Verify`, `ViewConfidential`, `Release`, `Sign`) diperiksa dari `um_group_menu_action` (AGENTS.md 7.12b), bukan tiga flag.

### 2.3 Amplop respons

Tidak berubah dari RyzCore dan **selalu dibuat lewat `ApiResponseFactory`** (`Success`, `Page`, `NotFound`, `Error`, `FromResult`). Penamaan properti dan huruf besar-kecil JSON tidak diubah.

```jsonc
// berhasil (transaksi)
{ "success": true, "message": "Penerimaan berhasil diposting.", "code": "00",
  "data": { "id": 101, "docNo": "GRN/2026/00101" }, "errors": null, "timestamp": "2026-11-28T07:30:12Z" }

// gagal
{ "success": false, "message": "Posting ditolak.", "code": "99", "data": null,
  "errors": [ { "field": "lines[0].containerCode", "message": "Wadah berstatus Karantina.", "code": "STK_STATUS_NOT_PASSED" } ],
  "timestamp": "2026-11-28T07:30:12Z" }

// daftar
{ "pagination": { "pageNumber": 1, "pageSize": 10, "totalCount": 42, "totalPages": 5 },
  "success": true, "message": "Data berhasil diambil.", "code": "00", "data": [ /* item */ ], "errors": null, "timestamp": "..." }
```

Kode amplop: `"00"` berhasil, `"98"` data tidak ditemukan, `"99"` gagal. **Kode kesalahan bisnis** ada di `errors[].code` (2.9), bukan di `code` amplop.

### 2.4 Paginasi, pencarian, dan filter

`DataTableRequestDto` bawaan: `PageNumber` (default 1), `PageSize` (default 10, **dibatasi 200 di server**), `SearchTerm`, `SortColumn`, `SortDirection` (`asc` atau `desc`).

Kulla memakai turunan `KullaListRequestDto : DataTableRequestDto` dengan tambahan:

| Properti | Tipe | Aturan |
|---|---|---|
| `Filters` | `Dictionary<string,string>` | Hanya kunci yang **diizinkan per endpoint** (daftar putih); kunci lain ditolak dengan 400 |
| `DateFrom`, `DateTo` | `DateOnly?` | Tanggal bisnis; `DateTo >= DateFrom` |

- **`SortColumn` divalidasi terhadap daftar putih** per endpoint, tidak pernah disambung ke SQL mentah.
- Filter status memakai kode (`APPROVED`), bukan teks tampilan.
- Setiap daftar menegakkan **lingkup data** pengguna (`um_group_data_scope`) di query service, bukan di UI.

### 2.5 Kode status HTTP

| Status | Dipakai untuk |
|---|---|
| 200 | Berhasil (termasuk daftar) |
| 400 | Validasi atau aturan bisnis gagal (`FromResult` gagal) |
| 401 | Belum login atau token tidak valid |
| 403 | Izin menu atau aksi tidak ada, atau lingkup data tidak sesuai |
| 404 | Data tidak ada (atau di luar lingkup data, agar keberadaannya tidak bocor) |
| 409 | Konflik versi (`rowVersion`), atau `Idempotency-Key` yang sama dengan isi berbeda |
| 413 | Berkas atau body melebihi batas |
| 429 | Terlalu banyak permintaan (rate limit) |
| 500 | Kesalahan tak terduga; dicatat lewat `IErrorLogService`, tanpa detail internal ke klien |

Status 401, 403, 409, 413, dan 429 tetap dibungkus amplop yang sama (`success=false`).

### 2.6 Autentikasi dan otorisasi

- **JWT access dan refresh**, sesi aktif diperiksa middleware (bawaan). `[AllowAnonymous]` hanya untuk login, refresh, lupa dan reset kata sandi, serta health.
- **Setiap aksi** memakai `[Authorize]` + `[RequireMenuAccess(PermissionAction.X, "MENU-UNIK")]`. Menu mengikuti pola `<MODUL>-<AREA>-<LST|MKR|APR>`; keputusan penting memakai menu terpisah (`QMS-DECISION-APR`).
- **Aksi sensitif:** `RequireMenuAccess` diperluas agar membaca `um_group_menu_action` untuk aksi bertanda sensitif. Grup `00` **tidak** melewati pemisahan tugas dan tanda tangan (`SEC-006`).
- **Pemisahan tugas** ditegakkan di service dan constraint database (`SEC-003`), bukan di controller.
- **Kualifikasi personel:** aksi MFG dan QMS yang tercantum di `rf_hris_qualification_requirement` memanggil `QualificationService.Require` sebelum diproses; penolakan berkode `QUAL_REQUIRED` dan tercatat (`HRS-010`).
- **Autentikasi ulang (step-up)** untuk tanda tangan elektronik: `POST api/Auth/reauth` memverifikasi kata sandi lalu mengembalikan `reauthToken` berumur pendek dan sekali pakai. Endpoint yang menandatangani (`Release`, `Sign`, keputusan mutu) menerima `reauthToken` di body (`ADM-003`).
- **Lingkup data:** formula dan data customer maklon, serta gaji, dibatasi `um_group_data_scope` dan `ViewConfidential`; diterapkan di query service.
- **Tidak ada endpoint lookup yang membuka data admin** (aturan framework).

### 2.7 Idempotency

Aksi yang mengubah stok, uang, atau saldo cuti **wajib** header `Idempotency-Key` (string acak 16–100 karakter yang dibuat klien per niat pengguna, bukan per percobaan).

| Kondisi | Hasil |
|---|---|
| Kunci baru | Diproses; hasil disimpan di `tb_adm_idempotency_key` |
| Kunci sama, isi sama, sudah sukses | Mengembalikan **hasil yang sama** (200) tanpa memproses ulang |
| Kunci sama, isi berbeda (`request_hash`) | 409, `IDEMPOTENCY_KEY_REUSED` |
| Kunci sama, masih berjalan (`IN_PROGRESS`) | 409, `IDEMPOTENCY_IN_PROGRESS`; klien mengulang setelah jeda |
| Header tidak ada pada aksi yang mewajibkannya | 400, `IDEMPOTENCY_KEY_REQUIRED` |

Jaminan akhirnya adalah constraint unik di database (`TRX-002`).

### 2.8 Konkurensi

Header dokumen yang diedit bersama membawa `rowVersion` (string Base64 dari `rowversion`). `PUT` dan aksi status wajib mengirimkannya kembali. Ketidakcocokan menghasilkan **409** dengan `errors[].code = "CONFLICT_ROWVERSION"` dan data terbaru tidak dikirim otomatis; klien memuat ulang. Stok **tidak** memakai token ini: pengurangan saldo atomik di database (`TRX-004`).

### 2.9 Validasi dan kode kesalahan bisnis

- Validasi bentuk (wajib, panjang, rentang, format) menghasilkan 400 dengan `errors[].field` (jalur seperti `lines[0].qty`) dan `errors[].message`.
- Aturan bisnis menambahkan `errors[].code` yang **stabil** (tidak diterjemahkan; pesan boleh diterjemahkan, `I18N-003`). Contoh:

| Kode | Arti | Aturan |
|---|---|---|
| `STK_INSUFFICIENT_BALANCE` | Saldo tidak cukup | `STK-004` |
| `STK_STATUS_NOT_PASSED` | Bahan atau WIP belum Lolos | `QLT-002` |
| `STK_EXPIRED` | Wadah kedaluwarsa atau melewati retest | `STK-007` |
| `WIP_INCOMPATIBLE` | WIP tidak kompatibel dengan merek atau produk | `WIP-003` |
| `WIP_HOLD_TIME_EXCEEDED` | Melewati batas simpan WIP | `WIP-006` |
| `QLT_INVALID_TRANSITION` | Transisi status mutu tidak sah | `QLT-001` |
| `QLT_OPEN_DEVIATION` | Masih ada deviasi terbuka | `FR-QMS-043` |
| `SOD_SAME_USER` | Pembuat dan penyetuju sama | `SEC-003` |
| `QUAL_REQUIRED` | Kualifikasi personel tidak aktif | `HRS-010` |
| `APPROVAL_NO_RULE` | Grup penyetuju belum ditetapkan | `ADM-001` |
| `REAUTH_REQUIRED` | Butuh autentikasi ulang | `ADM-003` |
| `DLV_NOT_RELEASED` | Batch belum Rilis QA | `DLV-005` |
| `DLV_OVER_TOLERANCE` | Melebihi toleransi kirim | `DLV-007` |
| `DLV_LINK_MISMATCH` | Pengaitan DO-SO tidak cocok (customer, produk, kuantitas) | `DLV-002` |
| `FIN_PERIOD_CLOSED` | Periode sudah ditutup | `FR-FIN-044` |
| `FIN_OVER_BILLING` | Penagihan melebihi kuantitas terkirim | `DLV-004` |
| `LEAVE_INSUFFICIENT_BALANCE` | Saldo cuti tidak cukup | `HRS-002` |
| `PAYROLL_LOCKED` | Payroll sudah disetujui | `HRS-003` |
| `FILE_TYPE_NOT_ALLOWED`, `FILE_TOO_LARGE` | Upload ditolak | `FIL-007` |
| `CONFLICT_ROWVERSION` | Data sudah berubah | 2.8 |
| `IDEMPOTENCY_*` | Lihat 2.7 | `TRX-002` |

Daftar ini bertambah mengikuti aturan baru; kode tidak pernah dipakai ulang untuk arti lain.

### 2.10 Berkas

| Aspek | Aturan |
|---|---|
| Unggah | `POST api/DocFile/upload` (`multipart/form-data`): `ownerEntityType`, `ownerEntityId`, `fileRole`, berkas. Tipe divalidasi dari **isi**, batas ukuran per `fileRole`, nama disimpan acak (`FIL-004`) |
| Status pindai | Berkas baru `PENDING`, dipakai setelah `CLEAN` (`FIL-007`) |
| Unduh | `GET api/DocFile/{id}/download` men-stream berkas **setelah** memeriksa izin terhadap entitas pemilik (`FIL-003`); tanpa URL statis publik; header `Content-Disposition` dan `X-Content-Type-Options: nosniff` |
| Checksum | SHA-256 diverifikasi saat unduh (`FIL-005`) |
| Dokumen terbit | Tidak dapat ditimpa atau dihapus (`FIL-006`) |

### 2.11 Operasi asinkron

Render PDF besar (catatan batch), ekspor, impor, dan perhitungan payroll berjalan sebagai job. Endpoint pemicu mengembalikan **202** dengan `data.jobId`; status lewat `GET api/DocJob/{jobId}` (`QUEUED`, `RUNNING`, `DONE`, `FAILED`, dan `resultRef`). Job idempoten (`INF-002`); pemicu yang sama dengan `Idempotency-Key` yang sama tidak menggandakan job. Dokumen kecil boleh sinkron dengan batas waktu.

### 2.12 Format data

| Hal | Aturan |
|---|---|
| Waktu | ISO 8601 **UTC** (`2026-11-28T07:30:12Z`); tanggal bisnis `yyyy-MM-dd` |
| Desimal | Angka JSON dari `decimal` server (kuantitas 4 desimal, harga satuan 4 desimal, uang 2 desimal, densitas 6 desimal); server tidak pernah memakai `double` untuk nilai bisnis. Bila ada klien non-.NET, ditinjau ulang untuk memakai string |
| ID | `long` untuk dokumen dan baris; kode string untuk master (`itemCode`) |
| Status | Kode string dari `enum_*` |
| Nama properti | camelCase (serialisasi bawaan), tidak mengubah kebijakan penamaan |
| Bidang tak dikenal | Diabaikan; **bidang yang tidak boleh diset klien** (status, nomor, audit, proyeksi) selalu dihitung server (mencegah mass-assignment) |

### 2.13 Keamanan tambahan

- **HTTPS** wajib; HSTS di produksi. CORS hanya `Cors:AllowedOrigins` (tanpa wildcard di produksi, `PRD-003`).
- **Rate limiting** bawaan (`IpRateLimiting`): login dan reauth diperketat; endpoint pemindaian dan lookup diberi batas lebih longgar.
- **Batas ukuran:** body JSON kecil (usulan 1 MB), unggah per `fileRole` (`FIL-007`).
- **Log:** `tb_log_activity` otomatis; **tidak** mencatat kata sandi, token, `reauthToken`, nomor identitas, atau gaji (`SEC-106`).
- **Respons no-store** untuk data rahasia (slip gaji, gaji).
- **Sumber daya per baris:** setiap `GET {id}` dan aksi memeriksa lingkup data (mencegah akses ke ID milik lingkup lain).
- **Pesan kesalahan** tidak membocorkan SQL, jalur berkas, atau trace; kesalahan tak terduga memakai pesan umum (`ApiExceptionMiddleware`).
- **Swagger** hanya di Development atau di belakang `Roles = "00"` di produksi.

### 2.14 Versi dan perubahan

Tidak ada awalan versi URL pada fase ini. Perubahan hanya menambah properti atau endpoint. Perubahan yang memutus klien dibuat sebagai controller atau aksi baru, dan yang lama ditandai usang di Swagger sebelum dihapus. Klien Blazor mendeserialisasi `ApiResponse<T>` dan `PaginatedResponse<T>`, sehingga perubahan bentuk amplop dilarang (aturan framework).

## 3. Katalog endpoint

**Singkatan pola standar (2.2):** `L` list, `D` detail, `C` buat, `U` ubah, `X` hapus, `S` ajukan, `A` setujui dan tolak, `K` batalkan, `P` posting, `R` koreksi. Kolom **Aksi khusus** memuat endpoint di luar pola standar. **Idem** berarti `Idempotency-Key` wajib. Menu mengikuti `<MODUL>-<AREA>-<LST|MKR|APR>`; daftar menu lengkap ada di matriks izin (dokumen turunan).

Master sederhana `rf_*` **tidak** punya controller sendiri: dikelola lewat endpoint parameter maintenance bawaan RyzCore. Pengecualian halaman khusus: `PrcItem` dan `SlsCustomer` (TQ-02).

### 3.1 Administrasi dan Dokumen

| Controller | Pola | Aksi khusus | Izin | Idem |
|---|---|---|---|---|
| `Auth` (bawaan) | — | **`POST reauth`**: kata sandi → `reauthToken` sekali pakai, 5 menit | `[Authorize]` | — |
| `AdmDocumentApproval` | — | `POST inbox` (tugas persetujuan milik pengguna); `GET {docType}/{docId}` (rantai persetujuan) | `Load` | — |
| `AdmStatusHistory` | `L` | Filter `entityType`, `entityId` | `Load` | — |
| `AdmLegalHold` | `L D C` | `POST {id}/release` | `AddEdit` | — |
| `GroupMenuAction` | — | `GET group/{groupId}`; `PUT group/{groupId}` (maker-checker) | Menu admin | — |
| `GroupDataScope` | — | `GET group/{groupId}`; `PUT group/{groupId}` (maker-checker) | Menu admin | — |
| `DocDocument` | `L D` | `POST preview` (PDF **DRAFT**, 202 bila besar); `POST issue` (`docTypeCode`, `entityType`, `entityId`: snapshot, PDF, nomor); `GET {id}/file`; `POST {id}/reprint` (alasan) | `Load`, `AddEdit`, **`Reprint`** | `issue` |
| `DocFile` | — | `POST upload`; `GET {id}`; `GET {id}/download`; `DELETE {id}` (hanya sebelum terbit) | `AddEdit` | — |
| `DocLabel` | `L` | `GET by-code/{labelCode}`; `POST generate`; `POST {id}/print`; `POST {id}/reprint`; `POST {id}/void`; `POST status-sticker` | `AddEdit`, **`Reprint`** | `generate` |
| `DocExport` | `L D` | `POST generate` (202); `GET {id}/download`; `POST {id}/finalize`; `POST {id}/cancel` | `AddEdit` | `generate` |
| `DocJob` | — | `GET {jobId}` | `Load` | — |
| `DocReport` | — | `POST run` (`reportCode`, filter; data atau job Excel/PDF) | `Load` | — |

### 3.2 Procurement, gudang, dan stok (PRC)

| Controller | Pola | Aksi khusus | Izin | Idem |
|---|---|---|---|---|
| `PrcItem` | `L D C U X S A` | `GET {code}/conversions`; `PUT {code}/conversions` | `PRC-ITEM-*` | — |
| `PrcPurchaseRequest` | `L D C U X S A K` | — | `PRC-PR-*` | — |
| `PrcPurchaseOrder` | `L D C U X S A K` | `POST {id}/revise` (versi baru + snapshot) | `PRC-PO-*` | — |
| `PrcGoodsReceipt` | `L D C U X K P R` | `PUT {id}/inspection`; `POST {id}/post` membuat lot, wadah berlabel, ledger `GR_RECEIPT`, status `QUARANTINE` | **`Post`**, **`Reverse`** | `post` |
| `PrcLot` | `L D` | `GET {id}/containers`; `GET {id}/trace` | `Load` | — |
| `PrcContainer` | `L D` | `GET by-label/{labelCode}` | `Load` | — |
| `PrcStockBalance` | `L` | `POST by-item`; `POST fefo` (saran urutan pengeluaran) | `Load` | — |
| `PrcStockLedger` | `L` | `POST card` (kartu stok per lot atau wadah) | `Load` | — |
| `PrcStockReservation` | `L` | `POST reserve` (manual, alasan); `POST {id}/release` | `AddEdit` | `reserve` |
| `PrcStockTransfer` | `L D C K P` | `POST {id}/post` | **`Post`** | `post` |
| `PrcStockAdjustment` | `L D C S A K R` | `POST {id}/post` setelah persetujuan kedua | **`Adjust`**, **`Reverse`** | `post` |
| `PrcStockCount` | `L D C K` | `PUT {id}/lines`; `POST {id}/post` (`OPENING`, `FULL`, `CYCLE`) | **`Adjust`** | `post` |
| `PrcDisposal`, `PrcSupplierReturn` | `L D C S A K` | `POST {id}/post` | **`Post`** | `post` |
| `PrcScan` | — | **`POST resolve`**: `labelCode` + aksi → diterima atau ditolak beserta alasan dan ringkasan entitas (`LBL-003`) | `Load` | — |

### 3.3 Produksi (MFG)

| Controller | Pola | Aksi khusus | Izin | Idem |
|---|---|---|---|---|
| `MfgFormula` | `L D C U X` | `POST {id}/versions`; `PUT versions/{vid}`; `POST versions/{vid}/submit`; `…/approve` (QA); `…/activate`; `…/deactivate`. Lingkup data maklon dan `ViewConfidential` | `MFG-FORMULA-*` | — |
| `MfgBom` | `L D C U X` | Seperti `MfgFormula` | `MFG-BOM-*` | — |
| `MfgProductionOrder` | `L D C U X S A K` | `POST {id}/reserve` (FEFO); `POST {id}/release` (ke lantai); `POST {id}/close` (syarat rekonsiliasi). **Start dan Finish tidak punya endpoint**: diisi server (`MFG-001`) | `MFG-SPK-*` | `reserve` |
| `MfgLineClearance` | — | `POST` (buat daftar periksa); `PUT {id}/items`; `POST {id}/complete`; `POST {id}/verify` | `AddEdit`, **`Verify`** | — |
| `MfgWeighing` | `D` | **`POST record`**; `POST {id}/verify`; `POST {id}/void`; `GET by-order/{orderId}` | `AddEdit`, **`Verify`**; kualifikasi `WEIGH` | `record` |
| `MfgProcess` | — | `POST steps/{stepId}/start`; `POST steps/{stepId}/complete`; `POST steps/{stepId}/parameters` | `AddEdit`; kualifikasi `MIX_STEP` | — |
| `MfgOutput` | — | **`POST confirm`**: batch bulk, drum berlabel, ledger `PRODUCE_BULK`, Finish otomatis | `AddEdit` | `confirm` |
| `MfgWipMerge` | `L D C S A K` | `POST {id}/post` | **`Post`** | `post` |
| `MfgFilling` | `D` | `POST start`; `POST {id}/consume-wip`; `POST {id}/consume-pack`; `POST {id}/complete`; `POST {id}/return-wip` | `AddEdit`; kualifikasi `FILL` | `consume-*`, `return-wip` |
| `MfgPacking` | `D` | `POST {id}/consume-pack`; `POST {id}/verify-label`; `POST {id}/cartons`; `POST {id}/pallets`; `POST {id}/complete` | `AddEdit`; kualifikasi `PACK` | `consume-pack`, `cartons`, `pallets` |
| `MfgReconciliation` | — | `GET by-order/{orderId}`; `POST {id}/close` | `AddEdit` | — |
| `MfgBatch` | `L D` | `GET {id}/genealogy` | `Load` | — |
| `MfgTrace` | — | `POST backward`; `POST forward` (hanya baca, `TRC-004`) | `Load` | — |

### 3.4 Quality (QMS)

| Controller | Pola | Aksi khusus | Izin | Idem |
|---|---|---|---|---|
| `QmsSpecification` | `L D C U X` | Versi seperti formula; persetujuan QA | `QMS-SPEC-*` | — |
| `QmsSample` | `L D C` | Mengurangi saldo (ledger `SAMPLE`) | `AddEdit` | `C` |
| `QmsInspection` | `L D C` | `PUT {id}/results`; `POST {id}/submit-results`; `POST {id}/approve-qc` (kualifikasi `QC_APPROVE`, tanda tangan) | `AddEdit`, `Approve` | `approve-qc` |
| `QmsQualityDecision` | `L D` | **`POST decide`**: `subject`, `toStatus`, `reasonCode`, `reauthToken`; menulis ledger `STATUS_OUT` dan `STATUS_IN` dalam satu transaksi | **`Release`**, **`Sign`** | `decide` |
| `QmsBatchReview` | `D` | `POST open`; `POST {id}/compile` (202, catatan batch); `POST {id}/decide` (`RELEASE`, `REJECT`, `HOLD` + `reauthToken`; kualifikasi `QA_RELEASE`) | `QMS-RELEASE-APR`, **`Release`**, **`Sign`** | `decide` |
| `QmsDeviation` | `L D C U S A K` | `POST {id}/impact` (penilaian dampak otomatis); `POST {id}/close` | `QMS-DEV-*` | — |
| `QmsCapa` | `L D C U` | `POST {id}/actions`; `POST {id}/actions/{aid}/complete`; `POST {id}/effectiveness` | `QMS-CAPA-*` | — |
| `QmsComplaint` | `L D C U` | `POST {id}/respond`; `POST {id}/close` | `QMS-COMPLAINT-*` | — |
| `QmsRecall` | `L D` | `POST simulate` (202); `GET {id}/report` | `Load` | `simulate` |

### 3.5 Sales dan Delivery (SLS, DLV)

| Controller | Pola | Aksi khusus | Izin | Idem |
|---|---|---|---|---|
| `SlsCustomer` | `L D C U X S A` | `PUT {code}/addresses` | `SLS-CUSTOMER-*` | — |
| `SlsOrder` | `L D C U X S A K` | `POST {id}/revise`; `PUT {id}/termins` (maklon); `POST lines/{lineId}/short-close`; `GET {id}/availability` | `SLS-SO-*` | — |
| `DlvOrder` | `L D C U X K P R` | `POST {id}/allocate`; **`POST {id}/pick`** (pindai); **`POST {id}/confirm`** (stok keluar sekali); `GET unlinked` (menunggu SO) | **`Post`**, **`Reverse`** | `pick`, `confirm` |
| `DlvSoLink` | `L` | **`POST link`**; `POST {id}/unlink` (persetujuan). **Tidak menulis ledger** (`DLV-002`) | `AddEdit` | `link` |
| `DlvReturn` | `L D C S A K P` | `POST {id}/post` (masuk `QUARANTINE`) | **`Post`** | `post` |

### 3.6 Finance operasional (FIN)

| Controller | Pola | Aksi khusus | Izin | Idem |
|---|---|---|---|---|
| `FinSalesInvoice` | `L D C U X S A K` | `POST from-do`; `POST from-termin`; `POST {id}/issue`; `POST {id}/credit-note` | **`Post`** untuk `issue` | `issue` |
| `FinArReceipt` | `L D C K` | `PUT {id}/allocations`; `POST {id}/clear` (tanggal clear manual) | `AddEdit` | `clear` |
| `FinSupplierBill` | `L D C U S A` | `POST {id}/match` (tiga arah) | `FIN-BILL-*` | — |
| `FinApPayment` | `L D C S A` | `PUT {id}/allocations`; `POST {id}/pay`; `POST {id}/clear` | **`Post`** | `pay`, `clear` |
| `FinPeriod` | `L` | `POST {code}/close`; `POST {code}/reopen` | Menu admin keuangan | — |
| `FinExpenseClaim` | `L D C U X S A K` | `POST {id}/settle` | `FIN-EXPENSE-*` | `settle` |
| `FinPettyCash` | — | `POST list`; `POST topup`; `POST replenish`; `GET {fund}/balance` | **`Post`** | `topup`, `replenish` |

Ekspor Excel dan CSV berpipa memakai `DocExport` (3.1), bukan endpoint FIN tersendiri (`FIN-005`).

### 3.7 HRIS

| Controller | Pola | Aksi khusus | Izin | Idem |
|---|---|---|---|---|
| `HrisEmployee` | `L D C U` | `POST import` (Excel, 202); `GET {id}/confidential` (data sensitif tidak dikembalikan oleh `GET {id}` biasa) | **`ViewConfidential`** untuk data sensitif | `import` |
| `HrisContract`, `HrisEmployeeMovement`, `HrisDelegation` | `L D C U S A K` | — | `HRIS-*-*` | — |
| `HrisAttendanceImport` | `L D` | `POST upload`; `POST {id}/validate`; `POST {id}/commit`; `GET {id}/rejected` | `AddEdit` | `commit` |
| `HrisAttendance` | `L` | `POST recompute`; `POST correction` (pengajuan, persetujuan atasan) | `AddEdit`, `Approve` | — |
| `HrisLeaveRequest` | `L D C U S K` | `POST {id}/approve` (mengonsumsi saldo); `POST {id}/reject`; `POST {id}/cancel-approved` (transaksi balik) | `Approve` atasan atau delegasi | `approve`, `cancel-approved` |
| `HrisLeaveBalance` | `L` | `GET employee/{id}` | `Load` | — |
| `HrisMassLeave` | `L D C S A` | `POST {id}/apply` (202) | **`Post`** | `apply` |
| `HrisOvertime` | `L D C U S A K` | — | `HRIS-OT-*` | — |
| `HrisPayrollRun` | `L D C` | `POST {id}/calculate` (202); `POST {id}/approve`; `POST {id}/pay`; `POST {id}/close`; `GET {id}/items` | **`ViewConfidential`**, `Approve` | `calculate`, `approve`, `pay` |
| `HrisPayrollItem` | `L D` | `POST {id}/lines` (komponen manual, termasuk pajak yang dicatat) | **`ViewConfidential`** | — |
| `HrisLoan` | `L D C U S A K` | `POST {id}/early-payoff` | `HRIS-LOAN-*` | `early-payoff` |
| `HrisTraining` | `L D C U` | `POST {id}/attendance`; `POST {id}/complete` | `HRIS-TRAINING-*` | — |
| `HrisQualification` | `L` | `POST grant`; `POST {id}/revoke`; `GET employee/{id}`. Pemetaan syarat via parameter maintenance | `HRIS-QUAL-*` | — |
| `HrisTermination` | `L D C S A K` | `POST {id}/execute` (satu transaksi: status, kontrak, nonaktifkan akun) | `Approve` | `execute` |

## 4. Contoh kontrak

### 4.1 Daftar

```http
POST /api/PrcPurchaseOrder/list
Authorization: Bearer <jwt>
Content-Type: application/json

{ "pageNumber": 1, "pageSize": 25, "searchTerm": "PO/2026", "sortColumn": "orderDate", "sortDirection": "desc",
  "filters": { "status": "APPROVED", "supplierCode": "SUP-001" }, "dateFrom": "2026-11-01", "dateTo": "2026-11-30" }
```

Respons: `PaginatedResponse` (2.3). Kunci filter di luar daftar putih endpoint → 400; `sortColumn` di luar daftar putih → 400.

### 4.2 Posting penerimaan (idempotent)

```http
POST /api/PrcGoodsReceipt/101/post
Idempotency-Key: 9f1c2b7e-3a44-4e0d-9d6a-1b2c3d4e5f60
Content-Type: application/json

{ "rowVersion": "AAAAAAAB2Yw=" }
```

```jsonc
{ "success": true, "message": "Penerimaan berhasil diposting.", "code": "00",
  "data": { "id": 101, "docNo": "GRN/2026/00101", "status": "POSTED", "lotNos": ["L-2611-014"], "ledgerTxnId": "6b3f0c2e-..." },
  "errors": null, "timestamp": "2026-11-28T07:30:12Z" }
```

Pengiriman ulang dengan kunci dan isi yang sama mengembalikan respons ini lagi **tanpa** transaksi kedua.

### 4.3 Penimbangan ditolak

```http
POST /api/MfgWeighing/record
Idempotency-Key: 2c0d...

{ "orderMaterialId": 5501, "labelCode": "KL-7F3K9Q2M", "tareQty": 0.5, "grossQty": 25.52, "entryMethod": "MANUAL" }
```

```jsonc
{ "success": false, "message": "Penimbangan ditolak.", "code": "99", "data": null,
  "errors": [ { "field": "labelCode", "message": "Wadah berstatus Karantina; hanya status Lolos yang boleh ditimbang.", "code": "STK_STATUS_NOT_PASSED" } ],
  "timestamp": "2026-11-28T08:02:31Z" }
```

HTTP 400. Bila personel tidak berkualifikasi, `errors[0].code = "QUAL_REQUIRED"` dan penolakan tercatat di `tb_hris_qualification_denial`.

### 4.4 Keputusan mutu dengan tanda tangan

```http
POST /api/Auth/reauth          { "password": "********" }          -> { "data": { "reauthToken": "…", "expiresInSeconds": 300 } }
POST /api/QmsBatchReview/77/decide
Idempotency-Key: a8e1...

{ "decision": "RELEASE", "reasonText": "Seluruh tinjauan memenuhi.", "reauthToken": "…", "rowVersion": "AAAAAAAB3dE=" }
```

Berhasil: batch menjadi `RELEASED`, tanda tangan elektronik tersimpan dengan hash isi, dan baris ledger perubahan status ditulis dalam satu transaksi (`AUD-002`). Gagal bila ada deviasi terbuka (`QLT_OPEN_DEVIATION`), penandatangan sama dengan pembuat atau penguji (`SOD_SAME_USER`), atau token tidak valid (`REAUTH_REQUIRED`).

### 4.5 Pengaitan DO ke SO (tanpa stok)

```http
POST /api/DlvSoLink/link
Idempotency-Key: c4d2...

{ "doLineId": 9001, "soLineId": 7002, "qtyLinked": 600 }
```

Berhasil: `tb_dlv_so_link` dibuat, proyeksi `qty_delivered` SO dan `link_status` DO diperbarui dalam satu transaksi, **tanpa** baris `tb_prc_stock_ledger` baru. Gagal dengan `DLV_LINK_MISMATCH` bila customer, produk, atau kuantitas tidak cocok.

### 4.6 Konflik versi

```jsonc
// HTTP 409
{ "success": false, "message": "Data sudah diubah pengguna lain. Muat ulang.", "code": "99", "data": null,
  "errors": [ { "field": "rowVersion", "message": "Versi tidak cocok.", "code": "CONFLICT_ROWVERSION" } ], "timestamp": "…" }
```

## 5. Pengujian kontrak

Setiap endpoint baru diuji otomatis pada empat hal, sebelum dianggap selesai:

1. **Bentuk:** amplop sesuai (`success`, `message`, `code`, `data`, `errors`, `timestamp`; `pagination` pada daftar); tidak ada entity EF di respons.
2. **Izin:** matriks (tanpa token → 401; menu tidak dipetakan → 403; flag baca-saja menolak aksi bisnis; aksi sensitif tanpa grant → 403; grup `00` tetap tunduk pada pemisahan tugas dan tanda tangan; lingkup data salah → 404).
3. **Idempotency dan konkurensi:** pengulangan kunci yang sama, kunci sama dengan isi berbeda (409), dua permintaan serentak untuk saldo yang sama, `rowVersion` usang (409).
4. **Keamanan masukan:** `sortColumn` dan kunci filter di luar daftar putih, `PageSize` di atas batas, bidang yang tidak boleh diset klien diabaikan, upload dengan tipe palsu, dan tidak adanya data sensitif pada log.

Pengujian tambahan per kasus ada di AGENTS.md 11.1.

## 6. Perubahan yang menyentuh framework (perlu persetujuan)

| # | Perubahan | Alasan |
|---|---|---|
| 1 | `ApiError` mendapat properti opsional **`Code`** (kode kesalahan bisnis); bersifat aditif | `I18N-003`, kode stabil untuk klien dan tes |
| 2 | `KullaListRequestDto : DataTableRequestDto` (`Filters`, `DateFrom`, `DateTo`) di Application | Filter terstruktur tanpa mengubah DTO bawaan |
| 3 | `RequireMenuAccess` membaca `um_group_menu_action` untuk aksi sensitif; `PermissionAction` ditambah | `SEC-001`, 7.12b |
| 4 | Filter **idempotency** (`[RequireIdempotency]`) yang membaca header dan `tb_adm_idempotency_key` | `TRX-002` |
| 5 | Pemetaan `ConcurrencyException` ke 409 pada `ApiExceptionMiddleware` | 2.8 |
| 6 | Endpoint `Auth/reauth` dan token autentikasi ulang | `ADM-003`, `AUD-003` |
| 7 | Penamaan controller berawalan modul | `DB-001` |
| 8 | Pemetaan status 202 untuk job asinkron | 2.11 |
| 9 | Endpoint baru: `GET /api/auth/my-modules` untuk mengambil list modul berdasarkan User ID / Role ID yang login. | Framework_modification.md untuk menampilkan modul pada workspace |

Seluruhnya diajukan lewat gerbang bagian 3 AGENTS.md sebelum implementasi; tidak ada yang mengubah bentuk amplop yang sudah dipakai klien Blazor.

## 7. Belum ditentukan

- Daftar menu dan pemetaan grup per endpoint (dokumen matriks izin).
- Batas ukuran unggah per `fileRole` dan batas rate limit per endpoint (angka disusun saat implementasi M1).
- Apakah klien non-.NET akan ada; bila ya, format desimal ditinjau ulang (2.12).
- Kebutuhan notifikasi real-time (SignalR) per aksi: mengikuti pola bawaan, dirinci di SRS.

## 8. Riwayat revisi

| Versi | Tanggal | Catatan |
|---|---|---|
| 0.1 | 24 Nov 2026 | Draf awal: konvensi, amplop, izin, idempotency, konkurensi, kode kesalahan, katalog endpoint per modul, contoh, pengujian |
