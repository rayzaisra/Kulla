# DOCUMENT_FORMS — Rancangan Formulir Kulla ERP Manufacturing

> Status: **DRAFT v0.1** (24 Nov 2026) — rancangan untuk ditinjau.
> Dasar: PRD 7.8 (katalog 15 dokumen), `TECH_DESIGN.md`, AGENTS.md (`DOC-001`–`DOC-010`, `LBL-001`–`LBL-005`, `FIN-006`).
> Prinsip: **sederhana, mudah dibaca, tanpa elemen dekoratif.** Contoh formulir resmi belum ada, sehingga ini formulir standar yang dibuat berdasarkan data yang tersimpan. Formulir resmi nanti menggantikannya lewat **versi templat baru** tanpa mengubah data (`DOC-010`).

## 1. Prinsip desain

1. **Satu halaman cukup** untuk dokumen transaksi biasa; hanya catatan batch yang multi-halaman.
2. **Tampil apa adanya dari snapshot** (`DOC-001`): isi dokumen lama tidak berubah walau master berubah.
3. **Ramah cetak hitam-putih:** tidak bergantung warna, kecuali stiker status mutu.
4. **Bahasa Indonesia** untuk semua isi tetap; istilah teknis yang lazim dipakai pabrik (batch, lot, line clearance) dipertahankan.
5. **Tanda tangan sesuai praktik pabrik di Indonesia:** tanda tangan basah dan nama jelas untuk dokumen logistik dan keuangan; tanda tangan elektronik untuk keputusan mutu (`AUD-003`).
6. **Satu tata letak header dan footer** dipakai semua dokumen, sehingga templat hanya berbeda pada badan dokumen.

## 2. Konvensi umum

### 2.1 Kertas dan tipografi

| Hal | Aturan |
|---|---|
| Kertas | **A4 portrait** (default). **A4 landscape** untuk catatan berkolom banyak: penimbangan, mixing, filling, packing, dan lampiran catatan batch |
| Margin | 15 mm (atas dan bawah 12 mm, ruang header dan footer termasuk) |
| Huruf | Sans-serif yang ditanam di PDF (`Inter`, OFL) dengan fallback `Noto Sans`; isi 10 pt, tabel 9 pt, judul dokumen 14 pt tebal |
| Tabel | Garis tipis, baris tidak terpotong lintas halaman, **header tabel berulang** di setiap halaman (`DOC-005`) |
| Angka | Format Indonesia: titik ribuan, koma desimal (`1.234,56`). Kuantitas 4 desimal hanya bila perlu (nol di belakang dibuang, kecuali kolom bobot yang ditulis tetap). Penyimpanan tetap invarian |
| Tanggal dan jam | `28 Nov 2026`, jam 24-jam WIB (`14:30`). Data tersimpan UTC (`TRX-007`) |
| Mata uang | `Rp 1.250.000,00` (IDR saja, `FIN-002`) |

### 2.2 Header

```text
+--------------------------------------------------------------------------+
| [LOGO]  NAMA PERUSAHAAN                         JUDUL DOKUMEN    [ QR ]  |
|         Alamat • Telp • Email                   No. : SPK/2026/00123     |
|         (NPWP bila dokumen komersial)           Tgl : 28 Nov 2026        |
|                                                 Rev : 0  Hal : 1 dari 2  |
+--------------------------------------------------------------------------+
```

QR di header berisi **nomor dokumen** (bukan data), dipakai untuk mencari dokumen dengan pemindai (`LBL-001`).

### 2.3 Footer

`Nomor dokumen • Rev n • Dicetak oleh <nama>, <tanggal jam WIB> • Halaman x dari y`.

Penanda status di footer atau tanda air: **DRAFT** (pratinjau, `DOC-006`), **CETAK ULANG ke-n** (setiap cetak ulang tercatat, `Reprint`), **REVISI n** (dokumen revisi).

### 2.4 Blok tanda tangan

| Kode | Dipakai untuk | Isi |
|---|---|---|
| **S3** | Dokumen internal | Tiga kolom: **Dibuat / Diperiksa / Disetujui**, masing-masing nama, jabatan, tanggal |
| **S-LOG** | Surat jalan | **Pengirim (Gudang) / Pengemudi / Penerima** dengan ruang tanda tangan basah, nama jelas, tanggal, dan cap |
| **S-SAKSI** | Berita acara | **Dibuat / Saksi 1 / Saksi 2 / Disetujui** |
| **S-EL** | Keputusan mutu dan persetujuan penting | Baris: «Ditandatangani elektronik oleh *nama*, *jabatan*, *tanggal jam WIB*, kode verifikasi *8 karakter pertama hash*» (`tb_adm_esignature`) |

