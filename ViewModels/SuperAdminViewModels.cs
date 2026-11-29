using System.ComponentModel.DataAnnotations;
using SistemHRD.Models.Entitas;

namespace SistemHRD.ViewModels;

#region Perusahaan ViewModels
public class PerusahaanListItemViewModel
{
    public Guid Id { get; set; }
    public string KodePerusahaan { get; set; } = string.Empty;
    public string NamaPerusahaan { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? NomorTelepon { get; set; }
    public string? Alamat { get; set; }
    public string? NPWP { get; set; }
    public bool StatusAktif { get; set; }
    public int JumlahPengguna { get; set; }
    public int JumlahKaryawan { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public class FormPerusahaanViewModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Kode perusahaan wajib diisi")]
    [MaxLength(20, ErrorMessage = "Kode perusahaan maksimal 20 karakter")]
    [RegularExpression(@"^[a-zA-Z0-9_-]+$", ErrorMessage = "Kode perusahaan hanya boleh berupa huruf, angka, dan strip")]
    public string KodePerusahaan { get; set; } = string.Empty;

    [Required(ErrorMessage = "Nama perusahaan wajib diisi")]
    [MaxLength(150, ErrorMessage = "Nama perusahaan maksimal 150 karakter")]
    public string NamaPerusahaan { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Format email tidak valid")]
    [MaxLength(100)]
    public string? Email { get; set; }

    [MaxLength(30)]
    public string? NomorTelepon { get; set; }

    [MaxLength(255)]
    public string? Alamat { get; set; }

    [MaxLength(50)]
    public string? NPWP { get; set; }

    [MaxLength(100)]
    public string? Website { get; set; }

    public bool StatusAktif { get; set; } = true;
}

public class DetailPerusahaanViewModel
{
    public Guid Id { get; set; }
    public string KodePerusahaan { get; set; } = string.Empty;
    public string NamaPerusahaan { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? NomorTelepon { get; set; }
    public string? Alamat { get; set; }
    public string? NPWP { get; set; }
    public string? Website { get; set; }
    public bool StatusAktif { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public int TotalPengguna { get; set; }
    public int TotalDepartemen { get; set; }
    public int TotalJabatan { get; set; }
    public int TotalKaryawan { get; set; }
    public List<PenggunaListItemViewModel> DaftarPengguna { get; set; } = new();
    public List<AuditLog> AktivitasTerakhir { get; set; } = new();
}
#endregion

#region Kelola Pengguna ViewModels
public class PenggunaListItemViewModel
{
    public Guid Id { get; set; }
    public string NamaLengkap { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? NomorTelepon { get; set; }
    public string Peran { get; set; } = string.Empty;
    public Guid? PerusahaanId { get; set; }
    public string NamaPerusahaan { get; set; } = string.Empty;
    public string KodePerusahaan { get; set; } = string.Empty;
    public bool StatusAktif { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public class FormTambahPenggunaViewModel
{
    [Required(ErrorMessage = "Nama lengkap wajib diisi")]
    [MaxLength(150)]
    public string NamaLengkap { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email wajib diisi")]
    [EmailAddress(ErrorMessage = "Format email tidak valid")]
    [MaxLength(100)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(30)]
    public string? NomorTelepon { get; set; }

    [Required(ErrorMessage = "Peran wajib dipilih")]
    public string Peran { get; set; } = string.Empty;

    public Guid? PerusahaanId { get; set; }

    [Required(ErrorMessage = "Kata sandi wajib diisi")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Kata sandi minimal 6 karakter")]
    public string KataSandi { get; set; } = string.Empty;

    [Compare("KataSandi", ErrorMessage = "Konfirmasi kata sandi tidak cocok")]
    public string KonfirmasiKataSandi { get; set; } = string.Empty;

    public bool StatusAktif { get; set; } = true;
}

public class FormUbahPenggunaViewModel
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Nama lengkap wajib diisi")]
    [MaxLength(150)]
    public string NamaLengkap { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email wajib diisi")]
    [EmailAddress(ErrorMessage = "Format email tidak valid")]
    [MaxLength(100)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(30)]
    public string? NomorTelepon { get; set; }

    [Required(ErrorMessage = "Peran wajib dipilih")]
    public string Peran { get; set; } = string.Empty;

    public Guid? PerusahaanId { get; set; }

    public bool StatusAktif { get; set; } = true;
}

public class FormResetKataSandiPenggunaViewModel
{
    public Guid PenggunaId { get; set; }
    public string NamaPengguna { get; set; } = string.Empty;

    [Required(ErrorMessage = "Kata sandi baru wajib diisi")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Kata sandi minimal 6 karakter")]
    public string KataSandiBaru { get; set; } = string.Empty;

    [Compare("KataSandiBaru", ErrorMessage = "Konfirmasi kata sandi tidak cocok")]
    public string KonfirmasiKataSandiBaru { get; set; } = string.Empty;
}
#endregion

#region Audit Log ViewModels
public class AuditLogFilterViewModel
{
    public string? KataKunci { get; set; }
    public string? Aksi { get; set; }
    public Guid? PerusahaanId { get; set; }
    public DateTime? TanggalMulai { get; set; }
    public DateTime? TanggalSelesai { get; set; }
    public int Halaman { get; set; } = 1;
    public int UkuranHalaman { get; set; } = 25;
}

public class AuditLogPagedViewModel
{
    public List<AuditLog> DataLog { get; set; } = new();
    public int HalamanSaatIni { get; set; }
    public int TotalHalaman { get; set; }
    public int TotalData { get; set; }
    public int TotalLogHariIni { get; set; }
    public int TotalLogGagal { get; set; }
    public AuditLogFilterViewModel Filter { get; set; } = new();
}
#endregion

#region Pengaturan Sistem ViewModels
public class PengaturanSistemViewModel
{
    public string NamaAplikasi { get; set; } = "SistemHRD (Smart Enterprise HRIS)";
    public string VersiAplikasi { get; set; } = "1.0.0 (Release Candidate)";
    public string FrameworkVersion { get; set; } = ".NET 10.0 LTS (ASP.NET Core MVC)";
    public string DatabaseEngine { get; set; } = "MySQL / MariaDB via Pomelo EF Core 10";
    public string StatusKoneksiDatabase { get; set; } = "Terhubung (Normal)";
    public string ArsitekturSistem { get; set; } = "Modular Monolith Multi-Tenant (Tenant Isolation)";
    public string ServerTime { get; set; } = DateTime.Now.ToString("dd MMMM yyyy HH:mm:ss");
    public string TimeZoneInfo { get; set; } = "Asia/Jakarta (WIB, UTC+7)";
    public int TotalPerusahaanTerdaftar { get; set; }
    public int TotalPenggunaSistem { get; set; }
    public int TotalKaryawanPlatform { get; set; }
    public int TotalAuditLogTercatat { get; set; }
    public bool StatusMaintenance { get; set; } = false;
    public int MaxLoginAttempts { get; set; } = 5;
    public int LockoutDurationMinutes { get; set; } = 15;
    public bool RequireDigit { get; set; } = true;
    public bool RequireNonAlphanumeric { get; set; } = true;
    public int RequiredLength { get; set; } = 6;
}
#endregion
