# ==============================================================================
# TEST SUITE: SUBMENU PLATFORM SUPERADMIN SISTEMHRD
# ==============================================================================

$ErrorActionPreference = "Stop"
$BaseUrl = "http://localhost:5252"

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "   PENGUJIAN SUBMENU PLATFORM SUPERADMIN SISTEMHRD       " -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

$passedCount = 0
$failedCount = 0

function Report-Test($name, $condition, $details = "") {
    if ($condition) {
        $global:passedCount++
        Write-Host " [PASS] $name" -ForegroundColor Green
    } else {
        $global:failedCount++
        Write-Host " [FAIL] $name $(if ($details) { "- " + $details })" -ForegroundColor Red
    }
}

function Dapatkan-Token {
    param($SessionOrHtml, $Url = $null)
    if ($Url) {
        try {
            $page = Invoke-WebRequest -Uri $Url -WebSession $SessionOrHtml -UseBasicParsing
            $html = $page.Content
        } catch { return $null }
    } else {
        $html = $SessionOrHtml
    }

    if ($html -match 'name="__RequestVerificationToken"\s+type="hidden"\s+value="([^"]+)"') {
        return $matches[1]
    }
    if ($html -match 'value="([^"]+)"\s+type="hidden"\s+name="__RequestVerificationToken"') {
        return $matches[1]
    }
    if ($html -match '__RequestVerificationToken"[^>]*value="([^"]+)"') {
        return $matches[1]
    }
    return $null
}

function Login-Account {
    param([string]$Email, [string]$Password)
    $session = New-Object Microsoft.PowerShell.Commands.WebRequestSession
    $token = Dapatkan-Token $session "$BaseUrl/Autentikasi/Masuk"
    if (!$token) { return $null }

    $body = @{
        "__RequestVerificationToken" = $token
        "Email" = $Email
        "KataSandi" = $Password
    }

    $loginRes = Invoke-WebRequest -Uri "$BaseUrl/Autentikasi/Masuk" -Method Post -Body $body -WebSession $session -MaximumRedirection 0 -UseBasicParsing -ErrorAction SilentlyContinue
    return $session
}

# 1. LOGIN SEBAGAI SUPERADMIN
Write-Host "`n>>> [1/5] LOGIN SEBAGAI SUPERADMIN" -ForegroundColor Yellow
$sessionAdmin = Login-Account "superadmin@sistemhrd.id" "Admin#2026!"
Report-Test "Login SuperAdmin Berhasil" ($sessionAdmin -ne $null)

# Verifikasi Sidebar Tautan Tidak Lagi href='#'
$dasborAdmin = Invoke-WebRequest -Uri "$BaseUrl/Dasbor" -WebSession $sessionAdmin -UseBasicParsing
Report-Test "Sidebar Berisi Link /Perusahaan" ($dasborAdmin.Content -match 'href="/Perusahaan"')
Report-Test "Sidebar Berisi Link /KelolaPengguna" ($dasborAdmin.Content -match 'href="/KelolaPengguna"')
Report-Test "Sidebar Berisi Link /AuditLog" ($dasborAdmin.Content -match 'href="/AuditLog"')
Report-Test "Sidebar Berisi Link /Pengaturan" ($dasborAdmin.Content -match 'href="/Pengaturan"')
Report-Test "Tidak Ada Lagi Dummy href='#' di Platform SuperAdmin" ($dasborAdmin.Content -notmatch 'Platform SuperAdmin[^<]*<a href="#"')

# 2. PENGUJIAN MODUL KELOLA PERUSAHAAN
Write-Host "`n>>> [2/5] PENGUJIAN MODUL KELOLA PERUSAHAAN" -ForegroundColor Yellow
$pagePerusahaan = Invoke-WebRequest -Uri "$BaseUrl/Perusahaan" -WebSession $sessionAdmin -UseBasicParsing
Report-Test "Akses /Perusahaan (HTTP 200)" ($pagePerusahaan.StatusCode -eq 200 -and $pagePerusahaan.Content -match "Kelola Perusahaan")