### 2.5 Nomor dokumen

Format `{prefix}/{yyyy}/{urutan 5 digit}`, reset per tahun. **Tanpa celah** hanya untuk `INV`, `DO`, `SPK`, `GRN` (`ADM-002`).

| Kode `rf_doc_type` | Dokumen | Contoh nomor | Tanpa celah |
|---|---|---|---|
| `PR` | Permintaan Pembelian | `PR/2026/00012` | Tidak |
| `PO` | Pesanan Pembelian | `PO/2026/00045` | Tidak |
| `GRN` | Bukti Penerimaan Barang | `GRN/2026/00101` | **Ya** |
| `BAS`, `BAR`, `BAM` | Berita Acara Selisih, Retur, Pemusnahan | `BAS/2026/00003` | Tidak |
| `SPK` | Surat Perintah Kerja | `SPK/2026/00123` | **Ya** |
| `BCR` | Catatan Batch | `BCR/2026/00057` | Tidak |
| `QCR`, `COA` | Laporan Hasil Uji, Sertifikat Analisis | `QCR/2026/00210` | Tidak |
| `DEV`, `CPA`, `KLM` | Deviasi, CAPA, Komplain | `DEV/2026/00008` | Tidak |
| `RLS` | Keputusan Rilis QA | `RLS/2026/00057` | Tidak |
| `SO` | Sales Order | `SO/2026/00088` | Tidak |
| `DO` | Surat Jalan | `DO/2026/00301` | **Ya** |
| `INV`, `CN`, `DN` | Invoice, Nota Kredit, Nota Debit | `INV/2026/00250` | **Ya** (`INV`) |
| `PAY`, `VCH` | Bukti Penerimaan Pembayaran, Voucher Pembayaran | `PAY/2026/00099` | Tidak |
| `SLP` | Slip Gaji | `SLP/202611/0012` | Tidak |

### 2.6 Isi bersama

- **Terbilang** (jumlah dalam kata Bahasa Indonesia) pada invoice dan dokumen pembayaran; satu fungsi bersama, diuji sampai triliunan dan pecahan sen.
- **Catatan kaki baku:** dokumen komersial menuliskan «Faktur pajak diterbitkan terpisah» (`FIN-001`).
- **Pemilik/maklon:** dokumen yang menyangkut bahan atau produk maklon menampilkan baris «Pemilik: *nama customer*».

## 3. Ringkasan 15 dokumen

| # | Dokumen | Varian (layout) | Kertas | Tanda tangan | Milestone |
|---|---|---|---|---|---|
| D01 | Permintaan dan Pesanan Pembelian | PR, PO | Portrait | S3 | M2 |
| D02 | Bukti Penerimaan Barang | GRN | Portrait | S3 | M2 |
| D03 | Label QR | 6 label + stiker status | Label thermal | — | M1–M3 |
| D04 | Berita Acara | Selisih, Retur, Pemusnahan | Portrait | S-SAKSI | M2 |
| D05 | Surat Perintah Kerja | Bulk, Filling-Packing, Rework | Portrait | S3 | M2 |
| D06 | Catatan Produksi | Penimbangan, Mixing, Filling, Packing, Line clearance | **Landscape** | S3 | M2–M3 |
| D07 | Catatan Batch | Terkompilasi | Portrait + landscape | S-EL | M3 |
| D08 | Laporan Hasil Uji dan Sertifikat Analisis | Laporan uji, CoA | Portrait | S3 / S-EL | M2–M3 |
| D09 | Laporan Deviasi, CAPA, Komplain | 3 layout | Portrait | S3 | M3 |
| D10 | Keputusan Rilis QA | Satu halaman | Portrait | S-EL | M3 |
| D11 | Sales Order | Produk sendiri, Maklon | Portrait | S3 | M4 |
| D12 | Surat Jalan dan Packing List | DO, Packing list | Portrait | S-LOG | M4 |
| D13 | Invoice, Nota Kredit, Nota Debit | Barang, Jasa maklon, Nota | Portrait | Nama pejabat | M5 |
| D14 | Bukti Penerimaan Pembayaran dan Voucher Pembayaran | 2 layout | Portrait | S3 | M5 |
| D15 | Slip Gaji | Satu halaman | Portrait | Tanpa (rahasia) | M6 |

