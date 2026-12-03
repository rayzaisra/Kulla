# DESIGN SYSTEM — Kulla

**Status:** DRAFT v0.4 (3 Desember 2026). Menggantikan v0.3.
**Acuan visual:** `Forest-Landing.dc.html` (mode terang, utama) dan `Dark-Landing.dc.html` (mode gelap). Versi Indigo + Oranye tidak dipakai.
**Dasar teknis:** RyzCore 0.1.4 + MudBlazor. Gaya visual **Neo Brutalism** (gaya `neo` bawaan RyzCore) — wajib, bukan pilihan.
**Perubahan v0.4:** selector mode gelap dikoreksi ke `data-theme-mode`; token duplikat (`--ryz-focus`, `--neo-shadow`) dihapus dari definisi; font dipindah ke `Typography` MudBlazor (bukan variable CSS); §2.4 baru berisi tabel kontras terukur; §5 dilengkapi komponen Workspace, Hold vs Ditolak, sub-tab, breadcrumb, input angka, stepper; §6 (logo) dinomori ulang menjadi §7 dan seterusnya; komponen Workspace kini disinkronkan ke `FRAMEWORK_MODIFICATION.md`, `WORKSPACE_SPEC.md`, `TASKS.md`, dan `AGENTS.md` 7.21.

Dokumen ini **tidak membuat komponen baru**. Ia menetapkan token, aturan pakai, dan cara menerapkan tema bawaan. Setiap komponen Kulla dibangun dari komponen MudBlazor yang sudah disesuaikan dengan gaya `neo`.

---

## 1. Prinsip

Hangat, tenang, tegas. Latar krem hangat, struktur hijau tua, satu aksen. Nuansa bata menjadi benang merah merek.

- **Satu aksi utama per layar** (aturan 60-30-10): 60% latar, 30% struktur, 10% aksen.
- **Data dulu:** layar kerja berisi tabel dan form padat; hiasan hanya di halaman masuk dan halaman kosong.
- **Status tidak bergantung warna:** selalu ada label teks dan ikon.
- **Dua mode kerja:** desktop (kantor) dan sentuh (tablet lantai produksi) dengan target sentuh lebih besar.
- **Berjalan tanpa internet:** semua font dan aset dikemas lokal (server di LAN pabrik, `INF-009`).
- **Estetika Neo Brutalism:** garis batas tegas (`--neo-ink`), bayangan keras tanpa blur, sudut minimalis, kontras tinggi.

---

## 2. Warna

### 2.1 Token mode terang (Forest)

| Token RyzCore | Nama | Hex | Pakai untuk |
|---|---|---|---|
| `--app-bg` | Oat Milk | `#EFE6D5` | Latar halaman (60%) |
| `--app-surface` | Permukaan | `#FAF6EE` | Kartu, tabel, form, dialog |
| `--app-secondary` | Forest Green | `#1F4D3A` | Sidebar, header, judul, struktur (30%) |
| `--app-accent` | Forest Green | `#1F4D3A` | Tombol utama, tautan aktif |
| `--app-accent-ink` | Putih | `#FFFFFF` | Teks di atas aksen |
| `--app-soft` | Mortar | `#D9CDB6` | Garis, pemisah, latar hover |
| `--app-text-strong` | Charcoal | `#1F2328` | Judul dan teks penting |
| `--app-text` | — | `#3A3F46` | Teks isi |
| `--app-muted` | — | `#5A5E65` | Label, keterangan |
| `--app-danger` | Galat | `#A8261C` | Galat, hapus, jatuh tempo |
| `--app-warning` | Peringatan | `#7A5A06` | Menunggu, peringatan |
| `--app-mobile-accent` | Tomato Red | `#D13F25` | Aksen merek (10%): blok bata di logo, sorotan kecil |
| `--neo-ink` | — | `#1F2328` | Garis batas tegas dan bayangan keras |

**Token tambahan Kulla** (belum ada di palet bawaan; definisikan di terang **dan** gelap):

