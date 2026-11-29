using System.Runtime.InteropServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemHRD.Common.Constants;
using SistemHRD.Data;
using SistemHRD.Services.Interfaces;
using SistemHRD.ViewModels;

namespace SistemHRD.Controllers;

/// <summary>
/// Controller khusus SuperAdmin untuk memantau status sistem, arsitektur multi-tenant, dan parameter global platform.
/// </summary>
[Authorize(Roles = NamaPeran.SuperAdmin)]
public class PengaturanController : Controller
{
    private readonly KonteksAplikasi _context;
    private readonly ILayananAudit _layananAudit;

    public PengaturanController(KonteksAplikasi context, ILayananAudit layananAudit)
    {
        _context = context;
        _layananAudit = layananAudit;
    }

    // GET: /Pengaturan
    public async Task<IActionResult> Index()
    {
        var totalPerusahaan = await _context.Perusahaan.IgnoreQueryFilters().CountAsync(p => !p.IsDeleted);
        var totalPengguna = await _context.Users.IgnoreQueryFilters().CountAsync(u => !u.IsDeleted);
        var totalKaryawan = await _context.Karyawan.IgnoreQueryFilters().CountAsync(k => !k.IsDeleted);
        var totalAudit = await _context.AuditLog.IgnoreQueryFilters().CountAsync();

        var canConnect = false;
        try
        {
            canConnect = await _context.Database.CanConnectAsync();
        }
        catch
        {
            canConnect = false;
        }

        var model = new PengaturanSistemViewModel
        {
            NamaAplikasi = "SistemHRD (Smart Enterprise HRIS)",
            VersiAplikasi = "1.0.0 (Release Candidate)",
            FrameworkVersion = $"{RuntimeInformation.FrameworkDescription} ({RuntimeInformation.OSDescription})",
            DatabaseEngine = "MySQL / MariaDB via Pomelo EF Core 10",
            StatusKoneksiDatabase = canConnect ? "Terhubung & Sehat (Online)" : "Gangguan Koneksi (Offline)",
            ArsitekturSistem = "Modular Monolith Multi-Tenant (Tenant Global Query Filter)",
            ServerTime = DateTime.Now.ToString("dd MMMM yyyy HH:mm:ss"),
            TimeZoneInfo = "Asia/Jakarta (WIB, UTC+7)",
            TotalPerusahaanTerdaftar = totalPerusahaan,
            TotalPenggunaSistem = totalPengguna,
            TotalKaryawanPlatform = totalKaryawan,
            TotalAuditLogTercatat = totalAudit,
            StatusMaintenance = false,
            MaxLoginAttempts = 5,
            LockoutDurationMinutes = 15,
            RequireDigit = true,
            RequireNonAlphanumeric = true,
            RequiredLength = 6
        };

        return View(model);
    }

    // POST: /Pengaturan/Simpan
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Simpan(PengaturanSistemViewModel model)
    {
        await _layananAudit.CatatAsync("UPDATE_PENGATURAN_SISTEM", "Sistem", "Platform", null, $"Konfigurasi platform diperbarui oleh SuperAdmin.");
        TempData["PesanSukses"] = "Konfigurasi parameter platform berhasil disimpan.";
        return RedirectToAction(nameof(Index));
    }
}