## 4. Rancangan per dokumen

Setiap dokumen memakai header 2.2 dan footer 2.3. Tabel berikut hanya menjelaskan **badan dokumen**. Nama kolom sumber merujuk `TECH_DESIGN.md`.

### D01 — Permintaan dan Pesanan Pembelian

**Terbit:** PR saat disetujui; PO saat disetujui (revisi menjadi `Rev` baru).

| Bagian | PR | PO |
|---|---|---|
| Blok info | Pemohon, departemen, tanggal dibutuhkan, sumber (manual, SPK, stok minimum) | **Kepada:** pemasok (nama, alamat, kontak); termin; dikirim ke (alamat pabrik); tanggal kirim |
| Tabel | No, Kode, Nama item, Qty, Satuan, Tgl dibutuhkan, Catatan | No, Kode, Deskripsi, Qty, Satuan, **Harga satuan** (4 desimal), Jumlah |
| Total | — | Subtotal, PPN (`FIN-006`), Total, Terbilang |
| Syarat | — | Baris baku: «Sertakan CoA dan nomor lot pada setiap pengiriman. Toleransi kuantitas sesuai kesepakatan.» |
| Tanda tangan | S3 | S3 (Dibuat: Purchasing, Disetujui: Manajer Purchasing) |

**Sumber:** `tb_prc_purchase_request*`, `tb_prc_purchase_order*`, `rf_prc_supplier`, `tb_adm_document_approval`.

### D02 — Bukti Penerimaan Barang (GRN)

**Terbit:** saat penerimaan diposting. **Tanpa celah.**

| Bagian | Isi |
|---|---|
| Blok info | Tanggal terima, pemasok, No PO, No surat jalan pemasok, lokasi karantina, **Pemilik** (milik sendiri atau titipan customer) |
| Tabel | No, Kode, Nama item, **No lot pemasok**, **No lot Kulla**, Tgl kedaluwarsa/retest, Jumlah wadah × isi per wadah, Total qty, Satuan |
| Inspeksi kedatangan | Ceklis ringkas per baris: kondisi wadah, segel, label, suhu — OK / Tidak OK |
| Penanda | Kotak tebal: **«STATUS: KARANTINA — belum boleh dipakai sebelum diputuskan QC»** |
| Tanda tangan | S3 (Diterima: Staf gudang, Diperiksa: Supervisor gudang, Disetujui: opsional QC) |

**Sumber:** `tb_prc_goods_receipt*`, `tb_prc_lot`, `tb_prc_goods_receipt_inspection`.

### D03 — Label QR

Dicetak dari PDF lewat browser ke printer thermal biasa (`LBL-005`). QR hanya berisi **kode label** (`LBL-001`).

| Label | Ukuran | Isi tercetak |
|---|---|---|
| Wadah bahan (drum, IBC, kantong) | **Besar 100×150 mm** | QR, nama dan kode item, no lot Kulla, no lot pemasok, nominal (qty dan satuan), kedaluwarsa/retest, tanggal terima, pemilik bila maklon |
| Drum WIP | **Besar** | QR, nama bulk, no batch, nominal, tanggal produksi, **batas simpan (hold time)** |
| Wadah tertimbang | **Sedang 100×70 mm** | QR, bahan, no batch tujuan, bobot netto, penimbang, tanggal |
| Karton | **Sedang** | QR, produk, no batch, isi karton (unit), tanggal produksi, kedaluwarsa |
| Palet | **Besar** | QR, produk, no batch, jumlah karton dan unit, tanggal |
| Lokasi (rak, bin) | **Kecil 60×40 mm** | QR, kode lokasi, nama zona |
| **Stiker status mutu** | Kecil, **berwarna** | Kata besar: **KARANTINA** (kuning), **LOLOS** (hijau), **DITAHAN** (oranye), **DITOLAK** (merah); no lot atau batch, tanggal keputusan. Dicetak saat keputusan mutu, ditempel di sebelah label QR |