| Token baru | Hex terang | Hex gelap | Pakai untuk |
|---|---|---|---|
| `--kulla-success` | `#1B5E3A` | `#6FD6A0` | Lencana lunas/disetujui, konfirmasi pindai |
| `--kulla-info` | `#2B63A8` | `#7FB2F0` | Informasi netral |
| `--kulla-forest-mid` | `#2F6B52` | `#3A7A5E` | Item sidebar aktif |
| `--kulla-brick` | `#D13F25` | `#C6F432` | Bata merek (bukan tombol, bukan galat) |

> **Jangan mendefinisikan ulang** `--ryz-focus` (cincin fokus dihitung framework sebagai `color-mix(accent 72%, white)`) dan `--neo-shadow` (sudah `4px 4px 0 var(--neo-ink)`). Pakai keduanya apa adanya agar konsisten dengan seluruh komponen bawaan.

### 2.2 Token mode gelap (Midnight Slate)

| Token RyzCore | Nama | Hex | Pakai untuk |
|---|---|---|---|
| `--app-bg` | Midnight Slate | `#0E1420` | Latar halaman (60%) |
| `--app-surface` | Permukaan | `#161E2D` | Kartu, tabel, form |
| `--app-secondary` | Warm Titanium | `#B8AFA0` | Struktur, teks sekunder (30%) |
| `--app-soft` | Garis | `#263044` | Garis dan pemisah |
| `--app-accent` | Ultra Lime | `#C6F432` | Tombol utama dan aksen (10%) |
| `--app-accent-ink` | Slate | `#0E1420` | Teks di atas lime |
| `--app-text-strong` | — | `#F1EDE4` | Judul |
| `--app-text` | — | `#E9E4DA` | Teks isi |
| `--app-muted` | — | `#B8AFA0` | Label |
| `--app-danger` | — | `#FF9A8C` | Galat (teks); tombol bahaya `#F2544A` |
| `--app-warning` | — | `#F2C25B` | Peringatan |
| `--app-mobile-accent` | — | `#C6F432` | Aksen merek |
| `--neo-ink` | — | `#F1EDE4` | Garis batas tegas dan bayangan keras |

Appbar dan drawer gelap: `#121A28`. Item sidebar aktif gelap: `#232F45`.

"Midnight Slate" adalah **nama warna**, bukan nama palet. Palet tetap satu: `kulla`, dengan dua mode.

### 2.3 Aturan pakai warna

- **Tomato bukan warna tombol** di aplikasi. Tombol utama mengikuti `--app-accent` (Forest atau Lime); Tomato hanya merek dan sorotan kecil, agar tidak tertukar dengan galat.
- **Lime hanya satu aksi per layar**, dan logo.
- **Galat** memakai merah lebih gelap dan dingin daripada Tomato, selalu disertai ikon dan teks.
- **Tombol berbahaya** (hapus, batalkan) berbentuk outline, tidak terisi.

### 2.4 Kontras terukur (WCAG 2.1)

Teks isi minimal **4,5:1**; teks besar (≥18px bold / 24px) minimal **3:1**; elemen non-teks (border, ikon) minimal **3:1**. Angka di bawah dihitung dengan rumus luminans relatif WCAG dan **wajib diverifikasi ulang saat P2-02** dengan alat kontras sebelum menerapkan tema.

**Mode terang:**

| Pasangan | Rasio | Status |
|---|---|---|
| Forest `#1F4D3A` pada Oat `#EFE6D5` | ≈ 8.5:1 | ✅ AAA (teks isi) |
| Putih pada Forest `#1F4D3A` | ≈ 9.0:1 | ✅ AAA (tombol utama) |
| Charcoal `#1F2328` pada Permukaan `#FAF6EE` | ≈ 14.6:1 | ✅ AAA |
| Muted `#5A5E65` pada Permukaan `#FAF6EE` | ≈ 6.3:1 | ✅ AA (label 12–13px) |
| Galat `#A8261C` pada Permukaan `#FAF6EE` | ≈ 7.1:1 | ✅ AAA |
| Peringatan `#7A5A06` pada Permukaan `#FAF6EE` | ≈ 6.0:1 | ✅ AA |
| **Tomato `#D13F25` pada Oat `#EFE6D5`** | **≈ 3.9:1** | ⚠️ **Hanya teks besar/ikon**, bukan teks isi |
| Tomato `#D13F25` pada Putih `#FFFFFF` | ≈ 4.6:1 | ✅ AA (ambang — jangan diturunkan) |
| `--neo-ink` pada Oat | ≈ 14.0:1 | ✅ AAA (border 2px) |