# Tambah Perusahaan Baru
$tambahPerusahaanPage = Invoke-WebRequest -Uri "$BaseUrl/Perusahaan/Tambah" -WebSession $sessionAdmin -UseBasicParsing
$tokenPerusahaan = Dapatkan-Token $tambahPerusahaanPage.Content
$kodePrsh = "TEST" + (Get-Random -Minimum 100 -Maximum 999)
$bodyPerusahaan = @{
    "__RequestVerificationToken" = $tokenPerusahaan
    "KodePerusahaan" = $kodePrsh
    "NamaPerusahaan" = "PT Sinergi Teknologi $kodePrsh"
    "Email" = "kontak@sinergitech$kodePrsh.co.id"
    "NomorTelepon" = "021-889977"
    "Alamat" = "Cyber Tower Lt. 12, Jakarta"
    "NPWP" = "01.999.888.7-001.000"
    "Website" = "https://sinergitech.co.id"
    "StatusAktif" = "true"
}
$resTambahPrsh = Invoke-WebRequest -Uri "$BaseUrl/Perusahaan/Tambah" -Method Post -Body $bodyPerusahaan -WebSession $sessionAdmin -MaximumRedirection 0 -UseBasicParsing -ErrorAction SilentlyContinue
Report-Test "Tambah Perusahaan Baru (302 Redirect)" ($resTambahPrsh.StatusCode -eq 302)

# Detail Perusahaan
$listAfterAdd = Invoke-WebRequest -Uri "$BaseUrl/Perusahaan?kataKunci=$kodePrsh" -WebSession $sessionAdmin -UseBasicParsing
$prshId = $null
if ($listAfterAdd.Content -match "/Perusahaan/Detail/([a-fA-F0-9-]+)") {
    $prshId = $matches[1]
}
Report-Test "Dapatkan ID Perusahaan Baru" ($prshId -ne $null) "ID: $prshId"

if ($prshId) {
    $detailPrsh = Invoke-WebRequest -Uri "$BaseUrl/Perusahaan/Detail/$prshId" -WebSession $sessionAdmin -UseBasicParsing
    Report-Test "Akses Detail Perusahaan (HTTP 200)" ($detailPrsh.StatusCode -eq 200 -and $detailPrsh.Content -match $kodePrsh)
}

# 3. PENGUJIAN MODUL KELOLA PENGGUNA
Write-Host "`n>>> [3/5] PENGUJIAN MODUL KELOLA PENGGUNA" -ForegroundColor Yellow
$pagePengguna = Invoke-WebRequest -Uri "$BaseUrl/KelolaPengguna" -WebSession $sessionAdmin -UseBasicParsing
Report-Test "Akses /KelolaPengguna (HTTP 200)" ($pagePengguna.StatusCode -eq 200 -and $pagePengguna.Content -match "Kelola Pengguna Sistem")

# Tambah Pengguna Baru
$tambahPenggunaPage = Invoke-WebRequest -Uri "$BaseUrl/KelolaPengguna/Tambah" -WebSession $sessionAdmin -UseBasicParsing
$tokenPengguna = Dapatkan-Token $tambahPenggunaPage.Content
$randUser = Get-Random -Minimum 1000 -Maximum 9999
$emailUser = "user$randUser@solusihr.id"
$bodyPengguna = @{
    "__RequestVerificationToken" = $tokenPengguna
    "NamaLengkap" = "Pengguna Uji $randUser"
    "Email" = $emailUser
    "NomorTelepon" = "081299998888"
    "Peran" = "HRD"
    "PerusahaanId" = $prshId
    "KataSandi" = "User#2026!"
    "KonfirmasiKataSandi" = "User#2026!"
    "StatusAktif" = "true"
}
$resTambahUser = Invoke-WebRequest -Uri "$BaseUrl/KelolaPengguna/Tambah" -Method Post -Body $bodyPengguna -WebSession $sessionAdmin -MaximumRedirection 0 -UseBasicParsing -ErrorAction SilentlyContinue
Report-Test "Tambah Pengguna Baru (302 Redirect)" ($resTambahUser.StatusCode -eq 302)

# Cek pengguna baru muncul di daftar
$listUserAfter = Invoke-WebRequest -Uri "$BaseUrl/KelolaPengguna?kataKunci=$emailUser" -WebSession $sessionAdmin -UseBasicParsing
Report-Test "Pengguna Baru Terdaftar di Sistem" ($listUserAfter.Content -match $emailUser)

# 4. PENGUJIAN LOG AUDIT & PENGATURAN SISTEM
Write-Host "`n>>> [4/5] PENGUJIAN LOG AUDIT & PENGATURAN SISTEM" -ForegroundColor Yellow
$pageAudit = Invoke-WebRequest -Uri "$BaseUrl/AuditLog" -WebSession $sessionAdmin -UseBasicParsing
Report-Test "Akses /AuditLog (HTTP 200)" ($pageAudit.StatusCode -eq 200 -and $pageAudit.Content -match "Log Audit.*Keamanan Platform")