```text
Label Besar 100×150 mm
+------------------------------+
| NAMA ITEM (tebal, 14 pt)     |
| KODE-ITEM                    |
|                              |
|  +------------+  Lot  : L-2611-014
|  |            |  Lot P: ABC123
|  |   QR 45mm  |  Qty  : 200,0000 kg
|  |            |  ED   : 28 Nov 2028
|  +------------+  Terima: 28 Nov 2026
| KL-7F3K9Q2M       Pemilik: Sendiri
+------------------------------+
```

Catatan: status mutu **tidak** dicetak di label QR karena berubah; stiker status yang menandai. Cetak ulang label tercatat (`LBL-002`).

### D04 — Berita Acara (Selisih, Retur, Pemusnahan)

Satu templat dengan tiga judul.

| Bagian | Isi |
|---|---|
| Blok info | Jenis, tanggal, dokumen acuan (GRN, PO, retur, disposal), pihak terkait (pemasok atau customer bila ada) |
| Uraian | Satu paragraf kronologi singkat |
| Tabel | No, Kode, Nama item, Lot atau batch, Qty, Satuan, **Kondisi atau alasan** |
| Tindak lanjut | Selisih: diterima/ditolak sebagian; Retur: dikembalikan, diganti, kredit; Pemusnahan: metode dan lokasi |
| Tanda tangan | **S-SAKSI** (Pemusnahan: tambah QA sebagai pelaksana atau penyetuju) |

**Sumber:** `tb_prc_goods_receipt`, `tb_prc_supplier_return*`, `tb_prc_disposal*`, `tb_prc_stock_adjustment*`.

### D05 — Surat Perintah Kerja (SPK)

**Terbit:** saat disetujui, dan dicetak ulang saat dirilis ke lantai. **Tanpa celah.**

| Bagian | Isi |
|---|---|
| Blok info | **Jenis** (Bulk, Filling-Packing, Rework), produk dan kode, **no batch**, jumlah rencana, tanggal rencana, lini atau mesin atau tangki |
| Kategori | «Produk sendiri» atau «Maklon — *customer*», rujukan SO bila ada |
| Formula | Kode formula dan **versi** (dikunci di SPK) |
| Tabel kebutuhan | No, Kode, Bahan, Kebutuhan (qty dan satuan), Toleransi (± %), **Kritis** (✓), Lot dialokasikan |
| Catatan | Instruksi khusus dari PPIC |
| Tanda tangan | S3 (Dibuat: PPIC, Disetujui: Manajer Produksi) + baris «Diterima Produksi» |

**Sumber:** `tb_mfg_production_order*`, `tb_mfg_formula_version`, `tb_mfg_formula_ingredient`.

### D06 — Catatan Produksi (landscape)

Lima formulir pelaksanaan yang diisi di tablet dan dicetak sebagai bagian catatan batch. Setiap formulir memuat blok info SPK (No SPK, produk, batch, formula versi, tanggal, lini).

**D06-0 Line clearance:** tabel ceklis (item, OK/Tidak OK/NA, catatan), dibuat oleh operator, **diverifikasi supervisor** (`verified_by` berbeda).

**D06-1 Catatan Penimbangan**

| Kolom | Isi |
|---|---|
| No, Bahan, Kode | Dari daftar timbang |
| Lot / wadah | Lot Kulla dan kode wadah |
| Target, Batas min–maks | Snapshot saat timbang |
| Tare, Bruto, **Netto** | Hasil timbang |
| Hasil | ✓ dalam toleransi / **DI LUAR TOLERANSI** (rujuk nomor deviasi) |
| Ditimbang oleh, waktu | |
| **Diverifikasi oleh, waktu** | Wajib untuk bahan kritis (`MFG-002`) |

**D06-2 Catatan Mixing:** bagian *Langkah proses* (No, instruksi, parameter target, **aktual**, alat/tangki, mulai–selesai, oleh), bagian *IPC* (parameter, batas, hasil, OK/Tidak OK), bagian *Hasil* (jumlah aktual, densitas, jumlah drum, **yield %**, nomor drum yang terbentuk).

**D06-3 Catatan Filling:** WIP dipakai (drum, batch, qty), kemasan primer (item, lot, jumlah), hasil (terisi, reject, sampel, **sisa WIP kembali**), IPC isi (berat atau volume), kode batch tercetak, **rekonsiliasi** (selisih dan status batas).

