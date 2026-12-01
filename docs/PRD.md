# PRD — Kulla ERP Manufacturing

Draft 0.2 · 24 November 2026 · Pemilik produk: Direktur · Rujukan teknis: AGENTS.md v1.0

## 0. Informasi dokumen

| Item | Isi |
| --- | --- |
| Produk | Kulla ERP Manufacturing: aplikasi web terintegrasi untuk manufaktur barang konsumsi liquid, semi-solid, dan solid |
| Status | **Draft untuk ditinjau.** Belum disetujui |
| Baseline kode | RyzCore (.NET 10, Blazor WebAssembly, SQL Server) |
| Referensi logika | PhoenixERPWebApp (Finance dan HRIS), hanya untuk logika bisnis |
| Aturan teknis | AGENTS.md v1.0. Aturan bernomor (mis. `STK-004`, `QLT-002`) dirujuk dari dokumen ini |
| Dokumen turunan | SRS per modul, model data, matriks izin, katalog formulir (disusun setelah PRD ini disetujui) |

**Cara membaca dokumen ini**

- **ID kebutuhan:** `FR-<MODUL>-<nomor>`, dengan kode modul SLS, PRC, MFG, QMS, DLV, FIN, HRIS, DOC, ADM. Kriteria penerimaan memakai `AC-<MODUL>-<nomor>`.
- **Prioritas dan milestone** ditulis dalam kurung siku, mis. `[M2/Must]`. Prioritas memakai Must, Should, Could. Milestone M1 sampai M6 mengikuti bagian 9.
- **\[TERBUKA\]** berarti belum diputuskan dan tidak boleh diasumsikan. **\[ASUMSI\]** berarti dugaan kerja yang perlu dikonfirmasi.
- Angka target bertanda **(usulan)** adalah titik awal diskusi, bukan komitmen.

## 1. Latar belakang dan tujuan

### 1.1 Masalah yang diselesaikan

Produksi liquid, semi-solid, dan solid memakai bahan yang diterima per lot, ditimbang, dicampur menjadi bulk, disimpan di drum, lalu diisikan ke berbagai kemasan dan merek. Tanpa sistem terintegrasi, risikonya konkret:

- saldo bahan dan drum berbeda antara gudang, produksi, dan keuangan;
- pemakaian parsial dan sisa bahan tidak tercatat, sehingga stok "hilang";
- ketika ada keluhan atau recall, penelusuran dari produk ke bahan baku memakan waktu berhari-hari dan tidak pasti;
- produk atau bahan yang belum lolos mutu terlanjur dipakai atau dikirim;
- data tersebar di spreadsheet per departemen dan tidak dapat diaudit.

### 1.2 Tujuan

| ID | Tujuan |
| --- | --- |
| G1 | **Ketertelusuran penuh** dari lot bahan baku sampai customer, dua arah, termasuk kemasan |
| G2 | **Saldo yang benar** per batch, drum, wadah, dan lokasi, termasuk pemakaian parsial dan sisa |
| G3 | **Kepatuhan mutu yang ditegakkan sistem:** tidak ada bahan terpakai tanpa Lolos, tidak ada produk terkirim tanpa Rilis QA |
| G4 | **Satu sumber kebenaran** lintas departemen, dipakai serentak tanpa input ganda |
| G5 | **Dokumen resmi yang konsisten** (PDF sesuai formulir, snapshot historis) |
| G6 | **Integritas data dan jejak audit** yang tahan pemeriksaan |

### 1.3 Indikator keberhasilan (usulan, target diisi bersama tim)

- Simulasi recall (dari satu lot bahan ke daftar customer terdampak) selesai dalam hitungan menit, bukan hari.
- Selisih stok fisik terhadap sistem pada opname berada di bawah ambang yang ditetapkan (target diisi).
- Nol pengiriman produk tanpa Rilis QA dan nol pemakaian bahan non-Lolos (ditegakkan sistem, dipantau lewat laporan).
- Waktu penyusunan dan peninjauan catatan batch berkurang dibanding proses saat ini (baseline diukur dahulu).
- Seluruh dokumen resmi dapat dicetak ulang identik dari snapshot.

### 1.4 Prinsip produk

1. **Aplikasi aktif, bukan pencatat pasif:** sistem menolak operasi yang melanggar aturan sebelum data tersimpan.
2. **Fondasi dulu:** ledger stok, status mutu, dan ketertelusuran dibangun sebelum modul bisnis.
3. **Satu pemilik per data;** saldo adalah hasil hitung dari transaksi, tidak diketik.
4. **Modular:** modul diaktifkan bertahap sesuai milestone.
5. **Siap produksi sejak awal,** walau pengembangan saat ini hanya lokal.

## 2. Ruang lingkup

### 2.1 Dalam lingkup

Sembilan kelompok modul: Sales dan produk, Procurement dan gudang, Produksi, Quality, Delivery, Finance operasional (termasuk pengeluaran operasional), HRIS (karyawan, kontrak, jadwal dan absensi, cuti, lembur, payroll, pelatihan, dan kualifikasi personel), Dokumen dan laporan, Administrasi. Perinciannya ada di bagian 7.

### 2.2 Di luar lingkup (awal)

- Buku besar penuh, COA, dan pelaporan pajak: di luar Kulla; data keuangan keluar lewat ekspor berkas (`EXP-007`).
- Pengembangan formula (R&D) di luar pengelolaan formula yang sudah disetujui.
- Integrasi mesin otomatis (PLC/SCADA/MES). Integrasi timbangan digital adalah **\[TERBUKA\]**.
- Aplikasi mobile native (keputusan: web app). Penilaian kinerja (PDR), dokumen legal karyawan, dan rekrutmen dari modul HRIS Phoenix tidak dalam lingkup awal.
- Pemeliharaan mesin, kalibrasi alat, dan studi stabilitas **\[TERBUKA\]** apakah masuk fase berikutnya.
- Penjualan ekspor dan dokumen kepabeanan **\[TERBUKA\]**.

### 2.3 Asumsi kerja

- **\[ASUMSI\]** Satu pabrik pada tahun pertama; multi-pabrik diperhitungkan di desain data tetapi tidak dibangun.
- **\[ASUMSI\]** Bentuk fisik produk: liquid, semi-solid, dan solid. Industri: manufaktur barang konsumsi. Kategori regulasi spesifik belum dikonfirmasi dan menentukan tingkat validasi serta retensi catatan batch.
- **\[ASUMSI\]** Pengguna lantai produksi memakai tablet atau terminal genggam dengan pemindai bergaya keyboard.
- **\[ASUMSI\]** Jumlah pengguna serentak dan jumlah lini belum diketahui; dikonfirmasi sebelum SRS.

### 2.4 Batasan

Batasan teknis dan aturan lintas modul didefinisikan di AGENTS.md dan **berlaku sebagai bagian dari kebutuhan ini**. Ringkasnya: ledger stok tak berubah, transaksi atomik dan idempoten, audit atomik untuk operasi kritis, snapshot dokumen, penyimpanan file privat, PDF via Playwright, retensi 10 tahun sebagai default, dan siap produksi.

## 3. Pengguna dan role

Role bersifat awal. Hak akses per fungsi dan lingkup data ditetapkan di matriks izin (dokumen turunan). Aksi sensitif mengikuti 7.12b AGENTS.md.

| Departemen | Role | Aksi sensitif yang relevan | Pemisahan tugas |
| --- | --- | --- | --- |
| Sales | Sales Admin, Sales Manager | `Approve` SO | Pembuat SO ≠ penyetuju |
| Procurement | Purchasing, Purchasing Manager | `Approve` PR/PO | Pembuat ≠ penyetuju |
| PPIC | Perencana Produksi | `Post` reservasi, SPK | Pembuat SPK ≠ penyetuju |
| Gudang | Staf Gudang, Supervisor Gudang | `Post` penerimaan/transfer, `Adjust`, `Reprint` | `Adjust` butuh persetujuan kedua |
| Produksi | Operator Timbang, Operator Mixing/Filling/Packing, Supervisor Produksi | `Verify`, `ManualEntry` | Penimbang ≠ verifikator; produksi ≠ rilis |
| Quality Control | Analis QC, Supervisor QC | `Release` (keputusan mutu bahan/WIP), `Sign` | QC ≠ QA |
| Quality Assurance | Reviewer QA, Manajer QA | `Release` (Rilis QA), `Sign` | QA ≠ QC dan ≠ produksi |
| Delivery | Staf Logistik | `Post` DO | Konfirmasi DO hanya untuk stok Rilis |
| Finance | AR, AP, Manajer Finance | `Approve`, `Reverse` | Pembuat ≠ penyetuju |
| HR | Admin HR, Payroll | `ViewConfidential` | Data gaji hanya role tertentu |
| Administrasi | Admin Sistem | Kelola akun dan izin | Super-admin tidak mem-bypass pemisahan tugas (`SEC-006`) |
| Manajemen | Direktur, Manajer | Baca dashboard dan laporan | — |

## 4. Alur utama yang disusun ulang

Flow awal sudah menggambarkan inti proses fisik, tetapi belum utuh sebagai alur sistem. Bagian ini merapikannya tanpa mengubah tujuannya.

### 4.1 Temuan: celah pada flow awal

| # | Flow awal | Yang belum tercakup | Usulan |
| --- | --- | --- | --- |
| 1 | Dimulai dari "Gudang bahan baku" | Hulu: pesanan, perencanaan, PR, PO, penerimaan, karantina, QC bahan masuk | Tambah tahap T01–T06 |
| 2 | Gudang langsung ke penimbangan | SPK, reservasi bahan (FEFO), line clearance | Tambah T07 |
| 3 | "WIP" sebagai satu kotak | Batch bulk, QC WIP, drum, penyimpanan, alokasi lintas merek, saldo dan sisa | Pecah menjadi T10 dengan sub-tahap jelas |
| 4 | Kemasan tidak tampak | Kemasan primer, sekunder, tersier, dan label dipakai di filling/packing dan wajib ditelusuri (`TRC-002`) | Kemasan menjadi item stok sebagaimana bahan |
| 5 | In-process control tidak tampak | Pengecekan saat mixing, filling, dan packing | Masuk sebagai bagian T09, T11, T12 |
| 6 | "Pemeriksaan mutu" satu kali | Ada tiga titik QC (bahan masuk, WIP, produk jadi) ditambah IPC | Dipisah menjadi T05, T10, T13 |
| 7 | Rilis QA langsung ke pengiriman | Stok barang jadi berstatus Rilis, alokasi, dan hold check saat DO | T14 dan T15 |
| 8 | Berhenti di pengiriman | Invoice, pembayaran, AR/AP, dan rekonsiliasi | Tambah T16 |
| 9 | Hanya jalur normal | Deviasi, OOS, CAPA, komplain, recall, rework, retur, pemusnahan, opname | Alur pengecualian X1–X8 |
| 10 | Maklon tidak disebut di alur | Kepemilikan bahan dan formula, serta penagihan jasa | Atribut **pemilik** dan kategori pesanan di seluruh tahap |
| 11 | Pengiriman linear dari SO | DO dapat dibuat sebelum SO dan dikaitkan belakangan; pengiriman parsial | Alur Delivery bercabang (modul DLV) |

### 4.2 Alur terstruktur

```text
A. KOMERSIAL     T01 Sales Order
B. PENGADAAN     T02 Perencanaan -> T03 PR/PO -> T04 Penerimaan -> T05 QC bahan masuk
C. PRODUKSI      T06 Penyimpanan & reservasi -> T07 SPK & line clearance -> T08 Penimbangan
                 -> T09 Mixing (+IPC) -> T10 WIP (QC WIP, drum, alokasi)
                 -> T11 Filling (+IPC) -> T12 Packing
D. MUTU          T13 QC produk jadi -> T14 Review & Rilis QA
E. PENGIRIMAN    T15 Alokasi, DO, pengiriman (parsial)
F. KEUANGAN      T16 Invoice, pembayaran, rekonsiliasi
X. PENGECUALIAN  Deviasi, OOS, CAPA, Komplain, Recall, Rework, Retur, Pemusnahan, Opname
```

### 4.3 Tahapan utama

| ID | Tahap | Modul | Input | Output dan efek | Gerbang |
| --- | --- | --- | --- | --- | --- |
| T01 | Sales Order | SLS | Permintaan customer | SO (maklon atau produk sendiri) | Persetujuan SO |
| T02 | Perencanaan | MFG, PRC | SO, stok, formula | Rencana produksi, kebutuhan bahan | — |
| T03 | PR dan PO | PRC | Kebutuhan bahan/kemasan | PR disetujui, PO terbit | Approval independen |
| T04 | Penerimaan (parsial) | PRC | Barang dari pemasok | Lot, wadah berlabel QR, status **Karantina** | Cek kedatangan |
| T05 | QC bahan masuk | QMS | Sampel, spesifikasi | Status **Lolos / Ditolak / Hold** | Approval QC |
| T06 | Penyimpanan dan reservasi | PRC | Stok Lolos, SPK | Putaway, reservasi FEFO | Hanya Lolos |
| T07 | SPK dan line clearance | MFG | Formula versi disetujui | SPK berjalan, batch dialokasikan | Verifikasi kebersihan |
| T08 | Penimbangan | MFG | SPK, wadah bahan | Konsumsi bahan, sisa wadah tercatat | Toleransi, verifikasi kedua |
| T09 | Mixing | MFG | Bahan tertimbang | Batch bulk, hasil aktual, IPC | OOS menahan batch |
| T10 | WIP | MFG, QMS | Batch bulk | Drum berlabel, saldo per batch dan drum, status mutu | QC WIP, kompatibilitas, hold time |
| T11 | Filling | MFG | WIP, kemasan primer | Unit terisi, reject, sisa WIP | IPC, rekonsiliasi |
| T12 | Packing | MFG | Unit terisi, kemasan sekunder/tersier | Karton, palet teragregasi | Verifikasi label |
| T13 | QC produk jadi | QMS | Sampel FG | Hasil uji, status sementara | Approval QC |
| T14 | Review dan Rilis QA | QMS | Catatan batch, hasil uji, deviasi | Status **Rilis** atau Tolak/Hold | Rilis QA, tanda tangan elektronik |
| T15 | Pengiriman | DLV | Stok Rilis, SO (atau DO tanpa SO) | DO terkonfirmasi, stok keluar sekali | Hold check, hanya Rilis |
| T16 | Invoice dan pembayaran | FIN | DO/SO | Invoice parsial, pembayaran, rekonsiliasi | Approval independen |

### 4.4 Alur pengecualian

| ID | Pengecualian | Pemicu umum | Modul |
| --- | --- | --- | --- |
| X1 | Deviasi | Di luar toleransi, selisih yield, langkah tidak sesuai instruksi | QMS |
| X2 | OOS dan investigasi | Hasil uji di luar spesifikasi | QMS |
| X3 | CAPA | Dari deviasi, komplain, atau audit | QMS |
| X4 | Komplain customer | Keluhan produk terkirim | QMS, DLV |
| X5 | Recall | Hasil investigasi atau komplain serius | QMS, DLV |
| X6 | Rework | Batch atau WIP perlu diproses ulang | MFG, QMS |
| X7 | Retur (pemasok dan customer) | Bahan ditolak, produk dikembalikan | PRC, DLV, FIN |
| X8 | Pemusnahan dan opname | Sisa tidak terpakai, kedaluwarsa, selisih stok | PRC |