**Mode gelap:**

| Pasangan | Rasio | Status |
|---|---|---|
| Lime `#C6F432` pada `#0E1420` | ≈ 13.0:1 | ✅ AAA |
| Slate `#0E1420` pada Lime `#C6F432` | ≈ 13.0:1 | ✅ AAA (teks tombol) |
| Teks isi `#E9E4DA` pada `#161E2D` | ≈ 12.4:1 | ✅ AAA |
| Titanium `#B8AFA0` pada `#161E2D` | ≈ 7.6:1 | ✅ AAA |
| Galat `#FF9A8C` pada `#161E2D` | ≈ 7.4:1 | ✅ AAA |
| Garis `#263044` pada `#161E2D` | ≈ 1.4:1 | ❌ **jangan untuk border fokus** — gunakan `--neo-ink` |

> **Aturan tetap:** border, garis tabel, dan fokus memakai `--neo-ink`, **bukan** `--app-soft`, agar memenuhi 3:1 di kedua mode.

---

## 3. Tipografi

| Peran | Huruf | Aturan |
|---|---|---|
| **Judul (Headings)** | **Schibsted Grotesk** | h1–h3. Menonjol lewat **size** (28–36 px), **weight** (600/700), dan **color** (`--app-text-strong` atau `--app-secondary`). |
| **UI dan teks isi** | **Plus Jakarta Sans** | 14 px (tabel/form), 16 px (isi), 12 px (keterangan). Bobot 400, 500, 600. |
| **Angka dan kode** | **JetBrains Mono** | `font-variant-numeric: tabular-nums`, rata kanan. Untuk kuantitas, kode lot, nomor dokumen, **dan input angka**. |

- **Kemas ketiga huruf lokal** (woff2 di `wwwroot`); tanpa Google Fonts (`INF-009`, `PRD-007`). Berkas font masuk `docs/dependencies.md` beserta lisensinya (`DEP-001`) — Schibsted Grotesk, Plus Jakarta Sans, dan JetBrains Mono semuanya OFL 1.1, wajib dicatat dengan versi terkunci.
- **Fallback:** `system-ui`, `Arial` (Schibsted/Plus Jakarta), `Consolas` (mono).
- **Skala:** 12 / 14 / 16 / 20 / 28 / 36.
- **Cara menerapkan:** font **bukan** variable CSS. Set `Typography.Default.FontFamily` dan `H1..H3.FontFamily` di `ThemeCatalog.cs`, lalu tambahkan satu aturan global `body { font-family: var(--kulla-font-body); }` dengan dua token Kulla baru (`--kulla-font-body`, `--kulla-font-mono`). Jangan memperkenalkan `--app-font`; token itu tidak ada di framework dan akan mengaburkan sumber kebenaran.
- Schibsted Grotesk **hanya** untuk `<h1>`–`<h3>`; jangan untuk label, tombol, atau tabel.

---

## 4. Bentuk, jarak, tata letak (Neo Brutalism)

| Hal | Aturan |
|---|---|
| Kisi | Kelipatan 8 px (8, 16, 24, 32) |
| Radius | Tombol, input, dan kartu **0–4 px**; lencana (chip) boleh penuh |
| Garis batas | **2 px solid `--neo-ink`** pada kartu, tombol, input, dan dialog |
| Bayangan | **Pakai `var(--neo-shadow)`** (sudah `4px 4px 0 var(--neo-ink)`). Dilarang menulis nilai hard shadow manual dan dilarang bayangan blur. |
| Tinggi kontrol | Desktop 40 px; mode sentuh minimal 48 px, huruf minimal 16 px, jarak antar tombol minimal 12 px |
| Sidebar | Lebar 232 px, latar Forest (terang) atau `#121A28` (gelap); item aktif `--kulla-forest-mid` (terang) atau `#232F45` (gelap). Border kanan 2 px `--neo-ink` |
| Isi halaman | Maksimum 1200 px pada halaman informasi; tabel penuh lebar |
| Tabel | Header 13 px `--app-muted`; baris 14 px, tinggi 44 px (sentuh 56 px); garis baris `--app-soft`; border luar 2 px `--neo-ink`; angka rata kanan, mono, tabular |