**D06-4 Catatan Packing:** kemasan sekunder, tersier, dan label (item, lot, dikeluarkan, terpakai, reject, kembali, dimusnahkan, **selisih**), verifikasi label (produk, batch, kedaluwarsa), agregasi (jumlah karton dan palet).

**Tanda tangan:** S3 pada tiap formulir (Operator / Supervisor / —).

**Sumber:** `tb_mfg_weighing_record`, `tb_mfg_process_step_record`, `tb_mfg_process_parameter_record`, `tb_mfg_production_output`, `tb_mfg_filling_record`, `tb_mfg_packaging_reconciliation`, `tb_mfg_label_verification`, `tb_mfg_stage_reconciliation`, `tb_mfg_line_clearance*`.

### D07 — Catatan Batch (terkompilasi)

Dibuat **asinkron** oleh worker PDF (`FR-DOC-008`) saat QA membuka tinjauan.

| Halaman | Isi |
|---|---|
| Sampul | Produk, batch, jumlah, tanggal produksi, kedaluwarsa, SPK, **daftar isi dengan nomor halaman** |
| Ringkasan | Bahan dan lot yang dipakai (tabel ketertelusuran mundur), kemasan dan lot, yield per tahap, hasil uji ringkas, deviasi terkait dan statusnya |
| Lampiran | D06-0 sampai D06-4, laporan hasil uji (D08), laporan deviasi yang terkait |
| Penutup | **Ceklis tinjauan QA** otomatis (timbang lengkap, mixing, IPC, filling, packing, rekonsiliasi, uji FG, deviasi tertutup) dengan hasil OK/NOK/NA |
| Tanda tangan | **S-EL** (Reviewer QA) |

**Sumber:** `tb_qms_batch_review*`, seluruh sumber D06, `tb_mfg_batch_consumption`.

### D08 — Laporan Hasil Uji dan Sertifikat Analisis (CoA)

**Laporan hasil uji (internal)**

| Bagian | Isi |
|---|---|
| Blok info | No inspeksi, tahap (bahan masuk, IPC, WIP, produk jadi), item, lot atau batch, no sampel, tanggal sampling dan uji |
| Tabel | No, **Parameter**, Metode, **Spesifikasi** (min–maks atau target), **Hasil**, Satuan, **Penilaian** (Memenuhi / Tidak memenuhi / OOS) |
| Kesimpulan | **MEMENUHI / TIDAK MEMENUHI**, catatan |
| Tanda tangan | S3 (Dibuat: Analis, Disetujui: Supervisor QC); keputusan mutu memakai **S-EL** |

**Sertifikat Analisis (untuk customer, opsional per customer)**

| Bagian | Isi |
|---|---|
| Blok info | Customer, produk, **no batch**, tanggal produksi, kedaluwarsa, jumlah |
| Tabel | Parameter, Spesifikasi, Hasil (hanya parameter uji produk jadi) |
| Pernyataan | «Produk memenuhi spesifikasi» **hanya tercetak bila batch sudah Rilis** |
| Tanda tangan | **S-EL** (QA) |

**Sumber:** `tb_qms_qc_inspection`, `tb_qms_qc_result` (limit disalin dari snapshot hasil), `tb_qms_specification_*`.

### D09 — Laporan Deviasi, CAPA, Komplain

| Layout | Bagian utama |
|---|---|
| **Deviasi** | No, tanggal dan pelapor, **klasifikasi** (minor, major, kritis), terkait (SPK, batch, peralatan), uraian; **dampak** (tabel batch, lot, customer terdampak hasil telusur); akar masalah; disposisi (rilis, rework, tolak); tindakan; status. **S3:** Pelapor / Supervisor / QA |
| **CAPA** | No, sumber (deviasi, komplain, audit), uraian masalah; tabel tindakan (No, tindakan, **Korektif/Preventif**, PIC, tenggat, status); pemeriksaan efektivitas. **S3:** PIC / QA / Manajer |
| **Komplain** | No, tanggal, customer, produk, no batch, No DO, kategori, keparahan; uraian keluhan; ringkasan investigasi; tanggapan ke customer; status. **S3:** Penerima / QA / Manajer |

**Sumber:** `tb_qms_deviation*`, `tb_qms_capa*`, `tb_qms_complaint`, `tb_qms_quality_link`.

### D10 — Keputusan Rilis QA

