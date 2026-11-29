using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SistemHRD.Common.Constants;
using SistemHRD.Data;
using SistemHRD.Models.Entitas;
using SistemHRD.Services.Interfaces;
using SistemHRD.ViewModels;

namespace SistemHRD.Controllers;

/// <summary>
/// Controller khusus SuperAdmin untuk mengelola akun pengguna sistem dan hak akses peran di seluruh platform.
/// </summary>
[Authorize(Roles = NamaPeran.SuperAdmin)]
public class KelolaPenggunaController : Controller
{
    private readonly UserManager<Pengguna> _userManager;
    private readonly RoleManager<Peran> _roleManager;
    private readonly KonteksAplikasi _context;
    private readonly ILayananAudit _layananAudit;

    public KelolaPenggunaController(
        UserManager<Pengguna> userManager,
        RoleManager<Peran> roleManager,
        KonteksAplikasi context,
        ILayananAudit layananAudit)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _context = context;
        _layananAudit = layananAudit;
    }

    // GET: /KelolaPengguna
    public async Task<IActionResult> Index(string? kataKunci, string? peran, Guid? perusahaanId)
    {
        var query = _context.Users
            .IgnoreQueryFilters()
            .Include(u => u.Perusahaan)
            .Where(u => !u.IsDeleted)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(kataKunci))
        {
            kataKunci = kataKunci.Trim();
            query = query.Where(u => u.NamaLengkap.Contains(kataKunci) ||
                                     (u.Email != null && u.Email.Contains(kataKunci)) ||
                                     (u.PhoneNumber != null && u.PhoneNumber.Contains(kataKunci)));
        }

        if (perusahaanId.HasValue && perusahaanId != Guid.Empty)
        {
            query = query.Where(u => u.PerusahaanId == perusahaanId.Value);
        }

        var users = await query.OrderBy(u => u.NamaLengkap).ToListAsync();
        var list = new List<PenggunaListItemViewModel>();

        foreach (var u in users)
        {
            var userRoles = await _userManager.GetRolesAsync(u);
            var roleName = userRoles.FirstOrDefault() ?? "Karyawan";

            if (!string.IsNullOrWhiteSpace(peran) && !roleName.Equals(peran, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            list.Add(new PenggunaListItemViewModel
            {
                Id = u.Id,
                NamaLengkap = u.NamaLengkap,
                Email = u.Email ?? "-",
                NomorTelepon = u.PhoneNumber,
                Peran = roleName,
                PerusahaanId = u.PerusahaanId,
                NamaPerusahaan = u.Perusahaan?.NamaPerusahaan ?? "Platform Global (SuperAdmin)",
                KodePerusahaan = u.Perusahaan?.KodePerusahaan ?? "-",
                StatusAktif = u.StatusAktif,
                CreatedAt = u.CreatedAt
            });
        }

        await SiapkanDropdownFilterAsync(perusahaanId, peran);
        ViewBag.KataKunci = kataKunci;
        ViewBag.PeranTerpilih = peran;
        ViewBag.PerusahaanIdTerpilih = perusahaanId;

        return View(list);
    }

    // GET: /KelolaPengguna/Tambah
    public async Task<IActionResult> Tambah()
    {
        await SiapkanDropdownPerusahaanDanPeranAsync();
        return View(new FormTambahPenggunaViewModel());
    }

    // POST: /KelolaPengguna/Tambah
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Tambah(FormTambahPenggunaViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await SiapkanDropdownPerusahaanDanPeranAsync(model.PerusahaanId, model.Peran);
            return View(model);
        }

        var existingUser = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (existingUser != null)
        {
            ModelState.AddModelError(nameof(model.Email), "Email ini sudah terdaftar pada sistem.");
            await SiapkanDropdownPerusahaanDanPeranAsync(model.PerusahaanId, model.Peran);
            return View(model);
        }

        var user = new Pengguna
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            NamaLengkap = model.NamaLengkap.Trim(),
            PhoneNumber = model.NomorTelepon?.Trim(),
            PerusahaanId = model.Peran == NamaPeran.SuperAdmin ? null : model.PerusahaanId,
            StatusAktif = model.StatusAktif,
            EmailConfirmed = true,
            CreatedBy = User.Identity?.Name ?? "SuperAdmin"
        };

        var result = await _userManager.CreateAsync(user, model.KataSandi);
        if (!result.Succeeded)
        {
            foreach (var err in result.Errors)
            {
                ModelState.AddModelError(string.Empty, err.Description);
            }
            await SiapkanDropdownPerusahaanDanPeranAsync(model.PerusahaanId, model.Peran);
            return View(model);
        }

        // Assign Role
        if (await _roleManager.RoleExistsAsync(model.Peran))
        {
            await _userManager.AddToRoleAsync(user, model.Peran);
        }

        // Relasi PenggunaPerusahaan jika terikat perusahaan
        if (user.PerusahaanId.HasValue)
        {
            _context.PenggunaPerusahaan.Add(new PenggunaPerusahaan
            {
                PenggunaId = user.Id,
                PerusahaanId = user.PerusahaanId.Value
            });
            await _context.SaveChangesAsync();
        }

        await _layananAudit.CatatAsync("TAMBAH_PENGGUNA", "Pengguna", user.Id.ToString(), null, $"Pengguna {user.NamaLengkap} ({user.Email}) dibuat dengan peran {model.Peran}.");

        TempData["PesanSukses"] = $"Pengguna '{user.NamaLengkap}' berhasil ditambahkan.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /KelolaPengguna/Ubah/{id}
    public async Task<IActionResult> Ubah(Guid id)
    {
        var user = await _context.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted);

        if (user == null)
        {
            TempData["PesanError"] = "Pengguna tidak ditemukan.";
            return RedirectToAction(nameof(Index));
        }

        var roles = await _userManager.GetRolesAsync(user);
        var currentRole = roles.FirstOrDefault() ?? NamaPeran.Karyawan;

        var model = new FormUbahPenggunaViewModel
        {
            Id = user.Id,
            NamaLengkap = user.NamaLengkap,
            Email = user.Email ?? string.Empty,
            NomorTelepon = user.PhoneNumber,
            Peran = currentRole,
            PerusahaanId = user.PerusahaanId,
            StatusAktif = user.StatusAktif
        };

        await SiapkanDropdownPerusahaanDanPeranAsync(model.PerusahaanId, model.Peran);
        return View(model);
    }

    // POST: /KelolaPengguna/Ubah/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ubah(Guid id, FormUbahPenggunaViewModel model)
    {
        model.Id = id;
        if (!ModelState.IsValid)
        {
            await SiapkanDropdownPerusahaanDanPeranAsync(model.PerusahaanId, model.Peran);
            return View(model);
        }

        var user = await _context.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted);

        if (user == null)
        {
            TempData["PesanError"] = "Pengguna tidak ditemukan.";
            return RedirectToAction(nameof(Index));
        }

        var duplicateEmail = await _context.Users
            .IgnoreQueryFilters()
            .AnyAsync(u => u.Id != id && !u.IsDeleted && u.Email == model.Email.Trim());

        if (duplicateEmail)
        {
            ModelState.AddModelError(nameof(model.Email), "Email ini sudah digunakan oleh pengguna lain.");
            await SiapkanDropdownPerusahaanDanPeranAsync(model.PerusahaanId, model.Peran);
            return View(model);
        }

        user.NamaLengkap = model.NamaLengkap.Trim();
        user.Email = model.Email.Trim();
        user.UserName = model.Email.Trim();
        user.PhoneNumber = model.NomorTelepon?.Trim();
        user.PerusahaanId = model.Peran == NamaPeran.SuperAdmin ? null : model.PerusahaanId;
        user.StatusAktif = model.StatusAktif;
        user.UpdatedAt = DateTimeOffset.UtcNow;
        user.UpdatedBy = User.Identity?.Name ?? "SuperAdmin";

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            foreach (var err in updateResult.Errors)
            {
                ModelState.AddModelError(string.Empty, err.Description);
            }
            await SiapkanDropdownPerusahaanDanPeranAsync(model.PerusahaanId, model.Peran);
            return View(model);
        }

        // Update Role
        var existingRoles = await _userManager.GetRolesAsync(user);
        if (!existingRoles.Contains(model.Peran))
        {
            await _userManager.RemoveFromRolesAsync(user, existingRoles);
            await _userManager.AddToRoleAsync(user, model.Peran);
        }

        await _layananAudit.CatatAsync("UBAH_PENGGUNA", "Pengguna", user.Id.ToString(), null, $"Pengguna {user.NamaLengkap} diperbarui. Peran: {model.Peran}.");

        TempData["PesanSukses"] = $"Data pengguna '{user.NamaLengkap}' berhasil diperbarui.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /KelolaPengguna/ResetPassword
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(FormResetKataSandiPenggunaViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["PesanError"] = "Kata sandi baru tidak valid (minimal 6 karakter) atau konfirmasi tidak cocok.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _userManager.FindByIdAsync(model.PenggunaId.ToString());
        if (user == null)
        {
            TempData["PesanError"] = "Pengguna tidak ditemukan.";
            return RedirectToAction(nameof(Index));
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var result = await _userManager.ResetPasswordAsync(user, token, model.KataSandiBaru);

        if (result.Succeeded)
        {
            await _layananAudit.CatatAsync("RESET_PASSWORD", "Pengguna", user.Id.ToString(), null, $"Kata sandi pengguna {user.NamaLengkap} direset oleh SuperAdmin.");
            TempData["PesanSukses"] = $"Kata sandi untuk pengguna '{user.NamaLengkap}' berhasil direset.";
        }
        else
        {
            TempData["PesanError"] = string.Join("; ", result.Errors.Select(e => e.Description));
        }

        return RedirectToAction(nameof(Index));
    }

    // POST: /KelolaPengguna/ToggleStatus/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(Guid id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null)
        {
            TempData["PesanError"] = "Pengguna tidak ditemukan.";
            return RedirectToAction(nameof(Index));
        }

        user.StatusAktif = !user.StatusAktif;
        user.UpdatedAt = DateTimeOffset.UtcNow;
        user.UpdatedBy = User.Identity?.Name ?? "SuperAdmin";

        await _userManager.UpdateAsync(user);

        var statusTeks = user.StatusAktif ? "diaktifkan" : "dinonaktifkan";
        await _layananAudit.CatatAsync("TOGGLE_STATUS_PENGGUNA", "Pengguna", user.Id.ToString(), null, $"Akun {user.NamaLengkap} {statusTeks}.");

        TempData["PesanSukses"] = $"Akun '{user.NamaLengkap}' berhasil {statusTeks}.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /KelolaPengguna/Hapus/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Hapus(Guid id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null)
        {
            TempData["PesanError"] = "Pengguna tidak ditemukan.";
            return RedirectToAction(nameof(Index));
        }

        if (user.Email?.ToLower() == User.Identity?.Name?.ToLower())
        {
            TempData["PesanError"] = "Anda tidak dapat menghapus akun Anda sendiri saat sedang login.";
            return RedirectToAction(nameof(Index));
        }

        user.IsDeleted = true;
        user.DeletedAt = DateTimeOffset.UtcNow;
        user.DeletedBy = User.Identity?.Name ?? "SuperAdmin";
        user.StatusAktif = false;

        await _userManager.UpdateAsync(user);

        await _layananAudit.CatatAsync("HAPUS_PENGGUNA", "Pengguna", user.Id.ToString(), user.NamaLengkap, "Akun pengguna dihapus oleh SuperAdmin.");

        TempData["PesanSukses"] = $"Pengguna '{user.NamaLengkap}' berhasil dihapus.";
        return RedirectToAction(nameof(Index));
    }

    #region Helpers
    private async Task SiapkanDropdownPerusahaanDanPeranAsync(Guid? perusahaanIdTerpilih = null, string? peranTerpilih = null)
    {
        var daftarPerusahaan = await _context.Perusahaan
            .IgnoreQueryFilters()
            .Where(p => !p.IsDeleted && p.StatusAktif)
            .OrderBy(p => p.NamaPerusahaan)
            .Select(p => new { p.Id, Nama = $"{p.KodePerusahaan} - {p.NamaPerusahaan}" })
            .ToListAsync();

        ViewBag.DaftarPerusahaan = new SelectList(daftarPerusahaan, "Id", "Nama", perusahaanIdTerpilih);

        var roles = await _roleManager.Roles.OrderBy(r => r.Name).Select(r => r.Name!).ToListAsync();
        ViewBag.DaftarPeran = new SelectList(roles, peranTerpilih);
    }

    private async Task SiapkanDropdownFilterAsync(Guid? perusahaanIdTerpilih = null, string? peranTerpilih = null)
    {
        var daftarPerusahaan = await _context.Perusahaan
            .IgnoreQueryFilters()
            .Where(p => !p.IsDeleted)
            .OrderBy(p => p.NamaPerusahaan)
            .Select(p => new { p.Id, Nama = $"{p.KodePerusahaan} - {p.NamaPerusahaan}" })
            .ToListAsync();

        ViewBag.DaftarPerusahaanFilter = new SelectList(daftarPerusahaan, "Id", "Nama", perusahaanIdTerpilih);

        var roles = NamaPeran.SemuaPeran.ToList();
        ViewBag.DaftarPeranFilter = new SelectList(roles, peranTerpilih);
    }
    #endregion
}