### 4.5 Gudang adalah lokasi, bukan modul terpisah

Gudang bahan baku, gudang kemasan, area WIP, gudang barang jadi, area karantina, dan area reject dimodelkan sebagai **lokasi dan zona** pada modul Procurement dan gudang. Status mutu (Karantina, Lolos, dan seterusnya) adalah atribut stok, **bukan** lokasi, sehingga satu mesin status melayani bahan, WIP, dan produk jadi.

### 4.6 Alur pendukung SDM (HRIS)

Alur SDM berjalan paralel dengan alur utama. Ia menyuplai tiga hal ke produksi: identitas dan atasan langsung untuk persetujuan, jadwal dan lembur untuk SPK, serta kualifikasi personel untuk langkah khusus.

```text
H01 Onboarding dan kontrak -> H02 Jadwal shift dan absensi harian
  -> H03 Cuti dan lembur (pengajuan, persetujuan atasan, saldo)
  -> H04 Penggajian bulanan (cutoff, hitung, setujui, bayar, ekspor)
H05 Pelatihan dan kualifikasi personel   (menyuplai T05, T08, T13, T14)
H06 Mutasi, sanksi, delegasi wewenang  -> H07 Terminasi (akun dinonaktifkan)
```

| ID | Tahap | Input | Output | Keterkaitan dengan alur utama |
| --- | --- | --- | --- | --- |
| H01 | Onboarding dan kontrak | Data karyawan, kontrak | Karyawan aktif, akun pengguna terhubung | Atasan langsung dipakai pada semua persetujuan |
| H02 | Jadwal shift dan absensi | Shift, roster, data kehadiran | Rekap harian | Jadwal produksi (T07 sampai T12) |
| H03 | Cuti dan lembur | Pengajuan, saldo cuti | Cuti dan lembur disetujui, saldo cuti | Lembur dapat ditautkan ke SPK |
| H04 | Penggajian bulanan | Absensi, lembur, pinjaman, profil gaji | Payroll disetujui, slip gaji, berkas ekspor | Ekspor berkas ke Finance (`EXP-001`) |
| H05 | Pelatihan dan kualifikasi | Sesi pelatihan, hasil | Kualifikasi personel aktif | T05, T08, T13, T14 sebagai syarat (`FR-HRIS-064`) |
| H06 | Mutasi, sanksi, delegasi | Pengajuan | Riwayat jabatan, delegasi aktif | Jalur persetujuan |
| H07 | Terminasi | Pengajuan, checklist keluar | Karyawan nonaktif, akun dinonaktifkan | Hak akses dan persetujuan berhenti |

## 5. Peta modul terhadap alur

### 5.1 Modul yang terkait pada tiap bagian alur

| Modul | Tahap utama | Tahap pendukung | Milestone |
| --- | --- | --- | --- |
| ADM Administrasi | — | Semua tahap (akun, izin, approval, audit) | M1 |
| DOC Dokumen dan laporan | — | Semua tahap (formulir, label QR, laporan) | M1, bertahap |
| PRC Procurement dan gudang | T03, T04, T06 | T02, T05, T11, T12, T15, X7, X8 | M2 |
| SLS Sales dan produk | T01 | T02, T15, T16 | Master M1–M2, SO M4 |
| MFG Produksi | T07–T12 | T02, T06, X6 | M2–M3 |
| QMS Quality | T05, T13, T14, X1–X5 | T09–T12 (IPC) | M2 (minimal) dan M3 |
| DLV Delivery | T15 | T14, X4, X5, X7 | M4 |
| FIN Finance operasional | T16 | T03, T04, X7, pengeluaran operasional | M5 |
| HRIS Sumber daya manusia | H01–H07 | T05, T07–T14 (jadwal, lembur, kualifikasi personel) | M6 |

### 5.2 Ketergantungan antar-modul

- **ADM, DOC, dan ledger stok** adalah fondasi; semua modul bergantung padanya.
- **PRC** bergantung pada master item dan status mutu. **MFG** bergantung pada PRC (stok Lolos dan reservasi) dan pada formula.
- **QMS** memberi status mutu ke PRC, MFG, dan DLV, sehingga mesin status dibangun sekali di fondasi.
- **DLV** bergantung pada stok Rilis (QMS) dan SO (SLS), tetapi DO boleh mendahului SO.
- **FIN** bergantung pada penerimaan (AP) dan pengiriman (AR).

### 5.3 Penyesuaian milestone yang diusulkan

Urutan di AGENTS.md menempatkan Quality di M3. Karena bahan harus berstatus Lolos sebelum ditimbang dan WIP harus berstatus Lolos sebelum difilling, ada **kebutuhan QC minimal di M2**:

- **M2 memuat:** spesifikasi bahan, pengambilan sampel, input hasil uji, approval QC, dan perubahan status (versi sederhana), serta HRIS minimal (karyawan dan kualifikasi personel) karena kualifikasi menjadi syarat aksi timbang dan approval.
- **M3 melengkapi:** QC WIP dan produk jadi, IPC terstruktur, deviasi, CAPA, komplain, tinjauan catatan batch, dan Rilis QA dengan tanda tangan elektronik.

Sebaliknya, master customer dan produk dibutuhkan sejak M1–M2 (formula, kompatibilitas merek), sementara **transaksi SO baru di M4**.

## 6. Konsep inti dan model domain

### 6.1 Entitas inti

| Entitas | Definisi | Atribut kunci |
| --- | --- | --- |
| Item | Bahan baku, kemasan, bulk/WIP, atau produk jadi | Kode, jenis, satuan dasar, shelf life/retest, kondisi simpan, densitas (bila relevan) |
| Pemilik | Siapa pemilik stok dan formula | Perusahaan sendiri atau customer maklon |
| Merek/Proyek | Penanda kompatibilitas WIP dan produk | Nama, pemilik, status |
| Lot | Kelompok bahan dari pemasok | Nomor lot pemasok, tanggal produksi/kedaluwarsa/retest, CoA |
| Batch | Hasil satu proses produksi | Nomor batch, SPK, jenis (bulk, FG), hasil aktual, densitas |
| Wadah / Drum | Unit fisik berlabel QR | ID unik, lot atau batch, kapasitas, status, lokasi |
| Lokasi | Gudang, zona, rak | Tipe, kondisi, status |
| Ledger stok | Catatan mutasi tak berubah | Jenis transaksi, kuantitas, satuan, rujukan dokumen, pelaku, waktu server |
| Saldo | Hasil hitung dari ledger | Fisik, tersedia, tereservasi, karantina per item/lot/wadah/lokasi/status/pemilik |
| Reservasi | Pencadangan stok | Pemilik (SPK atau DO), kuantitas, kedaluwarsa |
| Status mutu | Karantina, Lolos, Hold, Ditolak, Rilis | Alasan, pembuat keputusan, tanda tangan |
| Formula (berversi) | Resep bulk | Versi, status, bahan, toleransi, instruksi proses, spesifikasi IPC |
| BOM kemasan | Susunan produk jadi | Bulk/WIP yang kompatibel, kemasan primer/sekunder/tersier, label |
| SPK | Perintah produksi | Nomor, formula versi, jumlah rencana, status, rujukan SO |
| Spesifikasi (berversi) | Batas mutu | Parameter, metode, batas, berlaku untuk bahan, WIP, atau FG |
| Hasil uji | Hasil pengujian | Sampel, parameter, nilai, penilaian terhadap spesifikasi |
| Palet / Karton | Agregasi produk jadi | Kode unik, isi, batch |
| SO, DO, Invoice | Dokumen komersial | Nomor, status, baris, kuantitas terkirim dan tertagih (hasil hitung) |
| Deviasi, CAPA, Komplain | Rekaman mutu | Klasifikasi, keterkaitan batch, status, tindakan |
| Dokumen snapshot | Salinan data saat terbit | Versi template, checksum, berkas |
| Label QR | Penanda unit fisik | ID unik, cetak ulang tercatat |

### 6.2 Rantai ketertelusuran

```text
Lot bahan (pemasok) -> wadah bahan -> penimbangan (SPK) -> batch bulk -> drum WIP
  -> filling (batch FG) -> karton -> palet -> DO -> customer
```

Setiap panah adalah relasi tersimpan, dapat ditelusuri **maju dan mundur**, dan tidak putus oleh pemakaian parsial, penggabungan batch, atau rework (`TRC-001` sampai `TRC-004`). Kemasan dan label ikut ditautkan pada tahap filling dan packing.

### 6.3 Mesin status mutu

```text
Karantina -> Lolos      (keputusan QC)
Karantina -> Ditolak    (keputusan QC)
Karantina/Lolos -> Hold (QC atau QA; tidak boleh dipakai atau dikirim)
Hold -> Lolos / Ditolak (keputusan QA)
FG Lolos QC -> Rilis    (keputusan QA; hanya Rilis yang dapat dikirim)
```

Transisi didefinisikan satu kali, dipakai bahan, WIP, dan produk jadi, tidak di-cache (`QLT-001`, `QLT-005`).

### 6.4 Angka dan satuan

Kuantitas memakai `decimal` presisi tetap, satu satuan dasar per item, konversi massa-volume dengan densitas per batch, dan pembulatan di satu tempat (`UNT-001` sampai `UNT-008`).

## 7. Kebutuhan per modul

Setiap modul memakai struktur yang sama: tujuan dan keterkaitan alur, aktor, proses dan status, kebutuhan fungsional bernomor, aturan bisnis kunci, dokumen dan laporan, kriteria penerimaan, serta dependensi dan pertanyaan terbuka. Aturan teknis yang berlaku (stok, mutu, transaksi, audit, dokumen) dirujuk dengan ID dari AGENTS.md dan tidak diulang.

### 7.1 SLS — Sales dan produk

**Tujuan dan keterkaitan alur.** Mengelola customer, produk, dan pesanan. Menjadi titik awal alur (T01) dan sumber kebutuhan produksi, serta membedakan **pesanan maklon** dan **produk sendiri** sejak awal.

**Aktor.** Sales Admin, Sales Manager, PPIC (membaca kebutuhan), Finance (membaca untuk penagihan).

**Proses dan status SO.** Draft → Diajukan → Disetujui → Sebagian terkirim → Selesai. Cabang: Dibatalkan, atau ditutup paksa (short close) untuk sisa yang tidak jadi dikirim.

**Kebutuhan fungsional**

- `FR-SLS-001` \[M1/Must\] Master customer: kode, nama, alamat tagih dan kirim, kontak, termin, status, serta kategori hubungan (pelanggan produk sendiri, pemberi maklon, atau keduanya). Perubahan lewat maker-checker.
- `FR-SLS-002` \[M1/Must\] Master produk jadi: kode, nama, merek/proyek, varian dan ukuran kemasan, jenis (liquid atau semi-solid), satuan, shelf life, pemilik (sendiri atau customer maklon), status.
- `FR-SLS-003` \[M2/Must\] Master merek/proyek dan relasinya ke produk. Ini sumber data kompatibilitas WIP (`WIP-003`).
- `FR-SLS-004` \[M2/Must\] Relasi produk ke formula dan BOM aktif (versi disetujui) tanpa menyalin isinya.
- `FR-SLS-005` \[M2/Should\] Daftar harga **sederhana per customer dan produk dengan masa berlaku, IDR saja. Diskon di luar lingkup awal**.
- `FR-SLS-006` \[M1/Must\] Penonaktifan master tidak menghapus fisik dan tidak mengubah dokumen lama (snapshot).
- `FR-SLS-010` \[M4/Must\] Header SO: customer, tanggal, kategori pesanan (maklon atau produk sendiri), nomor PO customer, tanggal kirim diminta, alamat kirim, termin.
- `FR-SLS-011` \[M4/Must\] Baris SO: produk, kuantitas, satuan, harga, tanggal kirim per baris.
- `FR-SLS-012` \[M4/Must\] SO maklon mencatat bahan milik customer yang diharapkan atau diterima, dan jasa maklon yang ditagih. Alur dan dokumennya berbeda dari produk sendiri (`MKL-001`, `MKL-002`).
- `FR-SLS-013` \[M4/Must\] Persetujuan SO independen (pembuat tidak sama dengan penyetuju). Aturan persetujuan diatur lewat menu, default satu tingkat (`ADM-001`).
- `FR-SLS-014` \[M4/Must\] Dipesan, terkirim, tertagih, dan sisa per baris adalah **hasil hitung** dari DO dan invoice terkait (`DLV-003`), tidak diketik.
- `FR-SLS-015` \[M4/Must\] Revisi SO setelah disetujui membuat versi baru dengan snapshot; versi lama tetap tersimpan.
- `FR-SLS-016` \[M4/Should\] Informasi ketersediaan di layar SO: stok Rilis dan WIP kompatibel (hanya informasi, tidak mereservasi).
- `FR-SLS-017` \[M4/Should\] Membuat usulan kebutuhan produksi (draf SPK) dari SO untuk PPIC.
- `FR-SLS-018` \[M4/Must\] Short close sisa baris SO dengan alasan dan persetujuan.
- `FR-SLS-019` \[M4/Must\] SO dapat dikaitkan belakangan ke DO yang sudah ada (lihat `FR-DLV-020` sampai `FR-DLV-024`).
- `FR-SLS-020` \[M4/Could\] Pembatalan SO dengan alasan; diblokir bila sudah ada DO terkonfirmasi.

**Aturan bisnis kunci.** `MKL-001` sampai `MKL-003`, `DLV-003`, `SEC-004`.

**Dokumen dan laporan.** SO (PDF snapshot); backlog SO; SO vs pengiriman vs tagihan; penjualan per customer dan produk.

**Kriteria penerimaan**

- `AC-SLS-01` Kuantitas terkirim pada baris SO sama dengan jumlah DO terkonfirmasi yang terkait.
- `AC-SLS-02` SO yang sudah disetujui tidak dapat diubah langsung; hanya lewat revisi.
- `AC-SLS-03` Pengguna dengan akses terbatas tidak dapat melihat formula atau data customer maklon lain.

**Pertanyaan terbuka.** Harga, diskon, dan PPN pada SO; mata uang asing; batas kredit (apakah piutang jatuh tempo memblokir SO atau DO); kategori pesanan lain (sampel, internal); kontrak maklon.

### 7.2 PRC — Procurement dan gudang

**Tujuan dan keterkaitan alur.** Memasok bahan dan kemasan (T03, T04), menjaga stok dan statusnya (T06), serta menyalurkannya ke produksi. Modul ini pemilik **ledger stok**; semua modul lain menggerakkan stok melaluinya.

**Aktor.** Purchasing, PPIC, Staf dan Supervisor Gudang, QC (status mutu), Finance AP.

**Proses.** PR → persetujuan → PO → persetujuan → penerimaan parsial → **Karantina** → QC bahan masuk → Lolos → putaway → reservasi (SPK) → pengeluaran ke produksi (FEFO) → pemakaian (timbang).

**Kebutuhan fungsional**

*Master*