---

## 5. Komponen

### 5.1 Komponen umum

| Komponen | Aturan |
|---|---|
| Tombol | Utama: isi `--app-accent`, teks `--app-accent-ink`, border 2 px `--neo-ink`, `--neo-shadow`. Sekunder: outline. Berbahaya: outline merah. Teks 16 px tebal. |
| Lencana status umum | Kapsul, ikon 12 px + teks. Lunas/disetujui: `#DDEFE3`/`#1B5E3A`; menunggu: `#F3E6B8`/`#7A5A06`; jatuh tempo/ditolak: `#F7E1DD`/`#A8261C`. Gelap: `#12301F`/`#6FD6A0`, `#3A2E0E`/`#F2C25B`, `#3D1A17`/`#FF9A8C`. |
| **Lencana status mutu** | **Lima status, masing-masing warna berbeda** (lihat 5.3). Warna harus sama dengan stiker status fisik (`LBL-005`). |
| Tabel angka | Rata kanan, mono, tabular; negatif memakai tanda `−`, tidak hanya warna merah |
| Dialog | Mengikuti pola RyzCore (dua kolom, tombol di bawah). Border 2 px `--neo-ink`, `--neo-shadow`. |
| Dialog tanda tangan | Meminta kata sandi (autentikasi ulang), menampilkan makna tanda tangan dan nama; tombol utama berlabel eksplisit («Setujui dan tanda tangani») |
| Banner kualifikasi | Aksi ditolak karena kualifikasi: pesan merah tenang, menyebut kualifikasi yang dibutuhkan (`HRS-010`) |
| Kartu KPI | Angka mono besar, label muted 14 px; maksimal empat per baris. Border 2 px, hard shadow |
| Halaman kosong | Pola bata halus (blok dengan satu bata Tomato) dan satu tombol aksi |
| Notifikasi | Pojok kanan atas, ikon + teks, tidak bergantung warna |

### 5.2 Komponen Workspace (wajib untuk P2-07/P2-08)