# Ekspor CSV Audit
$csvAudit = Invoke-WebRequest -Uri "$BaseUrl/AuditLog/EksporCsv" -WebSession $sessionAdmin -UseBasicParsing
Report-Test "Ekspor CSV Audit Log (Valid Header & Content-Type)" ($csvAudit.Headers["Content-Type"] -match "text/csv" -and $csvAudit.Content -match "Waktu \(UTC\),Waktu \(WIB\),Pengguna")

# Halaman Pengaturan
$pagePengaturan = Invoke-WebRequest -Uri "$BaseUrl/Pengaturan" -WebSession $sessionAdmin -UseBasicParsing
Report-Test "Akses /Pengaturan (HTTP 200)" ($pagePengaturan.StatusCode -eq 200 -and $pagePengaturan.Content -match "Pengaturan.*Konfigurasi Sistem" -and $pagePengaturan.Content -match "MySQL")

# Simpan Pengaturan
$tokenPengaturan = Dapatkan-Token $pagePengaturan.Content
$bodyPengaturan = @{
    "__RequestVerificationToken" = $tokenPengaturan
    "NamaAplikasi" = "SistemHRD (Smart Enterprise HRIS)"
    "StatusMaintenance" = "false"
}
$resSimpanPengaturan = Invoke-WebRequest -Uri "$BaseUrl/Pengaturan/Simpan" -Method Post -Body $bodyPengaturan -WebSession $sessionAdmin -MaximumRedirection 0 -UseBasicParsing -ErrorAction SilentlyContinue
Report-Test "Simpan Parameter Pengaturan (302 Redirect)" ($resSimpanPengaturan.StatusCode -eq 302)

# 5. PENGUJIAN PROTEKSI ROLE-BASED ACCESS CONTROL (RBAC)
Write-Host "`n>>> [5/5] PENGUJIAN PROTEKSI AKSES NON-SUPERADMIN" -ForegroundColor Yellow
$sessionKaryawan = Login-Account "karyawan@solusihr.id" "Karyawan#2026!"
Report-Test "Login Karyawan Berhasil" ($sessionKaryawan -ne $null)

# Karyawan dilarang mengakses modul SuperAdmin
$resAksesPerusahaan = Invoke-WebRequest -Uri "$BaseUrl/Perusahaan" -WebSession $sessionKaryawan -MaximumRedirection 0 -UseBasicParsing -ErrorAction SilentlyContinue
Report-Test "Karyawan Ditolak Akses /Perusahaan (302/403)" ($resAksesPerusahaan.StatusCode -eq 302 -or $resAksesPerusahaan.StatusCode -eq 403)

$resAksesPengguna = Invoke-WebRequest -Uri "$BaseUrl/KelolaPengguna" -WebSession $sessionKaryawan -MaximumRedirection 0 -UseBasicParsing -ErrorAction SilentlyContinue
Report-Test "Karyawan Ditolak Akses /KelolaPengguna (302/403)" ($resAksesPengguna.StatusCode -eq 302 -or $resAksesPengguna.StatusCode -eq 403)

$resAksesAudit = Invoke-WebRequest -Uri "$BaseUrl/AuditLog" -WebSession $sessionKaryawan -MaximumRedirection 0 -UseBasicParsing -ErrorAction SilentlyContinue
Report-Test "Karyawan Ditolak Akses /AuditLog (302/403)" ($resAksesAudit.StatusCode -eq 302 -or $resAksesAudit.StatusCode -eq 403)

$resAksesPengaturan = Invoke-WebRequest -Uri "$BaseUrl/Pengaturan" -WebSession $sessionKaryawan -MaximumRedirection 0 -UseBasicParsing -ErrorAction SilentlyContinue
Report-Test "Karyawan Ditolak Akses /Pengaturan (302/403)" ($resAksesPengaturan.StatusCode -eq 302 -or $resAksesPengaturan.StatusCode -eq 403)

# REKAP
Write-Host "`n==========================================================" -ForegroundColor Cyan
Write-Host "                REKAPITULASI PENGUJIAN SUPERADMIN         " -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host " TOTAL PENGUJIAN: $($passedCount + $failedCount)"
Write-Host " BERHASIL       : $passedCount" -ForegroundColor Green
Write-Host " GAGAL          : $failedCount" -ForegroundColor $(if ($failedCount -eq 0) { "Green" } else { "Red" })

if ($failedCount -eq 0) {
    Write-Host "`n>>> SELURUH SUBMENU PLATFORM SUPERADMIN BERHASIL DAN BERFUNGSI 100%! <<<`n" -ForegroundColor Green
} else {
    Write-Host "`n>>> ADA PENGUJIAN YANG GAGAL. <<<`n" -ForegroundColor Red
}