- `FR-PRC-001` \[M1/Must\] Master item (bahan baku, kemasan primer/sekunder/tersier, label, bulk/WIP, produk jadi, consumable): satuan dasar, konversi, densitas, shelf life atau retest, kondisi simpan, stok minimum, wajib QC atau tidak, pemilik default.
- `FR-PRC-002` \[M1/Must\] Master pemasok dengan status kualifikasi sederhana (Disetujui, Bersyarat, Diblokir, Belum dinilai). PO ke pemasok Diblokir ditolak dan Bersyarat memberi peringatan (`PRC-001`).
- `FR-PRC-003` \[M1/Must\] Master gudang, zona, dan lokasi bertingkat, dengan tipe (bahan, kemasan, WIP, barang jadi, karantina, reject) dan kondisi simpan.
- `FR-PRC-004` \[M1/Must\] Master satuan dan tabel konversi; densitas per batch untuk konversi massa-volume (`UNT-003`).

*Procurement*

- `FR-PRC-010` \[M2/Must\] PR dibuat manual, dari kebutuhan SPK, atau dari stok minimum.
- `FR-PRC-011` \[M2/Must\] Persetujuan PR independen. Status: Draft, Diajukan, Disetujui, Sebagian di-PO, Selesai, Ditolak, Batal.
- `FR-PRC-012` \[M2/Must\] PO dibuat dari satu atau beberapa PR; satu PR dapat dipecah ke beberapa PO.
- `FR-PRC-013` \[M2/Should\] PO langsung tanpa PR diizinkan dengan alasan tercatat dan persetujuan; dapat dimatikan lewat pengaturan (`PRC-002`).
- `FR-PRC-014` \[M2/Must\] Persetujuan PO (aturan persetujuan diatur lewat menu, `ADM-001`). Revisi setelah disetujui menjadi versi baru dengan snapshot.
- `FR-PRC-015` \[M2/Must\] Status PO: Draft, Disetujui, Sebagian diterima, Selesai, Ditutup, Batal. Kuantitas diterima dan sisa adalah hasil hitung dari penerimaan.
- `FR-PRC-016` \[M2/Could\] Permintaan dan perbandingan penawaran (RFQ). **\[TERBUKA\]** apakah masuk cakupan.

*Penerimaan dan karantina*

- `FR-PRC-020` \[M2/Must\] Penerimaan parsial per baris PO, dengan beberapa lot per baris. Dicatat: nomor lot pemasok, tanggal produksi, kedaluwarsa atau retest, jumlah wadah, isi per wadah, nomor surat jalan pemasok.
- `FR-PRC-021` \[M2/Must\] Toleransi kurang atau lebih terima per item. Penerimaan di luar toleransi ditolak kecuali disetujui.
- `FR-PRC-022` \[M2/Must\] Inspeksi kedatangan (kondisi wadah, segel, label, suhu) sebelum barang masuk karantina.
- `FR-PRC-023` \[M2/Must\] Setiap wadah mendapat label QR unik. Cetak dan cetak ulang tercatat (`LBL-001`, `LBL-002`).
- `FR-PRC-024` \[M2/Must\] Semua penerimaan otomatis berstatus **Karantina**. Tidak ada jalan ke Lolos selain keputusan QC (`QLT-002`).
- `FR-PRC-025` \[M2/Must\] Unggah CoA dan dokumen pendukung ke penyimpanan privat (`FIL-001` sampai `FIL-009`).
- `FR-PRC-026` \[M2/Should\] Penerimaan tanpa PO, termasuk bahan titipan customer maklon dengan pemilik = customer.
- `FR-PRC-027` \[M2/Must\] Retur ke pemasok untuk bahan Ditolak: transaksi keluar dan dokumen retur.

*Stok dan lokasi*

- `FR-PRC-030` \[M1/Must\] Ledger stok tak berubah dan saldo hasil hitung (`STK-001` sampai `STK-008`).
- `FR-PRC-031` \[M2/Must\] Putaway dengan memindai wadah dan lokasi.
- `FR-PRC-032` \[M2/Must\] Saldo per item, lot, wadah, lokasi, status mutu, dan pemilik; terlihat sebagai fisik, tersedia, tereservasi, dan karantina.
- `FR-PRC-033` \[M2/Must\] Pemakaian parsial wadah. Sisa wadah tetap stok sah dan dapat dipakai lagi.
- `FR-PRC-034` \[M2/Must\] Saran FEFO saat pengeluaran. Menyimpang dari FEFO membutuhkan alasan tercatat.
- `FR-PRC-035` \[M2/Must\] Peringatan kedaluwarsa dan retest. Wadah yang melewati batas terblokir otomatis.
- `FR-PRC-036` \[M2/Should\] Stok minimum dan usulan PR otomatis.
- `FR-PRC-037` \[M2/Must\] Pengambilan sampel QC mengurangi saldo wadah sebagai transaksi ledger jenis sampel.

*Reservasi dan pengeluaran*

- `FR-PRC-040` \[M2/Must\] Reservasi otomatis dari SPK (FEFO) dan reservasi manual dengan alasan. Reservasi mengurangi stok tersedia, bukan fisik, dan dilepas saat SPK selesai atau dibatalkan (`STK-006`).
- `FR-PRC-041` \[M2/Must\] Pengeluaran ke produksi dipandu pemindaian dan hanya menerima wadah Lolos yang belum kedaluwarsa.

*Transfer, mutasi, penyesuaian*

- `FR-PRC-050` \[M2/Must\] Transfer antar lokasi dengan pemindaian. Transfer antar pemilik dilarang kecuali lewat dokumen khusus.
- `FR-PRC-051` \[M2/Must\] Penerimaan hasil produksi (bulk/WIP dan produk jadi) ke lokasi dari modul MFG.
- `FR-PRC-052` \[M2/Must\] Penyesuaian stok dan opname membutuhkan aksi `Adjust` dan persetujuan kedua. Selisih dicatat sebagai transaksi, bukan dengan mengedit saldo.
- `FR-PRC-053` \[M2/Must\] Pemusnahan bahan atau sisa: persetujuan, berita acara, dan transaksi keluar.
- `FR-PRC-054` \[M2/Should\] Opname siklik per lokasi atau kelas item.
- `FR-PRC-055` \[M2/Must\] Koreksi hanya lewat transaksi balik (`STK-003`). Saldo awal masuk lewat opname penuh dan ledger (`OPENING_BALANCE`, `STK-009`), tanpa input langsung ke saldo.

**Aturan bisnis kunci.** `STK-001` sampai `STK-008`, `QLT-001`, `QLT-002`, `QLT-005`, `LBL-001` sampai `LBL-004`, `TRX-001` sampai `TRX-004`, `MKL-001`.

**Dokumen dan laporan.** PR, PO, bukti penerimaan barang, label QR, berita acara selisih/retur/pemusnahan, kartu stok. Laporan: stok per lot/wadah/lokasi, umur dan kedaluwarsa, PO outstanding, penerimaan, mutasi, reservasi, hasil opname.

**Kriteria penerimaan**

- `AC-PRC-01` Memindai wadah berstatus Karantina, Ditolak, atau Hold untuk keperluan timbang ditolak dengan alasan.
- `AC-PRC-02` Dua pengguna mengeluarkan dari wadah yang sama secara serentak: total pengeluaran tidak melebihi saldo dan saldo tidak negatif.
- `AC-PRC-03` Penerimaan melebihi toleransi PO ditolak; penerimaan parsial menjumlah tepat dan status PO berubah otomatis.
- `AC-PRC-04` Kartu stok per wadah menjumlah tepat ke saldo wadah.
- `AC-PRC-05` Pengiriman ulang request penerimaan yang sama tidak membuat transaksi kedua (`TRX-002`).

**Dependensi dan pertanyaan terbuka.** Kualifikasi pemasok; rencana sampling saat kedatangan dan siapa pelakunya; bahan impor dan mata uang asing; apakah gudang kemasan dikelola sama dengan gudang bahan; bahan konsinyasi dari pemasok.

### 7.3 MFG — Produksi

**Tujuan dan keterkaitan alur.** Menjalankan inti proses fisik: formula, SPK, penimbangan, mixing, WIP, filling, dan packing (T07 sampai T12), dengan hasil aktual, yield, dan ketertelusuran. WIP adalah bagian paling kritis modul ini.

**Aktor.** PPIC, Operator Timbang, Operator Mixing/Filling/Packing, Supervisor Produksi, QA (persetujuan formula), QC (IPC).

**Status SPK.** Draft → Disetujui → Bahan direservasi → Dirilis ke lantai → Berjalan → Selesai → Ditutup. Cabang: Dibatalkan.

**Kebutuhan fungsional**

*Formula dan BOM berversi*

- `FR-MFG-001` \[M2/Must\] Formula bulk berversi: kode, versi, status (Draft, Ditinjau, Aktif, Nonaktif), ukuran batch standar, bahan dan kuantitas, toleransi per bahan, hasil teoretis, densitas target.
- `FR-MFG-002` \[M2/Must\] Instruksi proses terstruktur per langkah: urutan penambahan, alat atau tangki, suhu, kecepatan, waktu, catatan.
- `FR-MFG-003` \[M2/Must\] Spesifikasi IPC per langkah atau hasil, merujuk spesifikasi di modul QMS.
- `FR-MFG-004` \[M2/Must\] Versi yang disetujui tidak dapat diubah; perubahan berarti versi baru. Hanya versi disetujui yang dapat dipakai SPK baru (`QLT-006`). Penyusun dan penyetuju berbeda orang; QA menyetujui.
- `FR-MFG-005` \[M2/Must\] BOM produk jadi berversi: bulk atau WIP yang kompatibel, kemasan primer, sekunder, tersier, label, dan jumlah per unit, karton, dan palet.
- `FR-MFG-006` \[M2/Must\] Kompatibilitas WIP: daftar merek, proyek, atau produk yang boleh memakai tiap bulk (`WIP-003`).
- `FR-MFG-007` \[M2/Must\] Formula customer maklon bersifat rahasia dengan akses terbatas (`SEC-004`, `ViewConfidential`).
- `FR-MFG-008` \[M2/Should\] Penskalaan formula untuk ukuran batch berbeda dengan alokasi sisa (`UNT-008`) dan batas kapasitas tangki.
- `FR-MFG-009` \[M3/Could\] Perbandingan antar versi formula.

*SPK dan perencanaan*

- `FR-MFG-010` \[M2/Must\] Perencanaan: usulan SPK dari SO atau PPIC dengan pemeriksaan ketersediaan bahan, kemasan, dan WIP.
- `FR-MFG-011` \[M2/Must\] Dua jenis SPK: **SPK Bulk** (mixing) dan **SPK Filling-Packing**, yang terhubung ke batch WIP yang dipakai.
- `FR-MFG-012` \[M2/Must\] SPK mengunci snapshot formula atau BOM versi tertentu, memuat kategori pesanan dan pemilik, dan menerima nomor batch otomatis; batch produk jadi bernomor sendiri sebagai turunan nomor bulk (`MFG-003`).
- `FR-MFG-013` \[M2/Must\] Persetujuan SPK independen.
- `FR-MFG-014` \[M2/Must\] Reservasi bahan otomatis (FEFO) saat SPK disetujui. Kekurangan memunculkan usulan PR.
- `FR-MFG-015` \[M2/Should\] Penjadwalan sederhana: tanggal rencana, lini, mesin, tangki, dengan peringatan konflik.

*Eksekusi: line clearance, Start, Finish*

- `FR-MFG-020` \[M2/Must\] Line clearance sebelum mulai: checklist kebersihan area dan peralatan oleh operator dan verifikasi supervisor (`Verify`).
- `FR-MFG-021` \[M2/Must\] **Start otomatis** pada tindakan pertama yang sah setelah line clearance, dan **Finish otomatis** saat hasil aktual dikonfirmasi. Waktu dari server (`TRX-007`). Definisi pemicu diputuskan pada 24 Nov 2026 (`MFG-001`).
- `FR-MFG-022` \[M3/Should\] Status kebersihan peralatan (bersih atau kotor, masa berlaku) diperiksa saat SPK dimulai. **\[TERBUKA\]**.

*Penimbangan*

- `FR-MFG-030` \[M2/Must\] Daftar timbang dari formula: target, toleransi, urutan.
- `FR-MFG-031` \[M2/Must\] Pindai wadah bahan: hanya status Lolos, belum kedaluwarsa, mengikuti FEFO. Salah pindai ditolak dengan alasan.
- `FR-MFG-032` \[M2/Must\] **Input bobot manual adalah jalur normal** (keputusan 24 Nov 2026); alasan per input tidak wajib dan bahan kritis wajib diverifikasi orang kedua (`MFG-002`). Integrasi timbangan digital adalah fase lanjut. Dicatat tare, bruto, netto.
- `FR-MFG-033` \[M2/Must\] Di luar toleransi: diblokir atau memerlukan persetujuan, dan otomatis membuat deviasi bila dilanjutkan.
- `FR-MFG-034` \[M2/Must\] Verifikasi kedua untuk bahan kritis (`Verify`) oleh orang lain.
- `FR-MFG-035` \[M2/Must\] Pemakaian parsial: sisa wadah tercatat dan tetap stok. Label wadah tertimbang (bahan, batch, bobot) dapat dicetak.
- `FR-MFG-036` \[M2/Must\] Konsumsi bahan memotong ledger secara atomik saat dikonfirmasi (`TRX-001`).

*Mixing*

- `FR-MFG-040` \[M2/Must\] Eksekusi instruksi langkah demi langkah. Urutan penambahan divalidasi terhadap hasil timbang.
- `FR-MFG-041` \[M2/Must\] Parameter aktual per langkah (suhu, kecepatan, waktu, alat atau tangki) dengan peringatan jika di luar batas.
- `FR-MFG-042` \[M2/Must\] IPC terstruktur (mis. pH, viskositas, penampilan, bobot jenis sesuai spesifikasi). Hasil di luar spesifikasi menahan batch.
- `FR-MFG-043` \[M2/Must\] Hasil aktual bulk: kuantitas (kg dan atau L), densitas, dan pembagian ke drum.
- `FR-MFG-044` \[M2/Must\] Output membentuk **batch bulk berstatus Karantina** menunggu QC WIP.

*WIP: saldo, drum, pemakaian parsial*

- `FR-MFG-050` \[M2/Must\] Setiap drum memiliki ID dan QR unik, batch, produk bulk, kapasitas, lokasi, dan status mutu (`WIP-001`).
- `FR-MFG-051` \[M2/Must\] Saldo per batch dan per drum real-time dari ledger (`WIP-002`).
- `FR-MFG-052` \[M2/Must\] Pemakaian parsial oleh banyak SPK filling. Setiap pemakaian tercatat: siapa, kapan, untuk SPK apa.
- `FR-MFG-053` \[M2/Must\] Alokasi WIP ke SPK filling agar tidak dipakai ganda oleh dua departemen.
- `FR-MFG-054` \[M2/Must\] Alokasi ke produk atau merek yang tidak kompatibel ditolak (`WIP-003`).
- `FR-MFG-055` \[M2/Must\] Sisa WIP sesudah filling kembali ke drum atau drum baru dan tercatat sebagai stok sah (`WIP-004`).
- `FR-MFG-056` \[M2/Must\] Penggabungan batch atau drum dengan relasi induk-anak, hanya untuk produk bulk yang sama dan berstatus Lolos, dengan persetujuan QA (`WIP-005`, `WIP-008`).
- `FR-MFG-057` \[M2/Must\] Hold time WIP: peringatan sebelum habis dan blokir sesudahnya (`WIP-006`).
- `FR-MFG-058` \[M2/Must\] Transfer drum antar lokasi dan sampling WIP yang mengurangi saldo.
- `FR-MFG-059` \[M3/Should\] Laporan umur dan saldo WIP, termasuk WIP yang lama tidak terpakai.