Satu halaman, dicetak setelah Rilis (atau Tolak atau Tahan).

| Bagian | Isi |
|---|---|
| Blok info | Produk, kode, **no batch**, jumlah, tanggal produksi, kedaluwarsa |
| Ringkasan tinjauan | Ceklis hasil (OK/NOK/NA), hasil uji produk jadi ringkas, **deviasi terbuka: 0** |
| Keputusan | Kotak besar: **RILIS** / **TOLAK** / **TAHAN**, beserta alasan |
| Tanda tangan | **S-EL** (Reviewer QA dan Manajer QA bila dua tingkat) |

**Sumber:** `tb_qms_quality_decision`, `tb_qms_batch_review`, `tb_adm_esignature`.

### D11 — Sales Order

| Bagian | Isi |
|---|---|
| Blok info | Customer (nama, alamat tagih dan kirim), **No PO customer**, tanggal, tanggal kirim diminta, termin, kategori (**Produk sendiri** atau **Maklon**) |
| Tabel | No, Kode, Produk, Qty, Satuan, Harga satuan, Jumlah, Tgl kirim |
| Total | Subtotal, PPN, Total, Terbilang |
| Khusus maklon | **Termin penagihan** (No, uraian, %, jumlah, pemicu) dan **bahan titipan customer** (item, qty diharapkan) |
| Tanda tangan | S3 (Dibuat: Sales, Disetujui: Manajer Sales) + kolom «Konfirmasi customer» opsional |

**Sumber:** `tb_sls_order*`, `tb_sls_order_termin`, `rf_sls_price_list`, `rf_sls_customer*`.

### D12 — Surat Jalan dan Packing List

**Surat Jalan (DO)** — dokumen yang dibawa kendaraan; **tanpa celah**.

```text
+--------------------------------------------------------------------------+
| [header]                                  SURAT JALAN   No: DO/2026/00301 |
| Kepada : PT Contoh Customer                Tgl     : 28 Nov 2026          |
|          Jl. Contoh No. 1, Kota            No. SO  : SO/2026/00088        |
| Ekspedisi: ........  No. Polisi: ........  Pengemudi: ........             |
+----+-----------+--------------------------+-------------+-------+---------+
| No | Kode      | Nama barang              | No. Batch   | Qty   | Satuan  |
+----+-----------+--------------------------+-------------+-------+---------+
| 1  | FG-001    | Produk A 500 ml          | B2611-014-1 | 1.200 | pcs     |
+----+-----------+--------------------------+-------------+-------+---------+
| Barang diterima dalam keadaan baik dan jumlah sesuai.                     |
| Pengirim (Gudang)        Pengemudi              Penerima (nama, cap)     |
| ______________          ______________          ______________           |
+--------------------------------------------------------------------------+
```

- «No. SO» tertulis **«belum terkait»** bila DO terbit sebelum SO; pengaitan belakangan tidak mengubah salinan yang sudah dicetak (snapshot), melainkan menjadi revisi bila diminta.
- Kolom opsional: Keterangan (mis. jumlah karton).

**Packing List (lampiran):** per palet — No palet, No batch, jumlah karton, jumlah unit, total; baris total di akhir.

**Sumber:** `tb_dlv_order*`, `tb_dlv_pick`, `tb_mfg_pallet`, `tb_mfg_carton`.

### D13 — Invoice, Nota Kredit, Nota Debit

| Bagian | Isi |
|---|---|
| Blok info | **Penjual** (nama, alamat, NPWP), **Pembeli** (nama, alamat, NPWP bila ada), No invoice, tanggal, **jatuh tempo**, No SO atau PO customer, No DO terkait |
| Jenis | «INVOICE» (barang), «INVOICE JASA MAKLON» (termin), «NOTA KREDIT» atau «NOTA DEBIT» (merujuk invoice asal dan alasan) |
| Tabel | No, Deskripsi, Qty, Satuan, Harga satuan, Jumlah. Maklon: baris termin (uraian dan persentase) |
| Total | Subtotal, **PPN** (dicatat dari tarif, `FIN-006`), **Total**, **Terbilang** |
| Pembayaran | Bank, nomor rekening, atas nama; termin pembayaran |
| Catatan kaki | «Faktur pajak diterbitkan terpisah.» |
| Tanda tangan | Nama dan jabatan pejabat Finance (tanda tangan basah opsional) |

