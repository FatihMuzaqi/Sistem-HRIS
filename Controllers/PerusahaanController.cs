using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemHRD.Common.Constants;
using SistemHRD.Data;
using SistemHRD.Models.Entitas;
using SistemHRD.Services.Interfaces;
using SistemHRD.ViewModels;

namespace SistemHRD.Controllers;

/// <summary>
/// Controller khusus SuperAdmin untuk mengelola penyewa perusahaan (Multi-Tenant Management).
/// </summary>
[Authorize(Roles = NamaPeran.SuperAdmin)]
public class PerusahaanController : Controller
{
    private readonly KonteksAplikasi _context;
    private readonly ILayananAudit _layananAudit;

    public PerusahaanController(KonteksAplikasi context, ILayananAudit layananAudit)
    {
        _context = context;
        _layananAudit = layananAudit;
    }

    // GET: /Perusahaan
    public async Task<IActionResult> Index(string? kataKunci)
    {
        var query = _context.Perusahaan
            .IgnoreQueryFilters()
            .Where(p => !p.IsDeleted)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(kataKunci))
        {
            kataKunci = kataKunci.Trim();
            query = query.Where(p => p.NamaPerusahaan.Contains(kataKunci) ||
                                     p.KodePerusahaan.Contains(kataKunci) ||
                                     (p.Email != null && p.Email.Contains(kataKunci)));
        }

        var list = await query
            .OrderBy(p => p.KodePerusahaan)
            .Select(p => new PerusahaanListItemViewModel
            {
                Id = p.Id,
                KodePerusahaan = p.KodePerusahaan,
                NamaPerusahaan = p.NamaPerusahaan,
                Email = p.Email,
                NomorTelepon = p.NomorTelepon,
                Alamat = p.Alamat,
                NPWP = p.NPWP,
                StatusAktif = p.StatusAktif,
                JumlahPengguna = _context.Users.IgnoreQueryFilters().Count(u => !u.IsDeleted && u.PerusahaanId == p.Id),
                JumlahKaryawan = _context.Karyawan.IgnoreQueryFilters().Count(k => !k.IsDeleted && k.PerusahaanId == p.Id),
                CreatedAt = p.CreatedAt
            })
            .ToListAsync();