*Filling*

- `FR-MFG-060` \[M3/Must\] Mulai filling dari SPK Filling-Packing dengan memindai drum WIP (Lolos, kompatibel, dalam hold time).
- `FR-MFG-061` \[M3/Must\] Konsumsi WIP secara parsial dan pindai kemasan primer (botol, tutup, tube) beserta lot-nya.
- `FR-MFG-062` \[M3/Must\] Catat jumlah terisi, reject, sampel, sisa WIP, dan parameter mesin.
- `FR-MFG-063` \[M3/Must\] IPC filling: volume atau berat isi, kebocoran, kode batch yang tercetak.
- `FR-MFG-064` \[M3/Must\] Nomor batch produk jadi dan tanggal kedaluwarsa dihitung dari aturan yang ditetapkan. Nomor batch produk jadi tersendiri, diturunkan dari nomor batch bulk (`MFG-003`).
- `FR-MFG-065` \[M3/Must\] Rekonsiliasi: WIP dipakai harus sama dengan terisi, reject, sampel, dan sisa. Selisih di atas ambang memicu investigasi (`WIP-007`).

*Packing*

- `FR-MFG-070` \[M3/Must\] Pindai kemasan sekunder, tersier, dan label beserta lot. Verifikasi label (produk, batch, kedaluwarsa) sebelum lanjut.
- `FR-MFG-071` \[M3/Must\] Agregasi unit → karton → palet dengan kode atau QR unik.
- `FR-MFG-072` \[M3/Must\] Rekonsiliasi kemasan: dikeluarkan sama dengan terpakai, reject, sisa, dan dimusnahkan.
- `FR-MFG-073` \[M3/Must\] Hasil packing menjadi stok produk jadi berstatus menunggu QC.

*Hasil, yield, penutupan, rework*

- `FR-MFG-080` \[M3/Must\] Hasil aktual per tahap dibanding teoretis, dengan yield dan ambang. Di bawah ambang memicu investigasi.
- `FR-MFG-081` \[M3/Must\] SPK hanya dapat ditutup setelah rekonsiliasi lengkap dan deviasi terkait terdaftar.
- `FR-MFG-082` \[M3/Should\] Rework lewat SPK khusus dengan persetujuan QA dan ketertelusuran ke batch asal (`TRC-003`).
- `FR-MFG-083` \[M3/Must\] **Catatan batch elektronik** terkompilasi otomatis dari seluruh data timbang, mixing, filling, packing, IPC, dan rekonsiliasi untuk ditinjau QA.

**Aturan bisnis kunci.** `STK-001` sampai `STK-008`, `QLT-002`, `QLT-006`, `WIP-001` sampai `WIP-007`, `TRC-001` sampai `TRC-004`, `TRX-001` sampai `TRX-007`, `SEC-003`, `MKL-001`.

**Dokumen dan laporan.** SPK, catatan penimbangan, catatan mixing, label drum dan kartu WIP, catatan filling, catatan packing, catatan batch. Laporan: yield per tahap dan per produk, saldo dan umur WIP, rekonsiliasi, produksi harian, penggunaan bahan.

**Kriteria penerimaan**

- `AC-MFG-01` Memindai bahan non-Lolos atau kedaluwarsa untuk timbang ditolak.
- `AC-MFG-02` Satu drum dipakai tiga SPK filling: saldo akhir sama dengan saldo awal dikurangi seluruh pemakaian dan sisa yang tercatat.
- `AC-MFG-03` Alokasi WIP ke merek yang tidak kompatibel ditolak.
- `AC-MFG-04` Selisih rekonsiliasi di atas ambang menahan penutupan SPK.
- `AC-MFG-05` Dari satu karton, penelusuran mundur sampai lot bahan baku selesai dalam satu pencarian (`TRC-001`).
- `AC-MFG-06` Perubahan formula setelah SPK dibuat tidak mengubah SPK yang berjalan (snapshot).
- `AC-MFG-07` Dua operator memakai drum yang sama secara serentak: tidak ada pemakaian ganda dan saldo tidak negatif.

**Dependensi dan pertanyaan terbuka.** Pemicu Start dan Finish; integrasi timbangan digital; format nomor batch dan hubungan batch bulk dengan batch FG; aturan penggabungan batch; pengelolaan status kebersihan alat; master lini, mesin, dan tangki; kualifikasi operator untuk langkah tertentu (terkait modul SUP); jumlah dan jenis IPC yang wajib.

### 7.4 QMS — Quality

**Tujuan dan keterkaitan alur.** Menegakkan mutu pada tiga titik (bahan masuk T05, WIP T10, produk jadi T13), memutuskan Rilis QA (T14), dan mengelola pengecualian: deviasi, OOS, CAPA, dan komplain (X1 sampai X5). Modul ini pemilik **mesin status mutu**.

**Aktor.** Analis QC, Supervisor QC, Reviewer QA, Manajer QA, Supervisor Produksi (IPC), Sales dan Delivery (komplain).

**Proses.** Spesifikasi → sampling → hasil uji → penilaian otomatis terhadap spesifikasi → approval QC → status mutu. Untuk produk jadi: tinjauan catatan batch → keputusan **Rilis QA** dengan tanda tangan elektronik.

**Kebutuhan fungsional**

*Master dan spesifikasi*

- `FR-QMS-001` \[M2/Must\] Master parameter uji dan metode uji.
- `FR-QMS-002` \[M2/Must\] Spesifikasi berversi untuk bahan, bulk/WIP (per formula), dan produk jadi: parameter, metode, satuan, batas (minimum, maksimum, target, atau kualitatif). Disetujui QA; versi yang disetujui tidak dapat diubah (`QLT-006`).
- `FR-QMS-003` \[M3/Should\] Rencana sampling: jumlah sampel dan titik pengambilan per jenis item.

*QC bahan masuk (versi minimal di M2)*

- `FR-QMS-010` \[M2/Must\] Permintaan sampling otomatis saat penerimaan. Pengambilan sampel mengurangi saldo wadah (`FR-PRC-037`).
- `FR-QMS-011` \[M2/Must\] Input hasil uji per parameter dengan penilaian otomatis terhadap spesifikasi. Hasil di luar spesifikasi ditandai OOS.
- `FR-QMS-012` \[M2/Must\] Approval QC oleh orang berbeda dari penginput hasil (`SEC-003`), menghasilkan status Lolos, Ditolak, atau Hold.
- `FR-QMS-013` \[M2/Must\] Pembandingan CoA pemasok dengan hasil uji internal sebelum keputusan.
- `FR-QMS-014` \[M2/Must\] Perubahan status mutu dan riwayatnya tersimpan **dalam transaksi yang sama** (`AUD-002`); bila gagal, status tidak berubah.
- `FR-QMS-015` \[M3/Should\] Uji ulang bahan yang mendekati tanggal retest; hasil dapat memperpanjang masa pakai.

*IPC, QC WIP, dan QC produk jadi*

- `FR-QMS-020` \[M3/Must\] IPC terstruktur pada mixing, filling, dan packing, terhubung ke spesifikasi dan ke eksekusi di MFG.
- `FR-QMS-021` \[M3/Must\] QC WIP: sampling, hasil, dan approval QC menentukan status batch dan drum.
- `FR-QMS-022` \[M3/Must\] QC produk jadi per batch: sampel, hasil, dan approval QC.
- `FR-QMS-023` \[M3/Should\] Sampel pertinggal (retain sample), opsional per item lewat flag (`QLT-007`).
- `FR-QMS-024` \[M3/Must\] OOS otomatis menahan batch dan membuka investigasi (`QLT-004`). Prosedur investigasi OOS dan aturan uji ulang **mengikuti SOP yang ada**.

*Tinjauan dan Rilis QA*

- `FR-QMS-030` \[M3/Must\] Tinjauan catatan batch dengan daftar periksa kelengkapan otomatis: timbang, mixing, IPC, filling, packing, rekonsiliasi, hasil QC, dan status deviasi.
- `FR-QMS-031` \[M3/Must\] Keputusan QA: Rilis, Tolak, atau Hold dengan alasan, dengan **tanda tangan elektronik** yang memerlukan autentikasi ulang (`AUD-003`).
- `FR-QMS-032` \[M3/Must\] Pemisahan tugas: QC, QA, dan produksi untuk batch yang sama harus orang berbeda; sistem menolak pelanggarannya (`SEC-003`, `QLT-003`).
- `FR-QMS-033` \[M3/Must\] Rilis mengubah stok produk jadi menjadi **Rilis**, sehingga dapat dialokasikan dan dikirim (`DLV-005`).
- `FR-QMS-034` \[M3/Should\] Sertifikat analisis produk jadi untuk customer, opsional per customer lewat flag (`QLT-007`).

*Deviasi*

- `FR-QMS-040` \[M3/Must\] Pelaporan deviasi terencana atau tidak terencana, terhubung ke batch, SPK, langkah, peralatan, dan kejadian.
- `FR-QMS-041` \[M3/Must\] Pembuatan otomatis dari kejadian sistem: di luar toleransi timbang, selisih rekonsiliasi atau yield, dan OOS.
- `FR-QMS-042` \[M3/Must\] Klasifikasi **tiga tingkat (minor, major, kritis) mengikuti SOP yang ada** dan **penilaian dampak otomatis** lewat ketertelusuran: batch dan customer terdampak.
- `FR-QMS-043` \[M3/Must\] Investigasi, akar penyebab, disposisi (rilis, rework, tolak), persetujuan QA, dan penutupan. Deviasi terbuka memblokir Rilis QA batch terkait.

*CAPA*

- `FR-QMS-050` \[M3/Must\] CAPA dari deviasi, komplain, atau audit: tindakan korektif dan preventif, penanggung jawab, tenggat, dan bukti.
- `FR-QMS-051` \[M3/Must\] Pemeriksaan efektivitas, status, pengingat jatuh tempo, dan eskalasi.

*Komplain*

- `FR-QMS-060` \[M3/Must\] Penerimaan komplain: customer, produk, batch, uraian, tingkat keparahan, lampiran.
- `FR-QMS-061` \[M3/Must\] Investigasi lewat ketertelusuran (batch, bahan, catatan batch, komplain serupa), terhubung ke deviasi dan CAPA.
- `FR-QMS-062` \[M3/Must\] Tanggapan ke customer dan penutupan; tren komplain per produk, bahan, dan pemasok.
- `FR-QMS-063` \[M3/Should\] Pemicu recall dan **simulasi recall** yang menghasilkan batch, kuantitas, dan customer terdampak (`TRC-004`).
- `FR-QMS-070` \[M3/Could\] Laporan tren OOS, deviasi, dan kinerja pemasok.

**Aturan bisnis kunci.** `QLT-001` sampai `QLT-006`, `AUD-001` sampai `AUD-005`, `SEC-003`, `SEC-006`, `TRC-001` sampai `TRC-004`.

**Dokumen dan laporan.** Laporan hasil uji, sertifikat analisis (bahan dan produk jadi), laporan deviasi, formulir CAPA, laporan komplain, catatan batch terkompilasi, keputusan Rilis QA, laporan simulasi recall.

**Kriteria penerimaan**

- `AC-QMS-01` Penyetuju QC tidak boleh sama dengan penginput hasil, dan QA tidak boleh sama dengan QC untuk batch yang sama.
- `AC-QMS-02` Hasil di luar spesifikasi menahan batch dan membuka investigasi otomatis.
- `AC-QMS-03` Batch dengan deviasi terbuka tidak dapat dirilis.
- `AC-QMS-04` Kegagalan di tengah perubahan status tidak meninggalkan status atau riwayat setengah jadi.
- `AC-QMS-05` Simulasi recall dari satu lot bahan menghasilkan daftar batch, kuantitas, dan customer terdampak.
- `AC-QMS-06` Rilis QA hanya dapat dilakukan dengan tanda tangan elektronik yang meminta autentikasi ulang.
- `AC-QMS-07` Perubahan Hold berlaku seketika di gudang, produksi, dan pengiriman (tidak ada cache).

**Dependensi dan pertanyaan terbuka.** Kategori produk dan regulasi yang berlaku (menentukan tingkat validasi); skema klasifikasi deviasi; sampel pertinggal; studi stabilitas; pengendalian perubahan (change control); audit pemasok; kalibrasi alat uji; wajib atau tidaknya sertifikat analisis produk jadi; kualifikasi analis.

### 7.5 DLV — Delivery

**Tujuan dan keterkaitan alur.** Mengirim produk Rilis ke customer (T15) dengan dua kebutuhan khusus: **pengiriman parsial** dari satu SO, dan **DO yang dibuat sebelum SO** lalu dikaitkan belakangan **tanpa transaksi stok ganda**.

**Aktor.** Staf Logistik, Sales Admin, Supervisor Gudang, Finance (membaca untuk penagihan), QA (hold dan recall).

**Status DO.** Draft → Dialokasikan → Dipicking → Terkonfirmasi (stok keluar) → Diterima customer. Status tambahan: **Menunggu SO** (DO tanpa SO). Cabang: Dibatalkan sebelum konfirmasi; retur sesudahnya.

**Kebutuhan fungsional**

*Alokasi, picking, DO*

- `FR-DLV-010` \[M4/Must\] Alokasi stok **Rilis** ke DO atau baris SO dengan FEFO. Pengalokasian ke batch tertentu atas permintaan customer **\[TERBUKA\]**.
- `FR-DLV-011` \[M4/Must\] Picking dipandu pemindaian palet, karton, atau unit; hanya stok Rilis yang diterima.
- `FR-DLV-012` \[M4/Must\] DO parsial dari SO: kuantitas per DO tidak melebihi sisa SO.
- `FR-DLV-013` \[M4/Must\] DO multi-baris dan multi-batch, dengan packing list.
- `FR-DLV-014` \[M4/Must\] **Konfirmasi DO adalah satu-satunya transaksi stok keluar** (`DLV-001`). Atomik dan idempoten (`TRX-001`, `TRX-002`).
- `FR-DLV-015` \[M4/Must\] Pemeriksaan hold saat konfirmasi: batch yang berstatus Hold atau ditarik setelah alokasi memblokir DO.
- `FR-DLV-016` \[M4/Must\] Data pengiriman (ekspedisi, kendaraan, nomor resi, tanggal) dan unggah bukti terima.
- `FR-DLV-017` \[M4/Must\] Pembatalan DO sebelum konfirmasi melepas alokasi. Sesudah konfirmasi, hanya lewat transaksi balik (`Reverse`) atau retur.