| Komponen | Spesifikasi visual | Rujukan aturan |
|---|---|---|
| **Header Workspace** | Tinggi 72 px, latar `--app-secondary`, border bawah 2 px `--neo-ink`. Kiri: logomark (34 px) + wordmark «kulla» (Schibsted Grotesk 600). Tengah: teks hero dinamis «Selamat pagi, {namaUser}» + baris kecil "Pilih modul untuk mulai" (muted, kontras ≥4,5:1 di atas secondary). Kanan: avatar 40 px (border 2 px `--neo-ink`, radius penuh) yang membuka dropdown berisi nama, grup, dan **Log Out**. | `FRAMEWORK_MODIFICATION.md` §5.2 |
| **Kartu Modul (Carousel item)** | Kartu persegi 180×180 px (sentuh 200×200), latar `--app-surface`, border 2 px `--neo-ink`, `--neo-shadow`. Ikon Material 48 px di atas, label 16 px tebal di bawah. On hover: geser −2 px dan bayangan bertambah. **Elemen ini `<a href="/{code}/dashboard" target="_blank" rel="noopener">`**, bukan tombol `onclick` lewat `NavigationManager` (`AGENTS.md` bagian 6). Fokus keyboard: cincin `--ryz-focus` tebal 3 px. State nonaktif (belum punya akses ke sub-menu): tetap tampil, ditambah lencana "Terbatas". | `WSP-001`, `WSP-002`, `TASKS.md` P2-07 |
| **Carousel viewport** | Menampilkan 4 kartu per baris desktop / 2 per baris di ≤768 px / 1 per baris di ≤480 px. Panah kiri–kanan (44 px, border 2 px, hard shadow) di kiri/kanan viewport; track bergeser satu "halaman". Transisi `transform` 240 ms `ease-out` (anime.js), dinonaktifkan bila `prefers-reduced-motion: reduce`. | `WSP-001` |
| **Skeleton carousel** | Saat `GET /api/auth/my-modules` memuat: 4 kartu siluet (`--app-soft`, tanpa border), shimmer halus 1,2 s, dan teks "Memuat modul…" untuk pembaca layar (`aria-live="polite"`). | `WORKSPACE_SPEC.md` (a) |
| **Empty state "belum ada modul"** | User terautentikasi tetapi **tidak memiliki satu modul pun** di `um_group_module`: ilusrasi bata, judul «Belum ada modul yang ditugaskan», teks "Hubungi Administrator untuk pemberian akses.", satu tombol sekunder «Keluar». **Tidak** menampilkan carousel kosong. | `WSP-002` |
| **Banner 403 / akses dicabut** | `MudDialog` atau `MudSnackbar` (varian *error*, tanpa warna saja): ikon gembok, judul «Akses ditolak», pesan sesuai kasus — (i) «Anda tidak memiliki akses ke modul ini.»; (ii) «Akses Anda ke modul ini telah dicabut.»; (iii) «Modul tidak ditemukan.» Satu tombol «Kembali ke Workspace». Tidak boleh muncul sebagai halaman putih tanpa pesan. | `WSP-004`, `WORKSPACE_SPEC.md` §(b) dan §(e) |
| **Dialog konfirmasi Logout** | Dialog dua kolom standar: judul «Keluar dari Kulla», isi «Sesi ini akan diakhiri di **semua tab** yang terbuka.», tombol batal (sekunder) dan «Keluar» (berbahaya, outline). Wajib, karena logout lintas tab menghapus sesi di semua tab. | `WSP-005`, `AGENTS.md` 11.1 |
| **Indikator modul aktif (sidebar)** | Di dalam modul, header sidebar menampilkan kode+nama modul aktif dengan lencana hijau Forest; menu lain tidak tampil (`WSP-006`). Item aktif: latar `--kulla-forest-mid`, teks putih, border kiri 4 px aksen. | `WSP-006`, `TASKS.md` M1-G02 |
| **Sub-tab modul** | Bila satu modul punya beberapa area (mis. PRC → Pembelian / Persediaan), tampilkan tab sekunder tepat di bawah heading halaman, bukan di sidebar. Tab aktif: garis bawah 3 px `--app-accent`, teks 600. Tinggi 44 px (sentuh 52 px). | `WSP-006` |
| **Breadcrumb** | Wajib pada halaman data (`ui-pages.md`). Format `Modul › Area › Halaman`, 13 px `--app-muted`, separator `›`, item terakhir `--app-text-strong`. Di luar kartu, tepat di atas heading. | `ui-pages.md`, pola User/Group/Role |

### 5.3 Status mutu (lima status, dibedakan tegas)

Merujuk `QLT-001`: Karantina → Lolos / Ditolak / Hold → Rilis. Urutan visual di lantai produksi harus terbaca **tanpa teks**.

| Status | Teks | Warna terang (latar/teks) | Gelap (latar/teks) | Ikon |
|---|---|---|---|---|
| **KARANTINA** | Belum diperiksa | `#F3E6B8` / `#7A5A06` | `#3A2E0E` / `#F2C25B` | jam pasir |
| **LOLOS** | Boleh dipakai | `#DDEFE3` / `#1B5E3A` | `#12301F` / `#6FD6A0` | centang |
| **DITAHAN (Hold)** | **Tidak boleh dipakai/dikirim** | **`#FBE3CB` / `#A8560C`** | **`#3A2410` / `#F0A050`** | **tangan berhenti** |
| **DITOLAK** | Tidak boleh dipakai | `#F7E1DD` / `#A8261C` | `#3D1A17` / `#FF9A8C` | silang |
| **RILIS** | Boleh dikirim | **terisi** `#1B5E3A` teks putih | `#6FD6A0` teks `#0E1420` | segel |