**Sumber:** `tb_fin_sales_invoice*`, `rf_fin_bank_account`, `rf_fin_tax_code`, `tb_dlv_order_line`.

### D14 — Bukti Penerimaan Pembayaran dan Voucher Pembayaran

| Layout | Bagian utama |
|---|---|
| **Bukti Penerimaan Pembayaran** (dari customer) | No, tanggal, diterima dari, metode, bank, **jumlah dan terbilang**, tabel alokasi ke invoice (No invoice, jumlah dialokasikan), **status clear** dan tanggal clear. S3: Dibuat (Finance) / Disetujui |
| **Voucher Pembayaran** (ke pemasok) | No, tanggal, dibayar kepada, bank dan rekening pemasok, **jumlah dan terbilang**, tabel alokasi ke tagihan (No tagihan, No faktur pemasok, jumlah), metode. S3: Dibuat / Diperiksa / Disetujui (Manajer Finance) |

**Sumber:** `tb_fin_ar_receipt*`, `tb_fin_ap_payment*`, `tb_fin_supplier_bill`.

### D15 — Slip Gaji

Satu halaman, **rahasia** (`VIEW_CONFIDENTIAL`, `HRS-005`); karyawan hanya mengunduh slip miliknya.

| Bagian | Isi |
|---|---|
| Blok info | Periode, nama, kode karyawan, departemen, jabatan, rekening (empat digit terakhir) |
| Dua kolom | **Pendapatan** (komponen dan jumlah) dan **Potongan** (komponen dan jumlah) |
| Total | Total pendapatan, total potongan, **Take Home Pay**, Terbilang |
| Catatan | «Pajak penghasilan dicatat sesuai data yang dimasukkan; Kulla tidak menghitung pajak.» (`HRS-009`) |
| Tanda tangan | Tidak ada |

**Sumber:** `tb_hris_payroll_item*`, `tb_hris_employee`. Dibuat dari snapshot (`DOC-001`).

## 5. Komponen templat bersama

| Komponen | Fungsi |
|---|---|
| `header` dan `footer` | Seragam untuk semua dokumen (2.2, 2.3), dengan penanda DRAFT, CETAK ULANG, REVISI |
| `info-block` | Pasangan label dan nilai dua kolom |
| `line-table` | Tabel baris dengan header berulang dan baris tidak terpotong |
| `signature-block` | S3, S-LOG, S-SAKSI, S-EL (2.4) |
| `total-block` | Subtotal, PPN, total, terbilang |
| `status-box` | Kotak penanda besar (KARANTINA, RILIS, TAHAN, dan seterusnya) |
| `terbilang` | Fungsi angka ke kata Bahasa Indonesia |
| `qr` | QR kode label atau nomor dokumen |

Seluruhnya HTML dan CSS cetak (`@page`, `break-inside: avoid`), dirender Playwright (`DOC-004`). Teks tetap berada di resource bahasa (`I18N-002`), dan nama perusahaan, alamat, logo, dan rekening berasal dari pengaturan sistem, bukan templat.

## 6. Pengujian

- **Pengujian visual per halaman** terhadap hasil rujukan (golden image) untuk setiap templat dan setiap varian (`DOC-008`).
- **Data uji wajib:** nol baris, satu baris, tabel yang melintasi beberapa halaman, deskripsi panjang yang membungkus, karakter khusus, angka sangat besar, pecahan sen, dan nilai negatif (nota kredit).
- **Cetak ulang:** dokumen lama dicetak ulang identik setelah master berubah (`AC-DOC-01`).
- **Pratinjau:** selalu bertanda DRAFT dan tidak tersimpan sebagai dokumen terbit (`AC-DOC-03`).
- **Label:** QR terbaca pada ukuran Kecil, Sedang, dan Besar dari hasil cetak printer thermal 203 dpi.

## 7. Sengaja ditunda

- Cetak langsung ke printer label (ZPL) dan integrasi driver.
- Tanda tangan elektronik tersertifikasi pihak ketiga untuk dokumen komersial.
- Faktur pajak dan dokumen kepabeanan (di luar Kulla).
- Dokumen ekspor, dan formulir sertifikasi regulasi spesifik, sampai kategori produk dikonfirmasi.
- Penyesuaian tampilan dengan formulir resmi perusahaan setelah contoh tersedia (cukup versi templat baru).