*DO sebelum SO dan pengaitan belakangan*

- `FR-DLV-020` \[M4/Must\] DO dapat dibuat **sebelum SO ada**. Statusnya "Menunggu SO" dan stok sudah keluar sekali saat konfirmasi.
- `FR-DLV-021` \[M4/Must\] Daftar kerja DO yang belum terkait SO, dengan umur. Batas default 14 hari dan dapat dikonfigurasi (`DLV-006`).
- `FR-DLV-022` \[M4/Must\] Pengaitan DO ke SO belakangan memvalidasi customer, produk, dan kuantitas (tidak melebihi sisa SO). Pengaitan **tidak membuat transaksi stok** (`DLV-002`).
- `FR-DLV-023` \[M4/Must\] Setelah pengaitan, kuantitas terkirim pada SO dihitung otomatis dari DO terkait (`DLV-003`). Satu DO boleh dikaitkan ke beberapa SO dengan persetujuan (`DLV-006`).
- `FR-DLV-024` \[M4/Must\] Pengaitan dan pembatalannya tercatat di audit trail dan tidak dapat dihapus; pembatalan pengaitan butuh persetujuan.

*Retur, maklon, recall, penagihan*

- `FR-DLV-030` \[M4/Must\] Retur customer: penerimaan kembali berstatus Karantina atau Hold, investigasi, dan transaksi balik.
- `FR-DLV-031` \[M4/Should\] Pengiriman non-penjualan (sampel, internal).
- `FR-DLV-032` \[M4/Should\] Pengiriman maklon: pengembalian bahan titipan atau sisa ke customer (pemilik = customer).
- `FR-DLV-033` \[M4/Must\] DO terkonfirmasi menjadi dasar invoice parsial (lihat `FR-FIN-010`).
- `FR-DLV-034` \[M4/Must\] Surat jalan PDF dari snapshot dengan format sesuai formulir.
- `FR-DLV-040` \[M4/Should\] Dari hasil telusur maju, menghasilkan daftar customer dan DO terdampak untuk penarikan produk.

**Aturan bisnis kunci.** `DLV-001` sampai `DLV-005`, `QLT-002`, `QLT-005`, `STK-001` sampai `STK-008`, `TRX-001` sampai `TRX-004`, `MKL-001`.

**Dokumen dan laporan.** Surat jalan/DO, packing list, bukti terima. Laporan: DO outstanding, DO belum terkait SO dan umurnya, pengiriman per customer dan batch, ketepatan waktu kirim.

**Kriteria penerimaan**

- `AC-DLV-01` Stok produk non-Rilis tidak dapat dialokasikan atau dikirim.
- `AC-DLV-02` Konfirmasi DO mengurangi stok tepat sekali, termasuk bila request terkirim ulang.
- `AC-DLV-03` Pengaitan DO ke SO tidak mengubah saldo stok sama sekali.
- `AC-DLV-04` Pengaitan dengan kuantitas melebihi sisa SO ditolak.
- `AC-DLV-05` Batch yang di-Hold setelah alokasi memblokir konfirmasi DO.
- `AC-DLV-06` Pengiriman parsial berulang dari satu SO menjumlah tepat ke kuantitas terkirim SO.

**Dependensi dan pertanyaan terbuka.** Alasan DO mendahului SO (darurat atau rutin) dan batas waktu pengaitan; integrasi ekspedisi; pengiriman ekspor; apakah customer dapat meminta batch tertentu; aturan pengaitan satu DO ke beberapa SO.

### 7.6 FIN — Finance operasional

**Tujuan dan keterkaitan alur.** Menutup alur dari pengiriman sampai uang (T16) dan dari penerimaan barang sampai pembayaran pemasok. Kulla memegang **dokumen operasional** (invoice, pembayaran, AR dan AP); buku besar dan pajak berada di luar Kulla; software akuntansi belum ditentukan sehingga data keluar lewat ekspor berkas (`EXP-007`).

**Aktor.** Staf AR, Staf AP, Manajer Finance, Sales Admin (membaca), Purchasing (membaca).

**Proses.** AR: DO terkonfirmasi → invoice parsial → persetujuan → penerbitan → pembayaran (parsial atau penuh) → clearance → invoice lunas. AP: penerimaan → tagihan pemasok → pencocokan tiga arah → persetujuan → pembayaran → clearance. Dokumen final diekspor ke Excel atau CSV berpipa.

**Kebutuhan fungsional**

*Master dan konfigurasi*

- `FR-FIN-001` \[M5/Must\] Master bank dan kas, metode pembayaran, termin, kode pajak, dan periode. Mata uang IDR saja; PPN dicatat per baris dengan kode pajak (`FIN-002`).

*Piutang (AR)*

- `FR-FIN-010` \[M5/Must\] **Invoice parsial** dari DO terkonfirmasi atau baris SO. Setiap baris invoice merujuk baris DO atau SO sehingga satu pengiriman tidak dapat ditagih dua kali (`DLV-004`).
- `FR-FIN-011` \[M5/Must\] Produk sendiri ditagih per pengiriman dan maklon per termin (`FIN-001`). Faktur pajak berada di luar Kulla.
- `FR-FIN-012` \[M5/Must\] Dua jenis invoice: **barang** (produk sendiri) dan **jasa maklon** (`MKL-002`).
- `FR-FIN-013` \[M5/Should\] Uang muka **diperlakukan sebagai termin tipe uang muka pada pesanan maklon dan dikurangkan pada invoice akhir**.
- `FR-FIN-014` \[M5/Must\] Nota kredit dan koreksi lewat dokumen balik, dengan persetujuan independen.
- `FR-FIN-015` \[M5/Must\] Persetujuan dan penerbitan invoice dengan snapshot, penomoran, dan PDF (`DOC-001`).
- `FR-FIN-016` \[M5/Must\] Saldo piutang per customer, aging, tanggal jatuh tempo, dan status.
- `FR-FIN-017` \[M5/Must\] Penerimaan pembayaran dengan alokasi ke satu atau banyak invoice, termasuk pembayaran parsial.
- `FR-FIN-018` \[M5/Must\] **Clearance:** pembayaran berstatus belum clear sampai dikonfirmasi bank; hanya pembayaran yang clear menutup invoice. Clearance ditandai manual oleh Finance dengan tanggal clear (`FIN-003`).
- `FR-FIN-019` \[M5/Should\] Penyesuaian atau penghapusan selisih kecil dengan persetujuan.
- `FR-FIN-020` \[M5/Should\] Pengingat jatuh tempo dan peringatan (bukan blokir) pada SO dan DO bagi customer menunggak (`FIN-004`).

*Hutang (AP)*

- `FR-FIN-030` \[M5/Must\] Tagihan pemasok dari penerimaan atau PO dengan **pencocokan tiga arah** (PO, penerimaan, invoice pemasok). Selisih harus disetujui.
- `FR-FIN-031` \[M5/Must\] Aging AP, jadwal pembayaran, dan persetujuan pembayaran independen.
- `FR-FIN-032` \[M5/Must\] Pembayaran parsial dan clearance dengan bukti.
- `FR-FIN-033` \[M5/Should\] Retur ke pemasok menghasilkan nota debit.

*Rekonsiliasi dengan akuntansi existing*

- `FR-FIN-040` \[M5/Must\] **Ekspor Excel atau CSV berdelimiter pipa (`|`)** untuk invoice, tagihan pemasok, pembayaran, dan stok, memakai templat ekspor yang dapat dikonfigurasi (urutan kolom, judul, format). Tidak ada integrasi dengan software akuntansi (`EXP-001`, `EXP-002`).
- `FR-FIN-041` \[M5/Must\] Setiap dokumen yang diekspor ditandai (sudah atau belum diekspor), dan setiap ekspor mencatat periode, jumlah baris, **total kontrol**, dan checksum berkas (`EXP-003`, `EXP-004`).
- `FR-FIN-042` \[M5/Must\] Ekspor dapat diulang tanpa duplikasi; ekspor ulang menggantikan ekspor sebelumnya. Kegagalan ekspor tidak mengubah dokumen operasional (`EXP-003`, `EXP-005`).
- `FR-FIN-043` \[M5/Must\] **Laporan status ekspor dan total kontrol** per periode sebagai pengganti rekonsiliasi. Dokumen yang sudah diekspor dikoreksi lewat dokumen koreksi, bukan dengan mengubah dokumen asal (`EXP-006`).
- `FR-FIN-044` \[M5/Must\] Penguncian periode dikelola lokal di Kulla: dokumen tidak dapat diposting atau diubah pada periode yang ditutup (`EXP-008`).
- `FR-FIN-045` \[M5/Could\] Impor status pembayaran atau data bank dari berkas CSV berpipa atau Excel.

*Pengeluaran operasional (dipindah dari modul pendukung)*

- `FR-FIN-050` \[M5/Must\] Pengeluaran operasional: pengajuan, reimbursement, uang muka dinas, dan kas kecil, dengan lampiran bukti dan persetujuan independen.
- `FR-FIN-051` \[M5/Should\] Kas kecil per dana beserta rekonsiliasinya, dan penyelesaian uang muka.
- `FR-FIN-052` \[M5/Must\] Kategori pengeluaran dan batas persetujuan bertingkat**, diisi lewat menu**.

**Aturan bisnis kunci.** `DLV-003`, `DLV-004`, `MKL-002`, `EXP-001` sampai `EXP-008`, `UNT-001`, `UNT-007`, `UNT-008`, `TRX-002`, `TRX-003`, `AUD-002`, `SEC-003`.

**Dokumen dan laporan.** Invoice, nota kredit dan debit, bukti penerimaan pembayaran, voucher pembayaran, aging AR dan AP, rekonsiliasi, outstanding per customer dan pemasok.

**Kriteria penerimaan**

- `AC-FIN-01` Satu baris DO tidak dapat ditagih melebihi kuantitas terkirim, dan tidak dapat ditagih dua kali.
- `AC-FIN-02` Pembayaran parsial yang dialokasikan ke beberapa invoice menjumlah tepat ke nilai pembayaran (alokasi sisa, `UNT-008`).
- `AC-FIN-03` Pengiriman ulang request pembayaran atau invoice tidak menggandakan dokumen (`TRX-002`).
- `AC-FIN-04` Kegagalan ekspor tidak mengubah status dokumen operasional dan ekspor dapat diulang tanpa duplikasi.
- `AC-FIN-05` Laporan status ekspor menunjukkan dokumen yang sudah dan belum diekspor beserta total kontrol untuk periode yang dipilih.

**Dependensi dan pertanyaan terbuka.** Penerbitan faktur pajak (di luar Kulla); mata uang asing; uang muka; denda keterlambatan; batas kredit; aturan pembulatan pajak (`UNT-007`).

**Rujukan logika (Phoenix).** `InvoiceClientService`, `AccountReceiveableService`, `AccountPayableAgingService`, `BankPaymentService`, `BankReceivedService`, `JournalEntryService`, `ReconcileService`, hanya sebagai sumber aturan bisnis (AGENTS.md bagian 10).

### 7.7 HRIS — Sumber daya manusia

**Tujuan dan keterkaitan alur.** Mengelola data karyawan dan proses yang menyentuhnya: kontrak, jadwal dan absensi, cuti, lembur, payroll, serta pelatihan dan kualifikasi. Modul ini berada **di luar jalur nilai utama** (T01 sampai T16), tetapi menyuplai tiga hal ke alur produksi: identitas dan atasan langsung untuk persetujuan, jadwal dan lembur untuk SPK, dan **kualifikasi personel** untuk langkah yang membutuhkan keahlian khusus. Pengerjaan lengkap mengikuti M6, tetapi \*\*HRIS minimal (karyawan dan kualifikasi personel) dibangun di M2\*\* karena kualifikasi menjadi syarat aksi produksi dan mutu. Logika bisnis diambil dari modul HRIS PhoenixERP lalu disesuaikan dengan aturan Kulla. Alurnya ada di bagian 4.6.

**Aktor.** Admin HR, Staf Payroll, atasan langsung, karyawan (pengajuan mandiri), Supervisor Produksi (jadwal dan lembur), QA (kualifikasi), Finance (pembayaran gaji).

**Cakupan dan prioritas**

| Area | Prioritas | Rujukan di Phoenix |
| --- | --- | --- |
| Karyawan, kontrak, organisasi, atasan langsung | Must | `EmployeeBasicInfo`, `EmployeeContract`, `Family`, `JobGrade`, `JobTitle`, `ReportsTo` |
| Shift dan hari libur | Must | `MasterWorkingTime`, `Holiday` |
| Absensi | Must | `AttendanceService` |
| Cuti (jenis, saldo, cuti bersama) | Must | `LeaveService`, `LeaveBalance`, `MassLeave` |
| Lembur | Must | `OvertimeService` |
| Payroll (komponen, jaminan sosial, cutoff; hanya mencatat dan mengekspor) | Must** (tanpa rumus pajak)** | `Payroll*`, `SalaryProcess*` |
| Pinjaman karyawan | Should | `EmployeeLoan` |
| Pelatihan dan kualifikasi personel | Must (syarat aksi produksi dan mutu; M2) | `Training*`; kualifikasi dibangun baru |
| Mutasi, sanksi, terminasi, delegasi wewenang | Should | `Promotion`, `Demotion`, `Rotation`, `Sanction`, `Termination`, `DOA` |
| Asuransi kesehatan, layanan mandiri karyawan | Could | `EmployeeHealthInsurance`, `EmployeeServiceRequest` |
| Penilaian kinerja (PDR), dokumen legal, rekrutmen | Di luar lingkup awal | `PDR*`, `Legal*` |

**Logika yang diambil dari Phoenix dan penyesuaiannya**