> **Hold ≠ Ditolak.** Sebelumnya keduanya berwarna mirip; oranye dan merah harus terbedakan oleh pekerja lapangan.

### 5.4 Komponen input dan layar kerja

| Komponen | Aturan |
|---|---|
| **Input pindai** | Tinggi 56 px, fokus otomatis, border 2 px, `--neo-shadow`. Kosongkan setelah diterima. Umpan balik: diterima (hijau `--kulla-success`, ikon centang) atau ditolak (merah + teks alasan & kode kesalahan). Tampilkan label kecil «Pindai atau ketik kode ID». |
| **Input angka** | Kotak teks mono, rata kanan, `tabular-nums`, pemisah ribuan `id-ID` saat tampil dan titik desimal saat simpan (`I18N-005`). Unit ditampilkan sebagai sufiks non-editable. Validasi batas presisi `decimal(18,4)` inline. |
| **Form inline (bukan dialog)** | Halaman master kompleks (`rf_prc_item`, `rf_sls_customer`) memakai grid dua kolom di ≥900 px, satu kolom di bawahnya. Label di atas field (bukan floating label) pada mode sentuh. Kolom wajib diberi tanda `*` + keterangan di atas form. |
| **Stepper tahap produksi** | Untuk layar multi-langkah (T08 timbang → T09 mixing → T11 filling → T12 packing). Bulat nomor, garis penghubung 2 px. Selesai: isi `--kulla-success`; aktif: isi `--app-accent`; belum: outline `--app-soft` dengan teks `--app-muted`. Selalu disertai nama langkah literal di bawah nomor. |
| Kartu saldo drum/wadah | Garis atas tebal berwarna status mutu, border 2 px `--neo-ink`, hard shadow. Kode wadah (mono besar), item, saldo, lokasi, batas simpan. |

---

## 6. Logo dan ikon

Logomark «K dari bata»: batang vertikal + tiga bata, satu bata tengah berwarna aksen (bata pertama).

```svg
<svg width="34" height="34" viewBox="0 0 40 40" role="img" aria-label="Logo Kulla">
  <rect width="10" height="40" rx="2" fill="#1F4D3A"/>
  <rect x="14" y="15" width="12" height="10" rx="2" fill="#D13F25"/>
  <rect x="28" y="4"  width="12" height="10" rx="2" fill="#1F4D3A"/>
  <rect x="28" y="26" width="12" height="10" rx="2" fill="#1F4D3A"/>
</svg>
```

- **Mode terang:** batang dan bata `#1F4D3A`, bata tengah `#D13F25`.
- **Mode gelap:** batang dan bata `#E9E4DA`, bata tengah `#C6F432`.
- **Satu warna:** hitam semua.
- **Wordmark:** «kulla» huruf kecil, Schibsted Grotesk 600.
- **Favicon:** logomark saja. Ikon UI memakai `Icons.Material.Filled` bawaan MudBlazor (`enum_menu_icon`); tidak ada emoji, tidak ada Font Awesome, tidak ada SVG sebaris di menu.

---

## 7. Dokumen cetak

Cetak hitam-putih dan netral: token terang tanpa latar berwarna, Plus Jakarta Sans tertanam, angka mono. Warna hanya pada stiker status mutu dan kotak status (`DOCUMENT_FORMS.md`). Header dan footer seragam; logo versi terang atau satu warna. Untuk cetak, hard shadow dihilangkan (tetap hitam putih bersih). Pratinjau diberi tanda air DRAFT (`DOC-006`).

---

## 8. Penerapan di RyzCore 0.1.4

Task: **P2-02**. Menyentuh berkas framework → **gerbang bagian 3 AGENTS.md** wajib dilalui sebelum implementasi.