        ViewBag.KataKunci = kataKunci;
        return View(list);
    }

    // GET: /Perusahaan/Tambah
    public IActionResult Tambah()
    {
        var model = new FormPerusahaanViewModel();
        return View(model);
    }

    // POST: /Perusahaan/Tambah
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Tambah(FormPerusahaanViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var kode = model.KodePerusahaan.Trim().ToUpper();
        var duplikatKode = await _context.Perusahaan
            .IgnoreQueryFilters()
            .AnyAsync(p => !p.IsDeleted && p.KodePerusahaan.ToUpper() == kode);

        if (duplikatKode)
        {
            ModelState.AddModelError(nameof(model.KodePerusahaan), "Kode perusahaan ini sudah digunakan oleh penyewa lain.");
            return View(model);
        }

        var perusahaan = new Perusahaan
        {
            KodePerusahaan = kode,
            NamaPerusahaan = model.NamaPerusahaan.Trim(),
            Email = model.Email?.Trim(),
            NomorTelepon = model.NomorTelepon?.Trim(),
            Alamat = model.Alamat?.Trim(),
            NPWP = model.NPWP?.Trim(),
            Website = model.Website?.Trim(),
            StatusAktif = model.StatusAktif,
            CreatedBy = User.Identity?.Name ?? "SuperAdmin"
        };

        _context.Perusahaan.Add(perusahaan);
        await _context.SaveChangesAsync();

        await _layananAudit.CatatAsync("TAMBAH_PERUSAHAAN", "Perusahaan", perusahaan.Id.ToString(), null, $"Perusahaan {perusahaan.NamaPerusahaan} ({perusahaan.KodePerusahaan}) ditambahkan.");

        TempData["PesanSukses"] = $"Perusahaan '{perusahaan.NamaPerusahaan}' berhasil didaftarkan.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Perusahaan/Ubah/{id}
    public async Task<IActionResult> Ubah(Guid id)
    {
        var perusahaan = await _context.Perusahaan
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);

        if (perusahaan == null)
        {
            TempData["PesanError"] = "Perusahaan tidak ditemukan.";
            return RedirectToAction(nameof(Index));
        }

        var model = new FormPerusahaanViewModel
        {
            Id = perusahaan.Id,
            KodePerusahaan = perusahaan.KodePerusahaan,
            NamaPerusahaan = perusahaan.NamaPerusahaan,
            Email = perusahaan.Email,
            NomorTelepon = perusahaan.NomorTelepon,
            Alamat = perusahaan.Alamat,
            NPWP = perusahaan.NPWP,
            Website = perusahaan.Website,
            StatusAktif = perusahaan.StatusAktif
        };

        return View(model);
    }

    // POST: /Perusahaan/Ubah/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ubah(Guid id, FormPerusahaanViewModel model)
    {
        model.Id = id;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var perusahaan = await _context.Perusahaan
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);

        if (perusahaan == null)
        {
            TempData["PesanError"] = "Perusahaan tidak ditemukan.";
            return RedirectToAction(nameof(Index));
        }

        var kode = model.KodePerusahaan.Trim().ToUpper();
        var duplikatKode = await _context.Perusahaan
            .IgnoreQueryFilters()
            .AnyAsync(p => p.Id != id && !p.IsDeleted && p.KodePerusahaan.ToUpper() == kode);

        if (duplikatKode)
        {
            ModelState.AddModelError(nameof(model.KodePerusahaan), "Kode perusahaan ini sudah digunakan oleh penyewa lain.");
            return View(model);
        }

        var namaLama = perusahaan.NamaPerusahaan;
        perusahaan.KodePerusahaan = kode;
        perusahaan.NamaPerusahaan = model.NamaPerusahaan.Trim();
        perusahaan.Email = model.Email?.Trim();
        perusahaan.NomorTelepon = model.NomorTelepon?.Trim();
        perusahaan.Alamat = model.Alamat?.Trim();
        perusahaan.NPWP = model.NPWP?.Trim();
        perusahaan.Website = model.Website?.Trim();
        perusahaan.StatusAktif = model.StatusAktif;
        perusahaan.UpdatedAt = DateTimeOffset.UtcNow;
        perusahaan.UpdatedBy = User.Identity?.Name ?? "SuperAdmin";

        await _context.SaveChangesAsync();

        await _layananAudit.CatatAsync("UBAH_PERUSAHAAN", "Perusahaan", perusahaan.Id.ToString(), namaLama, $"Perusahaan diperbarui menjadi {perusahaan.NamaPerusahaan} ({perusahaan.KodePerusahaan}).");

        TempData["PesanSukses"] = $"Data perusahaan '{perusahaan.NamaPerusahaan}' berhasil diperbarui.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Perusahaan/Detail/{id}
    public async Task<IActionResult> Detail(Guid id)
    {
        var p = await _context.Perusahaan
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

        if (p == null)
        {
            TempData["PesanError"] = "Perusahaan tidak ditemukan.";
            return RedirectToAction(nameof(Index));
        }

        var penggunaList = await _context.Users
            .IgnoreQueryFilters()
            .Where(u => !u.IsDeleted && u.PerusahaanId == id)
            .OrderBy(u => u.NamaLengkap)
            .Select(u => new PenggunaListItemViewModel
            {
                Id = u.Id,
                NamaLengkap = u.NamaLengkap,
                Email = u.Email ?? "-",
                NomorTelepon = u.PhoneNumber,
                StatusAktif = u.StatusAktif,
                CreatedAt = u.CreatedAt
            })
            .ToListAsync();

        var logList = await _context.AuditLog
            .IgnoreQueryFilters()
            .Where(a => a.PerusahaanId == id)
            .OrderByDescending(a => a.Waktu)
            .Take(10)
            .ToListAsync();

        var model = new DetailPerusahaanViewModel
        {
            Id = p.Id,
            KodePerusahaan = p.KodePerusahaan,
            NamaPerusahaan = p.NamaPerusahaan,
            Email = p.Email,
            NomorTelepon = p.NomorTelepon,
            Alamat = p.Alamat,
            NPWP = p.NPWP,
            Website = p.Website,
            StatusAktif = p.StatusAktif,
            CreatedAt = p.CreatedAt,
            TotalPengguna = penggunaList.Count,
            TotalDepartemen = await _context.Departemen.IgnoreQueryFilters().CountAsync(d => !d.IsDeleted && d.PerusahaanId == id),
            TotalJabatan = await _context.Jabatan.IgnoreQueryFilters().CountAsync(j => !j.IsDeleted && j.PerusahaanId == id),
            TotalKaryawan = await _context.Karyawan.IgnoreQueryFilters().CountAsync(k => !k.IsDeleted && k.PerusahaanId == id),
            DaftarPengguna = penggunaList,
            AktivitasTerakhir = logList
        };

        return View(model);
    }

    // POST: /Perusahaan/ToggleStatus/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(Guid id)
    {
        var perusahaan = await _context.Perusahaan
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);

        if (perusahaan == null)
        {
            TempData["PesanError"] = "Perusahaan tidak ditemukan.";
            return RedirectToAction(nameof(Index));
        }

        perusahaan.StatusAktif = !perusahaan.StatusAktif;
        perusahaan.UpdatedAt = DateTimeOffset.UtcNow;
        perusahaan.UpdatedBy = User.Identity?.Name ?? "SuperAdmin";

        await _context.SaveChangesAsync();

        var statusTeks = perusahaan.StatusAktif ? "diaktifkan" : "dinonaktifkan";
        await _layananAudit.CatatAsync("TOGGLE_STATUS_PERUSAHAAN", "Perusahaan", perusahaan.Id.ToString(), null, $"Perusahaan {perusahaan.NamaPerusahaan} {statusTeks}.");

        TempData["PesanSukses"] = $"Perusahaan '{perusahaan.NamaPerusahaan}' berhasil {statusTeks}.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Perusahaan/Hapus/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Hapus(Guid id)
    {
        var perusahaan = await _context.Perusahaan
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);

        if (perusahaan == null)
        {
            TempData["PesanError"] = "Perusahaan tidak ditemukan.";
            return RedirectToAction(nameof(Index));
        }

        var adaKaryawan = await _context.Karyawan.IgnoreQueryFilters().AnyAsync(k => !k.IsDeleted && k.PerusahaanId == id);
        if (adaKaryawan)
        {
            TempData["PesanError"] = "Perusahaan tidak dapat dihapus karena masih memiliki data karyawan aktif.";
            return RedirectToAction(nameof(Index));
        }

        perusahaan.IsDeleted = true;
        perusahaan.DeletedAt = DateTimeOffset.UtcNow;
        perusahaan.DeletedBy = User.Identity?.Name ?? "SuperAdmin";
        perusahaan.StatusAktif = false;

        await _context.SaveChangesAsync();

        await _layananAudit.CatatAsync("HAPUS_PERUSAHAAN", "Perusahaan", perusahaan.Id.ToString(), perusahaan.NamaPerusahaan, "Perusahaan dihapus.");

        TempData["PesanSukses"] = $"Perusahaan '{perusahaan.NamaPerusahaan}' berhasil dihapus.";
        return RedirectToAction(nameof(Index));
    }
}