| Topik | Logika di Phoenix | Penyesuaian di Kulla |
| --- | --- | --- |
| Absensi | Karyawan memiliki jam kerja (ada default bila kosong). Terlambat adalah selisih jam masuk aktual terhadap jam masuk shift. Pulang melewati jam keluar menjadi kandidat lembur. Ada pengecekan belum clock-out dan lokasi (lintang dan bujur) | Mendukung **shift lintas tengah malam** dan toleransi keterlambatan. Sumber data hanya impor berkas dan input manual beralasan (keputusan 24 Nov 2026), tanpa perangkat atau aplikasi mobile. Data mentah tidak diubah; rekap harian dihitung darinya |
| Cuti | Jenis cuti memiliki atribut: mengurangi saldo, berbayar, masa kerja minimum, durasi minimum dan maksimum, jatah per tahun, carry-over, batas hari per bulan, dan grade. Saldo per karyawan per jenis per tahun dengan tanggal kedaluwarsa. Pengurangan terjadi saat persetujuan akhir: carry-over lebih dulu, lalu tahun berjalan. Ada cuti bersama massal | Saldo lewat **buku besar cuti yang tidak dapat diubah** (pola yang sama dengan ledger stok). Saldo tidak boleh negatif untuk jenis yang mengurangi saldo (di Phoenix sisa hari yang tidak tertutup saldo tidak dicegah). Hari libur dan hari non-kerja dikecualikan dari total hari. Pembatalan berupa transaksi balik |
| Lembur | Pengajuan dengan jam dan alasan, disetujui atasan. Lembur yang disetujui diubah menjadi saldo hari libur pengganti (CDO) lewat prosedur tersimpan, bukan dibayar | Kompensasi **dibayar lewat payroll saja (keputusan 24 Nov 2026), tanpa CDO. Tarif lewat aturan yang dikonfigurasi. Tautan opsional ke SPK. Lembur dibayar tepat se**kali |
| Payroll | Komponen gaji beratribut (kena pajak, prorata, tampil di slip). Grup payroll berisi tunjangan dan potongan (persen atau nominal). Aturan jaminan sosial (porsi karyawan dan perusahaan, batas upah, kena pajak). PTKP dan periode cutoff. Proses bulanan menghasilkan bruto, biaya jabatan, netto, PTKP, PKP, pajak setahun dan sebulan | Hasil disimpan sebagai **baris komponen**, bukan kolom tetap per komponen (Phoenix memiliki kolom bernama komponen tertentu). Proses berstatus dan tidak dapat diubah setelah disetujui. **Keputusan 24 Nov 2026: payroll hanya mencatat dan mengekspor, tanpa rumus pajak. Rumus pajak Phoenix berada di prosedur tersimpan yang tidak ada di repositori** |
| Pinjaman | Kategori (bunga per bulan, korporat atau bukan), jumlah, tanggal, jumlah cicilan, mulai pembayaran, sisa, pelunasan awal | Jadwal cicilan eksplisit. Potongan payroll mengurangi sisa pada transaksi yang sama |
| Persetujuan | Setiap pengajuan memakai template persetujuan dan atasan langsung; ada delegasi wewenang | Memakai persetujuan independen bersama (`FR-ADM-006`) dan delegasi; pembuat tidak menyetujui miliknya sendiri |
| Terminasi | Jenis (resign, pensiun, meninggal, sanksi), checklist keluar, wawancara keluar | Terminasi dengan checklist, termasuk menonaktifkan akun pengguna. Wawancara keluar berstatus Could |
| Pelatihan | Permintaan pelatihan, ikatan dinas, pembayaran, dan sesi berbagi | Berfokus pada **catatan pelatihan dan kualifikasi personel** sebagai syarat aksi produksi dan mutu, bukan anggaran pelatihan |

**Kebutuhan fungsional**

*Karyawan, kontrak, organisasi*

- `FR-HRIS-001` \[M6/Must\] Master karyawan: identitas, kontak, departemen, jabatan, grade, status kerja, tanggal masuk, atasan langsung, rekening bank, nomor identitas pajak dan jaminan sosial. Satu karyawan terhubung ke satu akun pengguna.
- `FR-HRIS-002` \[M6/Must\] Data pribadi dan gaji dilindungi `ViewConfidential`. Daftar menampilkan data minimal, dan perubahan data sensitif tercatat di audit.
- `FR-HRIS-003` \[M6/Must\] Kontrak kerja (jenis, tanggal mulai dan akhir, berkas) dengan peringatan sebelum kontrak berakhir.
- `FR-HRIS-004` \[M6/Must\] Struktur organisasi: departemen, jabatan, dan grade. Atasan langsung menjadi dasar persetujuan.
- `FR-HRIS-005` \[M6/Should\] Keluarga dan tanggungan (untuk PTKP dan jaminan kesehatan). Pendidikan dan pengalaman berstatus Could.
- `FR-HRIS-006` \[M6/Should\] Mutasi (promosi, demosi, rotasi) dengan tanggal efektif dan persetujuan; riwayat jabatan tersimpan.
- `FR-HRIS-007` \[M6/Should\] Delegasi wewenang saat atasan berhalangan (periode dan lingkup dokumen), dipakai alur persetujuan.

*Jadwal dan absensi*

- `FR-HRIS-010` \[M6/Must\] Master shift: jam masuk dan keluar, hari kerja, toleransi keterlambatan, shift lintas tengah malam, dan shift default.
- `FR-HRIS-011` \[M6/Should\] Roster shift per karyawan per tanggal untuk shift bergilir; perubahan jadwal tercatat.
- `FR-HRIS-012` \[M6/Must\] Kalender hari libur nasional, perusahaan, dan cuti bersama.
- `FR-HRIS-013` \[M6/Must\] Pencatatan kehadiran **hanya lewat impor berkas** atau input manual dengan alasan (`ManualEntry`). Tidak ada perangkat atau aplikasi mobile pada tahap ini. Data mentah tidak diubah (`HRS-008`); impor dirinci di `FR-HRIS-016`.
- `FR-HRIS-014` \[M6/Must\] Rekap harian dihitung dari data mentah dan shift: terlambat, pulang cepat, jam kerja, belum clock-out, dan status (hadir, alpa, cuti, libur, sakit).
- `FR-HRIS-015` \[M6/Must\] Koreksi absensi lewat pengajuan dengan persetujuan atasan. Rekap terkunci setelah periode payroll ditutup.

*Cuti*

- `FR-HRIS-020` \[M6/Must\] Jenis cuti awal: tahunan, sakit, izin, dan cuti bersama, dengan angka jatah dari HR. Atribut jenis cuti: mengurangi saldo, berbayar, masa kerja minimum, durasi minimum dan maksimum, jatah tahunan, carry-over beserta masa berlakunya, batas hari per bulan, berlaku per grade, dan lampiran wajib.
- `FR-HRIS-021` \[M6/Must\] Pengajuan cuti dengan atasan sebagai penyetuju, pengganti tugas, dan lampiran. Total hari dihitung otomatis dengan mengecualikan hari libur dan hari non-kerja menurut shift.
- `FR-HRIS-022` \[M6/Must\] Saldo cuti per karyawan per jenis per tahun berasal dari **buku besar cuti** yang tidak dapat diubah: jatah awal, carry-over, pemakaian, kedaluwarsa, penyesuaian, dan koreksi. Saldo tidak boleh negatif untuk jenis yang mengurangi saldo (`HRS-001`, `HRS-002`).
- `FR-HRIS-023` \[M6/Must\] Urutan pengurangan mengikuti Phoenix: carry-over lebih dulu, lalu jatah tahun berjalan. Pengurangan terjadi saat persetujuan akhir dan atomik.
- `FR-HRIS-024` \[M6/Must\] Pembatalan cuti yang sudah disetujui menghasilkan transaksi balik dan mengembalikan saldo.
- `FR-HRIS-025` \[M6/Must\] Cuti bersama massal: satu pengajuan menerapkan pengurangan ke banyak karyawan sesuai lingkup (departemen atau seluruh perusahaan).
- `FR-HRIS-026` \[M6/Must\] Pembangkitan saldo tahunan dan kedaluwarsa carry-over lewat job terjadwal yang idempoten.
- `FR-HRIS-027` \[M6/Should\] Cuti tidak boleh tumpang tindih dengan cuti lain.

*Lembur*

- `FR-HRIS-030` \[M6/Must\] Pengajuan lembur (tanggal, jam, alasan, tautan SPK opsional) dengan persetujuan atasan.
- `FR-HRIS-031` \[M6/Must\] Kompensasi lembur **dibayar lewat payroll** (keputusan 24 Nov 2026). Tidak ada konversi menjadi hari libur pengganti (`HRS-011`).
- `FR-HRIS-032` \[M6/Should\] Lembur dibandingkan dengan jam pulang aktual dari absensi; selisih ditandai.
- `FR-HRIS-033` \[M6/Must\] Lembur yang sudah dibayar tidak dapat diproses dua kali.

*Payroll*

- `FR-HRIS-040` \[M6/Must\] Master komponen gaji (pendapatan, potongan, kontribusi perusahaan) dengan atribut kena pajak, prorata, dan tampil di slip. Grup payroll berisi komponen dengan nominal atau persen.
- `FR-HRIS-041` \[M6/Must\] Profil gaji per karyawan **berversi menurut tanggal efektif**: gaji pokok, grup, dan cutoff (`HRS-004`).
- `FR-HRIS-042` \[M6/Must\] Aturan jaminan sosial (porsi karyawan, porsi perusahaan, batas upah, kena pajak) dan periode cutoff.
- `FR-HRIS-043` \[M6/Must\] Proses payroll per periode dengan status Draf, Dihitung, Disetujui, Dibayar, dan Ditutup. Pratinjau dapat dihitung ulang sebelum disetujui. Setelah disetujui tidak dapat diubah; koreksi lewat penyesuaian di periode berikutnya (`HRS-003`).
- `FR-HRIS-044` \[M6/Must\] Hasil per karyawan disimpan sebagai **baris komponen**, sehingga komponen baru tidak membutuhkan perubahan skema (`HRS-007`).
- `FR-HRIS-045` \[M6/Must\] Masukan payroll: absensi (hari kerja, alpa, prorata), lembur yang dibayar, cicilan pinjaman, dan komponen manual dengan persetujuan.
- `FR-HRIS-046` \[M6/Must\] **Pajak penghasilan tidak dihitung di Kulla** (keputusan 24 Nov 2026). Nilainya dicatat atau diimpor sebagai komponen manual dan diekspor bersama hasil payroll (`HRS-009`). Potongan jaminan sosial hanya memakai aturan persentase berbatas yang dikonfigurasi, bila dipakai.
- `FR-HRIS-047` \[M6/Must\] Slip gaji PDF dari snapshot dengan cetak ulang identik, hanya untuk role `ViewConfidential`.
- `FR-HRIS-048` \[M6/Must\] Ekspor hasil payroll (rekap dan daftar transfer bank) ke Excel atau CSV berpipa (`EXP-001`).
- `FR-HRIS-049` \[M6/Should\] Pinjaman karyawan: kategori, jumlah, bunga per bulan, jumlah cicilan, jadwal cicilan, dan pelunasan awal. Cicilan dipotong lewat payroll dan mengurangi sisa pada transaksi yang sama.
- `FR-HRIS-050` \[M6/Could\] Asuransi kesehatan karyawan dan keluarga (premi per jenis manfaat).

*Pelatihan dan kualifikasi personel*

- `FR-HRIS-060` \[M2/Must\] Master kursus pelatihan (termasuk SOP dan GMP) dengan masa berlaku.
- `FR-HRIS-061` \[M2/Must\] Sesi pelatihan: peserta, hasil (lulus atau tidak), nilai, sertifikat, dan tanggal berlaku.
- `FR-HRIS-062` \[M2/Must\] **Kualifikasi personel** (mis. timbang bahan kritis, operasi mixer, analis QC) terhubung ke pelatihan, dengan status Aktif, Kedaluwarsa, atau Dicabut, serta peringatan sebelum kedaluwarsa.
- `FR-HRIS-063` \[M2/Must\] **Kualifikasi aktif adalah syarat** (keputusan 24 Nov 2026): aksi produksi dan mutu yang mensyaratkannya ditolak server bila personel tidak berkualifikasi aktif (lihat `FR-HRIS-064`).

*Sanksi dan terminasi*

- `FR-HRIS-070` \[M6/Should\] Sanksi karyawan: jenis, tanggal, masa berlaku, alasan.
- `FR-HRIS-071` \[M6/Should\] Terminasi: jenis (resign, akhir kontrak, pensiun, meninggal, pemecatan), tanggal terakhir kerja, dan checklist keluar (nonaktifkan akun pengguna, kembalikan aset, gaji akhir). Menonaktifkan akun menjadi bagian prosesnya.
- `FR-HRIS-072` \[M6/Could\] Wawancara keluar.

*Layanan mandiri*

- `FR-HRIS-080` \[M6/Could\] Karyawan melihat slip gaji, saldo cuti, dan absensi sendiri, serta mengajukan cuti, lembur, dan koreksi absensi.
- `FR-HRIS-081` \[M6/Could\] Permintaan layanan SDM (surat keterangan dan sejenisnya).

*Tambahan dari keputusan 24 November 2026*

- `FR-HRIS-008` \[M2/Must\] **Master karyawan minimal** (kode, nama, departemen, status kerja, tautan ke akun pengguna) tersedia sejak M2 sebagai dasar kualifikasi personel. Data diisi lewat impor Excel; kolom lengkap menyusul di M6.
- `FR-HRIS-016` \[M6/Must\] **Impor absensi dari berkas** (CSV berpipa, CSV, atau Excel) memakai templat pemetaan yang dapat dikonfigurasi: validasi baris, penolakan baris bermasalah dengan daftar yang dapat diunduh, berkas yang sama tidak diimpor dua kali (checksum), dan tanpa duplikasi saat diulang.
- `FR-HRIS-034` \[M6/Must\] Tarif lembur lewat aturan yang dikonfigurasi HR (jenis hari, rentang jam, pengali). Lembur yang disetujui menjadi komponen payroll `OVERTIME`. **Nilai pengali dan pembagi diisi HR dan Finance lewat menu**.
- `FR-HRIS-064` \[M2/Must\] **Syarat kualifikasi pada aksi:** setiap aksi berikut diperiksa di server terhadap kualifikasi aktif personel dan ditolak dengan alasan jelas bila tidak terpenuhi: timbang, verifikasi timbang, langkah mixing, filling, packing, verifikasi line clearance, input hasil uji, approval QC, dan Rilis QA. Pemetaan aksi ke kualifikasi dikelola lewat menu oleh pengguna yang diberi hak akses menu tersebut (opsional per bahan atau per peralatan) (`ADM-001`). Tidak ada bypass, termasuk super-admin (`HRS-010`). Setiap penolakan tercatat.

*Kriteria penerimaan tambahan*

- `AC-HRIS-11` Personel tanpa kualifikasi aktif tidak dapat menimbang, memverifikasi, menjalankan langkah, menginput atau menyetujui hasil uji, atau merilis, walau permintaan dikirim langsung ke API.
- `AC-HRIS-12` Kualifikasi yang kedaluwarsa atau dicabut menolak aksi seketika, dan setiap penolakan tercatat.
- `AC-HRIS-13` Impor berkas absensi yang sama dua kali tidak menggandakan log, dan baris yang ditolak dapat diunduh.
- `AC-HRIS-14` Lembur yang sudah dibayar lewat payroll tidak dapat dibayar lagi.
- `AC-HRIS-15` Pajak penghasilan yang dimasukkan atau diimpor tampil apa adanya pada payroll dan ekspor, tanpa dihitung ulang.

**Aturan bisnis kunci.** `HRS-001` sampai `HRS-011` (AGENTS.md 7.19), `SEC-004`, `SEC-005`, `RET-008`, `AUD-001`, `AUD-002`, `TRX-001`, `TRX-002`, `UNT-007`, `UNT-008`.

**Dokumen dan laporan.** Slip gaji, rekap payroll dan daftar transfer, rekap absensi, laporan cuti dan saldo, laporan lembur, daftar kontrak yang akan berakhir, matriks kualifikasi personel, daftar pinjaman, laporan terminasi.

**Kriteria penerimaan**