1. **Palet.** Tambah `kulla` ke `ThemeCatalog` (daftar palet dan `NormalizePalette`), dengan token §2.1 dan §2.2. `MudSecondary` terang `#D13F25`, gelap `#B8AFA0`.
2. **CSS.** Tambah **dua** blok di `app.css`:
   ```css
   html[data-palette="kulla"] { /* token terang §2.1 + token baru §2.1 */ }
   html[data-palette="kulla"][data-theme-mode="dark"] { /* token gelap §2.2 + token baru §2.1 */ }
   ```
   Mode gelap **bukan** palet terpisah — ia atribut `data-theme-mode`. Jangan membuat palet `midnight-slate`.
3. **Gaya visual.** Konfigurasi memakai gaya `neo` bawaan (persist `enterprise-ui-style`), agar border 2 px dan hard shadow otomatis berlaku pada komponen MudBlazor. Jangan menyalin ulang aturan `neo` ke CSS halaman.
4. **Huruf.** Kemas tiga keluarga woff2 lokal; atur di `Typography` (`Default` + `H1..H3`); set `--kulla-font-body`/`--kulla-font-mono` di §2.1/§2.2 dan pakai pada `body`. Jangan membuat `--app-font`.
5. **Warna status.**
   - `success` = `--kulla-success`, `info` = `--kulla-info`, `warning` = `--app-warning`, `error` = `--app-danger` pada tema MudBlazor, **di kedua mode**.
   - Jangan meng-override `--app-danger` di mode gelap menjadi nilai neon; gunakan `#FF9A8C` untuk teks galat dan `#F2544A` untuk tombol bahaya.
6. **Fokus.** Jangan override `--ryz-focus`; biarkan framework menghitung dari `--app-accent`.
7. **Mode sentuh.** Kelas CSS `kulla-touch` menaikkan tinggi kontrol ke 48 px, teks 16 px, dan jarak tombol 12 px; dipasang pada layar pemindaian, penimbangan, dan produksi.
8. **Preferensi mode.** Terang/gelap memakai `ThemePreferenceService` bawaan; jangan menyimpan preferensi sendiri.
9. **Tanpa komponen baru.** Semua komponen khusus (ScanInput, StatusChip, DrumCard, ModuleCard) dibangun dari komponen MudBlazor yang sudah disesuaikan gaya `neo`.

---

## 9. Aksesibilitas

- Kontras mengikuti §2.4; teks isi minimal 4,5:1.
- Tomato di atas Oat **tidak** dipakai untuk teks isi (3,9:1) — hanya teks besar dan ikon.
- Fokus terlihat jelas memakai `--ryz-focus` (jangan override) dan dapat dioperasikan dengan papan ketik.
- Status selalu berupa ikon + teks + warna.
- Ukuran teks minimal 14 px (tabel), 16 px (mode sentuh).
- Tidak ada animasi yang esensial; animasi memuat dapat dimatikan, dan seluruh transisi menghormati `prefers-reduced-motion: reduce`.
- Elemen interaktif wajib memiliki `aria-label` yang bermakna; kartu modul memakai `<a>` yang dapat difokuskan, bukan `<div onclick>`.

---

## 10. Riwayat revisi

| Versi | Tanggal | Catatan |
|---|---|---|
| 0.3 | 2026-11-25 | Draft awal: prinsip, warna Forest/Oat/Tomato, tipografi, neo brutalism, komponen inti, logo, cetak |
| 0.4 | 2026-12-03 | Selector mode gelap `data-theme-mode`; token duplikat (`--ryz-focus`, `--neo-shadow`) dihapus; font lewat `Typography` + `--kulla-font-*`; §2.4 tabel kontras terukur; §5 dipecah 5.1–5.4 dan dilengkapi komponen Workspace (header, kartu modul, carousel, skeleton, empty state, banner 403, dialog logout, indikator modul aktif), sub-tab, breadcrumb, input angka, form inline, stepper; status Hold dan Ditolak dibedakan; komponen Workspace disinkronkan ke `FRAMEWORK_MODIFICATION.md`, `WORKSPACE_SPEC.md`, `TASKS.md`, `AGENTS.md` 7.21 |
