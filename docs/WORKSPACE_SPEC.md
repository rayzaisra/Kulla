# WORKSPACE SPECIFICATION — Kulla ERP

Dokumen ini melengkapi `FRAMEWORK_MODIFICATION.md` dengan detail teknis yang belum ditentukan, khususnya untuk mengakomodasi Multi-Tab dan Workspace Carousel.

## (a) Kontrak API: `GET /api/auth/my-modules`
Endpoint ini dipanggil oleh halaman Workspace untuk mendapatkan daftar modul yang boleh diakses user.

**DTO (ModuleDto):**
```json
{
  "moduleId": "guid",
  "moduleCode": "MFG",
  "moduleName": "Manufacturing",
  "moduleIcon": "factory", 
  "moduleUrl": "/mfg/dashboard",
  "order": 3
}

Response Envelope (Mengikuti API_CONTRACT.md):

```json
{
  "success": true,
  "data": [ { ...ModuleDto }, { ...ModuleDto } ],
  "message": "Modules retrieved successfully"
}

(Catatan: Endpoint ini otomatis memfilter data berdasarkan user_id yang ada di JWT. Khusus Super Admin (group_id=00), backend menyuntikkan data modul SET secara hardcode/eksklusif).

## (b) Mekanisme 403 Per-Modul (Direct URL Access)
Jika user mengakses /{moduleCode}/dashboard secara manual via URL tanpa hak akses, API harus me-return 403 Forbidden.

Pendekatan Teknis:
Kita akan membuat atribut otorisasi baru di level framework (menyentuh gerbang bagian 3):
[RequireModuleAccess("MFG")]
Atribut ini akan menempel di controller atau base-controller modul. Atribut ini akan memanggil IModuleAccessService (mirip PermissionService) untuk mengecek apakah user memiliki module_id tersebut di um_group_module. Jika tidak, middleware akan mengembalikan 403.
Fallback: Jika tidak ingin menyentuh core framework, kita bisa mengeceknya di BaseController masing-masing modul lewat Action Filter.

## (c) Mekanisme Sinkronisasi Logout Antar Tab
Karena JWT disimpan di LocalStorage (bukan SessionStorage), logout di satu tab harus menghapus sesi di semua tab yang terbuka.

Pilihan Teknologi:
Kita gunakan Browser storage event. Ini adalah fitur native browser yang sangat ringan dan tidak memerlukan setup server (seperti SignalR).

- Saat user klik "Logout", aplikasi menghapus token di LocalStorage dan memicu event storage.

- WorkspaceLayout.razor dan MainLayout.razor akan mendengarkan event storage (window.addEventListener('storage', ...)).

- Jika event mendeteksi perubahan pada key authToken (menjadi null), Blazor akan otomatis memanggil NavigationManager.NavigateTo("/login") di tab tersebut.

## (d) Perilaku Refresh Token di Tab Idle
Jika user membuka tab browser baru lalu mendiamkannya selama 1 jam, token JWT bisa kedaluwarsa.

- Solusi: Aplikasi akan memiliki Background Timer (setiap 5 menit) yang mengecek masa berlaku token. Jika token hampir kedaluwarsa (misal < 5 menit), aplikasi akan memanggil endpoint POST /Auth/refresh menggunakan Refresh Token yang tersimpan di LocalStorage/Cookie.

- Jika Refresh Token juga sudah kedaluwarsa, hapus sesi dan redirect ke halaman login.

## (e) Perilaku Jika Kehilangan Akses Modul Saat Tab Terbuka
Skenario: Admin mencabut akses modul MFG milik User A. Namun, User A sedang membuka tab /mfg/dashboard dan sedang berinteraksi.

- Solusi: Karena otorisasi ditegakkan di server (SEC-002), setiap request API dari tab tersebut akan ditolak dengan 403 Forbidden oleh [RequireModuleAccess].

- Frontend: HTTP Interceptor (di Kulla.Shared) akan mendeteksi respons 403 dengan errorCode = "MODULE_ACCESS_REVOKED". Interceptor akan memunculkan notifikasi MudDialog/MudSnackbar: "Akses Anda ke modul ini telah dicabut." lalu mengarahkan user kembali ke /workspace.