- `AC-HRIS-01` Pengguna tanpa izin `ViewConfidential` tidak dapat melihat gaji, baik lewat halaman maupun API.
- `AC-HRIS-02` Cuti yang disetujui mengurangi carry-over lebih dulu, lalu jatah tahun berjalan. Saldo tidak pernah negatif, dan dua persetujuan serentak tidak menggandakan pengurangan.
- `AC-HRIS-03` Pembatalan cuti mengembalikan saldo tepat sebesar yang dipakai.
- `AC-HRIS-04` Hari libur dan hari non-kerja tidak dihitung dalam total hari cuti.
- `AC-HRIS-05` Payroll yang sudah disetujui tidak dapat diubah; koreksi masuk sebagai penyesuaian pada periode berikutnya.
- `AC-HRIS-06` Slip gaji lama dicetak ulang identik setelah komponen gaji berubah.
- `AC-HRIS-07` Satu lembur tidak dapat dibayar dua kali.
- `AC-HRIS-08` Cicilan pinjaman dipotong tepat sekali per periode dan sisa pinjaman konsisten dengan jadwal.
- `AC-HRIS-09` Karyawan yang diterminasi tidak dapat login dan tidak dapat menyetujui dokumen setelah tanggal efektif.
- `AC-HRIS-10` Persetujuan cuti, lembur, dan koreksi absensi hanya oleh atasan langsung atau delegasi yang sah.

**Keputusan 24 November 2026.** Lembur dibayar lewat payroll saja; payroll hanya mencatat dan mengekspor tanpa rumus pajak; absensi lewat impor berkas saja; kualifikasi personel menjadi syarat aksi produksi dan mutu.

**Pertanyaan terbuka.** Kebijakan cuti (Q-26); data awal karyawan (Q-27); dasar perhitungan upah lembur (Q-28); daftar kualifikasi dan aksi yang mensyaratkannya (Q-29). Perlindungan data pribadi karyawan perlu dikonfirmasi bersama konsultan hukum (belum diverifikasi di dokumen ini).

**Rujukan logika (Phoenix).** `Phoenix.Data/Services/HrisNew/`: `Attendance`, `Leave`, `OverTime`, `Payroll`, `Termination`, `Training`, `Promotion`, `Demotion`, `Rotation`, serta model di `Phoenix.Data/Models/HrisNew/`. Hanya sebagai sumber aturan bisnis (AGENTS.md bagian 10).

### 7.8 DOC — Dokumen dan laporan

**Tujuan dan keterkaitan alur.** Menyediakan mesin yang dipakai semua modul untuk menerbitkan dokumen resmi, label QR, dan laporan. Modul lintas alur: tidak ada tahap alur sendiri, tetapi hampir setiap tahap menghasilkan dokumen.

**Kebutuhan fungsional**

*Mesin dokumen*

- `FR-DOC-001` \[M1/Must\] Penomoran per jenis dokumen (prefiks, tahun, urutan). Tanpa celah untuk invoice, DO, SPK, dan penerimaan; jenis lain boleh bercelah (`ADM-002`).
- `FR-DOC-002` \[M1/Must\] Template dokumen berversi (HTML dan CSS cetak) yang dirender ke PDF melalui Playwright. Versi template tercatat pada dokumen (`DOC-003`, `DOC-004`).
- `FR-DOC-003` \[M1/Must\] Pratinjau dengan tanda air DRAFT, cetak, dan unduh PDF. Hanya dokumen terbit yang bersih (`DOC-006`).
- `FR-DOC-004` \[M1/Must\] **Snapshot** saat terbit, cetak ulang identik, dan revisi sebagai dokumen baru (`DOC-001`, `DOC-002`).
- `FR-DOC-005` \[M1/Must\] PDF terbit tersimpan lewat `IFileStorage` dengan metadata dan checksum, tidak pernah ditimpa (`FIL-001` sampai `FIL-009`).
- `FR-DOC-006` \[M1/Must\] Cetak ulang tercatat: siapa, kapan, alasan (`Reprint`).
- `FR-DOC-007` \[M1/Must\] Formulir sederhana bertata letak standar dirancang lebih dulu karena contoh resmi belum ada; formulir resmi menggantikannya lewat versi templat baru tanpa mengubah data. Pengujian visual per halaman, termasuk dokumen multi-halaman (`DOC-005`, `DOC-008`, `DOC-010`).
- `FR-DOC-008` \[M2/Must\] Dokumen besar (mis. catatan batch) dirender asinkron lewat antrean dengan status dan notifikasi.
- `FR-DOC-009` \[M2/Should\] Bahasa dokumen per customer atau per dokumen (`I18N-004`).
- `FR-DOC-010` \[M1/Must\] Keamanan render: data di-escape dan renderer tanpa akses jaringan (`DOC-007`).

*Label QR*

- `FR-DOC-015` \[M1/Must\] Pembuatan ID unik, cetak, cetak ulang, dan penonaktifan label untuk: wadah bahan, wadah tertimbang, drum WIP, karton, palet, dan lokasi (`LBL-001` sampai `LBL-004`).
- `FR-DOC-016` \[M1/Must\] Template label per ukuran dan jenis. Cetak dari PDF lewat browser ke printer thermal biasa dengan tiga ukuran: Besar 100×150 mm, Sedang 100×70 mm, Kecil 60×40 mm (`LBL-005`).

*Laporan*

- `FR-DOC-020` \[M2/Must\] Katalog laporan standar per modul dengan filter dan ekspor Excel atau PDF.
- `FR-DOC-021` \[M3/Should\] Dasbor manajemen: produksi hari ini, WIP, batch menunggu QC atau QA, stok kritis, DO outstanding, piutang jatuh tempo, deviasi dan CAPA terbuka.
- `FR-DOC-022` \[M3/Must\] Laporan ketertelusuran dan simulasi recall (`TRC-004`).
- `FR-DOC-023` \[M5/Could\] Laporan terjadwal.

**Aturan bisnis kunci.** `DOC-001` sampai `DOC-009`, `FIL-001` sampai `FIL-009`, `LBL-001` sampai `LBL-004`, `RET-001` sampai `RET-008`.

**Katalog dokumen yang dibutuhkan.** Contoh formulir resmi belum ada. Untuk sementara dibuat formulir sederhana bertata letak standar (`DOC-010`); formulir resmi menggantikannya saat tersedia.

| Dokumen | Modul | Milestone | Contoh formulir |
| --- | --- | --- | --- |
| PR, PO | PRC | M2 | Dibutuhkan |
| Bukti penerimaan barang | PRC | M2 | Dibutuhkan |
| Label QR (wadah, drum, karton, palet, lokasi) | PRC, MFG | M1–M3 | Dibutuhkan (ukuran) |
| Berita acara selisih, retur, pemusnahan | PRC | M2 | Dibutuhkan |
| SPK | MFG | M2 | Dibutuhkan |
| Catatan penimbangan, mixing, filling, packing | MFG | M2–M3 | Dibutuhkan |
| Catatan batch terkompilasi | MFG, QMS | M3 | Dibutuhkan |
| Laporan hasil uji, sertifikat analisis | QMS | M2–M3 | Dibutuhkan |
| Laporan deviasi, formulir CAPA, laporan komplain | QMS | M3 | Dibutuhkan |
| Keputusan Rilis QA | QMS | M3 | Dibutuhkan |
| SO | SLS | M4 | Dibutuhkan |
| DO/surat jalan, packing list | DLV | M4 | Dibutuhkan |
| Invoice, nota kredit dan debit | FIN | M5 | Dibutuhkan |
| Bukti pembayaran, voucher pembayaran | FIN | M5 | Dibutuhkan |
| Slip gaji | SUP | M6 | Dibutuhkan |

**Kriteria penerimaan**

- `AC-DOC-01` Dokumen lama dicetak ulang identik setelah master data berubah.
- `AC-DOC-02` PDF multi-halaman sesuai formulir referensi pada pengujian visual per halaman.
- `AC-DOC-03` Pratinjau selalu bertanda DRAFT dan tidak tersimpan sebagai dokumen terbit.
- `AC-DOC-04` Cetak ulang label atau dokumen tercatat lengkap (siapa, kapan, alasan).
- `AC-DOC-05` Kegagalan render tidak menghilangkan permintaan; dapat diulang tanpa dokumen ganda.

**Pertanyaan terbuka.** Aturan penomoran bebas celah; jenis printer label dan ukuran label; daftar laporan yang wajib ada di go-live; bahasa dokumen per customer.

### 7.9 ADM — Administrasi

**Tujuan dan keterkaitan alur.** Fondasi akses, persetujuan, dan jejak audit untuk seluruh tahap alur. Dibangun di M1 dengan RyzCore sebagai basis, lalu diperluas untuk kebutuhan manufaktur.

**Aktor.** Admin Sistem, seluruh pengguna, auditor internal (membaca).

**Kebutuhan fungsional**

- `FR-ADM-001` \[M1/Must\] Akun individual: aktivasi, nonaktif, kunci, dan reset kata sandi. Tidak ada akun bersama (`SEC-005`).
- `FR-ADM-002` \[M1/Must\] Autentikasi aman: token akses dan refresh, validasi sesi aktif, kebijakan kata sandi, dan penguncian akun. MFA ditunda; M1 memakai autentikasi ulang saat tanda tangan (`ADM-003`).
- `FR-ADM-003` \[M1/Must\] Grup, role, menu, dan izin dasar bawaan RyzCore, dengan perubahan lewat maker-checker.
- `FR-ADM-004` \[M1/Must\] **Izin aksi sensitif** lewat tabel izin aksi terpisah; M1 mencakup `Post`, `Reverse`, `Adjust`, `Reprint`, `ManualEntry`; lainnya menyusul (AGENTS.md 7.12b).
- `FR-ADM-005` \[M1/Must\] Pembatasan lingkup data ditegakkan di server: formula maklon, gaji, dan data per unit bisnis (`SEC-004`).
- `FR-ADM-006` \[M1/Must\] **Persetujuan independen** ditegakkan service: pembuat tidak dapat menyetujui miliknya sendiri. Aturan persetujuan (ambang nilai, tingkat) diisi lewat menu oleh pengguna yang diberi hak akses; tanpa aturan berlaku default satu tingkat (`ADM-001`); delegasi lewat HRIS.
- `FR-ADM-007` \[M1/Must\] Super-admin tidak mem-bypass pemisahan tugas dan tanda tangan elektronik (`SEC-006`).
- `FR-ADM-008` \[M1/Must\] Audit trail otomatis (nilai sebelum dan sesudah) dan **riwayat atomik** untuk operasi kritis (`AUD-001`, `AUD-002`), dengan pencarian dan ekspor.
- `FR-ADM-009` \[M3/Must\] **Tanda tangan elektronik:** autentikasi ulang, makna tanda tangan, waktu server, dan hash dokumen yang ditandatangani (`AUD-003`).
- `FR-ADM-010` \[M1/Must\] Parameter maintenance untuk master `rf_*` dengan maker-checker, tanpa halaman CRUD khusus.
- `FR-ADM-011` \[M1/Must\] Notifikasi real-time dan email (antrean keluar) untuk tugas persetujuan dan peringatan: kedaluwarsa, hold time, jatuh tempo.
- `FR-ADM-012` \[M1/Must\] Log error terpusat tanpa data sensitif.
- `FR-ADM-013` \[M1/Must\] Konfigurasi kebijakan retensi dan legal hold (`RET-001` sampai `RET-008`).
- `FR-ADM-014` \[M1/Should\] Tinjauan akses berkala: laporan pengguna per role dan akun tidak aktif.
- `FR-ADM-015` \[M1/Should\] Halaman kesehatan sistem: status antrean job dan health check.
- `FR-ADM-016` \[M1/Must\] Resource bahasa dan pengaturan lokal (`I18N-001` sampai `I18N-005`).

**Aturan bisnis kunci.** `SEC-001` sampai `SEC-006`, `SEC-101` sampai `SEC-107`, `AUD-001` sampai `AUD-005`, `RET-001` sampai `RET-008`.

**Kriteria penerimaan**

- `AC-ADM-01` Pengguna yang hanya memiliki flag tambah/ubah tidak dapat melakukan `Release`, `Post`, atau `Sign` tanpa grant aksi.
- `AC-ADM-02` Pembuat dokumen tidak dapat menyetujui dokumen yang sama, termasuk bila ia super-admin.
- `AC-ADM-03` Setiap perubahan izin dan role tercatat di audit dan melalui maker-checker.
- `AC-ADM-04` Kegagalan menulis riwayat kritis membatalkan operasi (tidak ada perubahan tanpa jejak).
- `AC-ADM-05` Data dalam masa retensi atau legal hold tidak dapat dihapus fisik oleh job apa pun.

**Pertanyaan terbuka.** MFA atau SSO; kebijakan kata sandi; alur persetujuan bertingkat dan delegasi; jumlah dan rincian role.

## 8. Kebutuhan non-fungsional

Target bertanda **(usulan)** adalah titik awal untuk disepakati; aturan teknis rinci ada di AGENTS.md.

| ID | Area | Kebutuhan |
| --- | --- | --- |
| NFR-01 | Integritas data | Prinsip ALCOA+ untuk seluruh rekaman mutu dan stok; ledger tak berubah; audit atomik untuk operasi kritis |
| NFR-02 | Konkurensi | Banyak departemen dan lini bekerja serentak; tidak ada stok negatif atau pemakaian ganda (`TRX-001` sampai `TRX-005`) |
| NFR-03 | Performa | Validasi pemindaian terasa instan (usulan: di bawah 1 detik pada kondisi normal); pencarian ketertelusuran selesai dalam detik sampai menit pada volume target (`TRC-004`) |
| NFR-04 | Ketersediaan | Tinggi pada jam produksi (target ditetapkan setelah hosting diputuskan); operasi lantai produksi tidak bergantung pada penyimpanan dokumen (`FIL-008`) |
| NFR-05 | Pemulihan | Backup terjadwal, uji pemulihan berkala, dan rencana pemulihan bencana (target RPO dan RTO diisi setelah D6) |
| NFR-06 | Keamanan | Otorisasi di server, secrets di luar kode, enkripsi saat transit dan tersimpan, upload aman (`SEC-101` sampai `SEC-107`, `FIL-007`) |
| NFR-07 | Kegunaan lantai produksi | Antarmuka tablet dan terminal genggam: tombol besar, alur pindai-dulu, dapat dipakai dengan sarung tangan, teks jelas |
| NFR-08 | Skalabilitas | Siap menambah lini, pabrik, dan produk tanpa membongkar sistem; antrean dan cache siap multi-instance (`INF-007`) |
| NFR-09 | Lokalisasi | Bahasa Indonesia default dengan resource file; angka dan tanggal sesuai budaya; penyimpanan invariant (`I18N-001` sampai `I18N-005`) |
| NFR-10 | Observabilitas | Logging terstruktur, health check, dan pemantauan antrean (`PRD-005`) |
| NFR-11 | Kesiapan produksi | Konfigurasi berlapis, gagal saat startup untuk konfigurasi tidak aman, container, dan runbook (`PRD-001` sampai `PRD-009`) |
| NFR-12 | Validasi sistem | Dokumentasi dan pengujian yang dapat diaudit; tingkat validasi mengikuti kategori produk **\[TERBUKA\]** |
| NFR-13 | Pengujian | Tes otomatis untuk skenario wajib (AGENTS.md 11.1); perbaikan bug disertai tes regresi |

## 9. Milestone dan prioritas

Mengikuti AGENTS.md bagian 8, dengan penyesuaian dari 5.3 (QC bahan masuk minimal pada M2).

| Milestone | Isi | Hasil yang dapat didemonstrasikan |
| --- | --- | --- |
| **M1 Fondasi** | ADM penuh dasar, master data (item, pemasok, customer, produk, lokasi, satuan), ledger stok, status mutu (mesin), label QR, mesin dokumen, `IFileStorage` lokal, retensi, izin aksi sensitif, baseline produksi, resource bahasa, penghapusan QuestPDF | Login individual, master data, label QR tercetak, dokumen PDF dengan snapshot, ledger menolak stok negatif |
| **M2 Bahan dan produksi inti** | PRC (PR, PO, penerimaan parsial, karantina, reservasi, transfer, opname), QC bahan masuk (minimal), formula dan BOM berversi, SPK, penimbangan, mixing, WIP, HRIS minimal (karyawan dan kualifikasi personel sebagai syarat aksi) | Bahan masuk sampai WIP berdrum dengan saldo per batch dan drum, pemakaian parsial, ketertelusuran bahan ke batch bulk |
| **M3 Mutu dan penyelesaian produk** | QMS lengkap (IPC, QC WIP dan FG, deviasi, CAPA, komplain, tinjauan batch, Rilis QA dengan tanda tangan elektronik), filling, packing, catatan batch, dasbor dan simulasi recall | Dari WIP sampai produk jadi Rilis; simulasi recall dua arah |
| **M4 Komersial** | SO, Delivery (parsial, DO sebelum SO, pengaitan belakangan), retur | SO sampai DO terkonfirmasi tanpa stok ganda |
| **M5 Keuangan dan ekspor** | Invoice parsial, AR, AP, pembayaran, clearance, ekspor Excel/CSV berpipa, penguncian periode, pengeluaran operasional | Invoice dari DO, pembayaran parsial, ekspor invoice dengan total kontrol |
| **M6 HRIS** | Data karyawan lengkap dan kontrak, jadwal dan impor absensi, cuti, lembur (dibayar lewat payroll), payroll (catat dan ekspor), pinjaman, sanksi, terminasi | Absensi, cuti, lembur, dan slip gaji dari satu data karyawan |

**Gerbang penutupan tiap milestone:** seluruh kebutuhan Must milestone itu lolos kriteria penerimaannya, skenario uji wajib hijau, build dan migration terverifikasi, dokumen PDF modul sesuai formulir referensi, dan review oleh supervisor.

Pembangunan lintas milestone mengikuti urutan ketergantungan di 5.2. Modul di luar milestone yang sedang disetujui tidak dikerjakan.

## 10. Risiko dan mitigasi

| # | Risiko | Dampak | Mitigasi |
| --- | --- | --- | --- |
| R1 | Kategori produk dan regulasinya belum dikonfirmasi | Retensi, tingkat validasi, dan isi catatan batch bisa salah | Konfirmasi ke QA/regulatory sebelum SRS; bangun integritas data setingkat GMP sejak awal |
| R2 | Contoh formulir belum tersedia | PDF tidak sesuai, pekerjaan ulang template | Kumpulkan katalog formulir (7.8) sebelum M2 |
| R3 | Pemakaian parsial dan WIP kompleks | Saldo salah, ketertelusuran putus | Ledger dan ketertelusuran dibangun di M1, skenario uji wajib sejak awal |
| R4 | Konkurensi stok | Stok negatif atau pemakaian ganda | Rowversion, constraint database, tes dua pengguna serentak (`TRX-004`) |
| R5 | RyzCore adalah kerangka administrasi, bukan domain manufaktur | Estimasi usaha terlalu rendah | Seluruh domain manufaktur dihitung sebagai pembangunan baru; Phoenix hanya referensi logika |
| R6 | Adopsi di lantai produksi (pindai, tablet) | Pencatatan di luar sistem | Antarmuka pindai-dulu, pelatihan, uji coba di satu lini sebelum perluasan |
| R7 | Software akuntansi belum ditentukan | Format impor software nanti bisa berbeda dari ekspor | Templat ekspor dapat dikonfigurasi (7.18 AGENTS.md); integrasi ditambah belakangan |
| R8 | Hosting dan jaringan pabrik belum diputuskan | Ketersediaan dan lokasi data belum jelas | Kode portabel dan siap produksi; keputusan D6 dengan kriteria yang sudah ada |
| R9 | Migrasi data awal: saldo stok lewat opname, master lewat templat impor Excel, formula lewat UI (\`MIG-001\`) | Go-live tertunda atau saldo awal salah | Susun rencana migrasi dan saldo awal sebagai dokumen turunan; saldo awal masuk ledger sebagai transaksi |
| R10 | Perangkat keras (printer label, pemindai, tablet, jaringan) belum ditetapkan | Label tidak terbaca atau pemindaian lambat | Tetapkan spesifikasi perangkat sebelum M2; uji label dan pemindai di lantai produksi |
| R11 | Perluasan cakupan HR dan payroll | Mengganggu jalur utama | Batasi cakupan M6; kerjakan setelah M1 sampai M5 |
| R12 | Ketergantungan pada Chromium untuk PDF | Kegagalan render atau hasil berbeda | Versi dikunci, worker terpisah, pengujian visual (`DOC-004`, `DOC-008`) |

## 11. Pertanyaan terbuka (konsolidasi)

Beberapa pertanyaan di modul digabung di sini agar dapat dijawab sekali. Dua yang paling berpengaruh ditandai.

| # | Pertanyaan | Status (24 Nov 2026) | Dampak |
| --- | --- | --- | --- |
| Q-01 | Kategori produk dan regulasi yang berlaku | **Diputuskan:** barang konsumsi umum; retensi default dan flag opsional (`QLT-007`); ditinjau ulang bila ada izin edar atau sertifikasi spesifik (K4) | Retensi batch, validasi, flag opsional (`QLT-007`) |
| Q-02 | Software akuntansi | **Diputuskan:** tidak ada integrasi; ekspor Excel atau CSV berpipa | Format ekspor M5 |
| Q-03 | Contoh formulir | **Diputuskan:** belum ada; dibuat formulir sederhana bertata letak standar (`DOC-010`) | Templat PDF |
| Q-04 | Jumlah pabrik, lini, pengguna serentak | **Diputuskan:** asumsi 1 pabrik, 3 lini, 50 pengguna terdaftar, 25 serentak (K2) | Skala dan hosting |
| Q-05 | Jaringan pabrik dan kapasitas tim IT | **Diputuskan:** satu server di LAN pabrik dengan backup ke lokasi kedua di Indonesia (K1, `INF-009`) | Keputusan D6 |
| Q-06 | Pemicu Start dan Finish | **Diputuskan:** Start = tindakan sah pertama setelah line clearance; Finish = konfirmasi hasil aktual | `FR-MFG-021` |
| Q-07 | Nomor batch | **Diputuskan:** produk jadi bernomor sendiri, turunan dari bulk | `FR-MFG-012`, `FR-MFG-064` |
| Q-08 | Penggabungan batch atau drum | **Diputuskan:** produk sama, Lolos, persetujuan QA | `FR-MFG-056` |
| Q-09 | Integrasi timbangan | **Diputuskan:** manual jalur normal, verifikasi kedua bahan kritis; integrasi fase lanjut | `FR-MFG-032` |
| Q-10 | Klasifikasi deviasi dan prosedur OOS | **Diputuskan:** tiga tingkat, mengikuti SOP yang ada | `FR-QMS-024`, `FR-QMS-042` |
| Q-11 | Sampel pertinggal, stabilitas, sertifikat analisis produk jadi | **Sementara:** opsional lewat flag sampai kategori regulasi jelas | Cakupan QMS |
| Q-12 | DO sebelum SO | **Diputuskan:** batas 14 hari dapat dikonfigurasi; multi-SO dengan persetujuan | `FR-DLV-021`, `FR-DLV-023` |
| Q-13 | Pemicu invoice, uang muka, faktur pajak | **Diputuskan:** produk sendiri per pengiriman, maklon per termin; uang muka sebagai termin; faktur pajak di luar Kulla | `FR-FIN-011`, `FR-FIN-013` |
| Q-14 | Harga, diskon, PPN, mata uang | **Diputuskan:** daftar harga sederhana, PPN dicatat, IDR saja; diskon di luar lingkup awal | `FR-SLS-005`, `FR-FIN-001` |
| Q-15 | Batas kredit | **Diputuskan:** peringatan | `FR-FIN-020` |
| Q-16 | Kualifikasi pemasok dan sampling kedatangan | **Diputuskan:** status kualifikasi sederhana | `FR-PRC-002` |
| Q-17 | PO tanpa PR dan ambang persetujuan | **Diputuskan:** ambang lewat menu, default satu tingkat (`ADM-004`); PO tanpa PR diizinkan dengan alasan dan persetujuan (`PRC-002`) | Alur persetujuan |
| Q-18 | Cakupan payroll | **Diputuskan:** catat dan ekspor, tanpa rumus pajak | `FR-HRIS-046` |
| Q-19 | Penomoran dan label | **Diputuskan:** tanpa celah untuk INV, DO, SPK, penerimaan; label dicetak dari PDF ke printer thermal biasa, tiga ukuran (`LBL-005`) | `FR-DOC-001`, `FR-DOC-016` |
| Q-20 | MFA atau SSO, kata sandi, delegasi | **Diputuskan:** M1 kata sandi dan autentikasi ulang saat tanda tangan; MFA ditunda; delegasi lewat HRIS | `FR-ADM-002` |
| Q-21 | Migrasi data awal | **Diputuskan:** opname penuh dan saldo awal lewat ledger; migrasi master dan formula tetap perlu rencana | Go-live |
| Q-22 | Pemeliharaan mesin, kalibrasi, stabilitas | **Diputuskan:** fase berikutnya | Lingkup |
| Q-23 | Kompensasi lembur | **Diputuskan:** dibayar lewat payroll | `FR-HRIS-031` |
| Q-24 | Kualifikasi personel | **Diputuskan:** menjadi syarat aksi | `FR-HRIS-063`, `FR-HRIS-064` |
| Q-25 | Sumber data absensi | **Diputuskan:** impor berkas saja; format berkas fase berikutnya | `FR-HRIS-013`, `FR-HRIS-016` |
| Q-26 | Kebijakan cuti | **Diputuskan:** mulai tahunan, sakit, izin, cuti bersama; angka dari HR | `FR-HRIS-020` |
| Q-27 | Data awal karyawan | **Diputuskan:** impor Excel | `FR-HRIS-008` |
| Q-28 | Dasar upah lembur | **Diputuskan:** diisi HR dan Finance lewat menu (`rf_hris_overtime_rule`) | `FR-HRIS-034` |
| Q-29 | Daftar kualifikasi dan aksi yang mensyaratkannya | **Diputuskan:** dikelola lewat menu oleh pengguna yang diberi hak akses | `FR-HRIS-064` |

## 12. Lampiran

### 12.1 Konvensi ID

| Awalan | Arti |
| --- | --- |
| `FR-<MODUL>-nnn` | Kebutuhan fungsional. MODUL: SLS, PRC, MFG, QMS, DLV, FIN, HRIS, DOC, ADM |
| `AC-<MODUL>-nn` | Kriteria penerimaan tingkat PRD (dirinci menjadi skenario uji di SRS) |
| `NFR-nn` | Kebutuhan non-fungsional |
| `T01`–`T16`, `X1`–`X8`, `H01`–`H07` | Tahap alur utama, alur pengecualian, dan alur SDM |
| `G1`–`G6`, `R1`–`R12`, `Q-01`–`Q-27` | Tujuan, risiko, pertanyaan terbuka |
| `STK-`, `QLT-`, `WIP-`, `TRC-`, `TRX-`, `AUD-`, `DOC-`, `LBL-`, `FIL-`, `INF-`, `SEC-`, `DLV-`, `MKL-`, `UNT-`, `RET-`, `PRD-`, `DEP-`, `I18N-`, `EXP-`, `HRS-`, `MFG-`, `PRC-`, `FIN-`, `ADM-` | Aturan teknis dan bisnis di AGENTS.md |

### 12.2 Rujukan logika PhoenixERP per modul

Hanya sebagai sumber aturan bisnis; kode tidak disalin (AGENTS.md bagian 10). Jalur relatif terhadap repositori Phoenix.

| Modul | Rujukan |
| --- | --- |
| PRC | Layanan PR, RFQ, PO, penerimaan barang, dan retur barang di `Phoenix.Data/Services/Finance/Transaction/` |
| FIN | Layanan invoice client, AR, aging AP, bank payment dan received, jurnal, kas kecil; pemetaan jurnal dan periode di `.../MasterData/` |
| ADM | Layanan template dan kondisi persetujuan serta delegasi wewenang di `Phoenix.Data/Services/Um/`; aturan akses di `Dokumentasi/NAVA.txt` |
| HRIS | `Phoenix.Data/Services/HrisNew/` (Attendance, Leave, OverTime, Payroll, Termination, Training, Promotion, Demotion, Rotation) dan model di `Phoenix.Data/Models/HrisNew/`. Rumus pajak berada di prosedur tersimpan yang tidak ada di repositori |
| SLS, MFG, QMS, DLV | **Tidak ada padanan.** Dibangun baru di atas RyzCore |

### 12.3 Langkah berikutnya

1. Tinjau dan setujui PRD ini; konfirmasi sisa pertanyaan: Q-01 (kategori regulasi spesifik), Q-04 dan Q-05 (skala dan jaringan pabrik), Q-17 (PO tanpa PR), dan Q-19 (printer dan ukuran label).
2. Rancang formulir sederhana untuk 15 jenis dokumen di katalog 7.8 dan rencana opname penuh untuk saldo awal (Q-21).
3. Susun SRS per modul untuk M1 lebih dulu, termasuk model data inti dan matriks izin.
4. Jalankan generator RyzCore dan mulai M1 melalui gerbang bagian 3 AGENTS.md.

### 12.4 Riwayat revisi

| Versi | Tanggal | Catatan |
| --- | --- | --- |
| 0.1 | 24 Nov 2026 | Draft awal: alur disusun ulang, sembilan modul, NFR, milestone, risiko, pertanyaan terbuka |
| 0.2 | 24 Nov 2026 | Integrasi akuntansi diganti ekspor Excel/CSV berpipa; bentuk fisik produk liquid dan solid; modul pendukung diganti **HRIS** dengan alur H01 sampai H07 dan kebutuhan rinci (logika dari Phoenix); pengeluaran operasional dipindah ke FIN |
| 0.3 | 24 Nov 2026 | Keputusan HRIS: lembur dibayar lewat payroll; payroll hanya mencatat dan mengekspor (tanpa rumus pajak); absensi lewat impor berkas; kualifikasi personel menjadi syarat aksi dan HRIS minimal masuk M2 |
| 0.4 | 24 Nov 2026 | Keputusan lanjutan atas Q-01 sampai Q-29 (lihat tabel pertanyaan): bentuk fisik liquid, semi-solid, solid; saldo awal lewat ledger; bobot manual; nomor batch turunan; penggabungan bersyarat; termin maklon; PPN dicatat, IDR saja; aturan persetujuan dan kualifikasi lewat menu |
