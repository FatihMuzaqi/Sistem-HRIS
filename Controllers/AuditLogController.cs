using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SistemHRD.Common.Constants;
using SistemHRD.Data;
using SistemHRD.Models.Entitas;
using SistemHRD.ViewModels;

namespace SistemHRD.Controllers;

/// <summary>
/// Controller khusus SuperAdmin untuk memantau, menganalisis, dan mengekspor seluruh jejak audit platform.
/// </summary>
[Authorize(Roles = NamaPeran.SuperAdmin)]
public class AuditLogController : Controller
{
    private readonly KonteksAplikasi _context;

    public AuditLogController(KonteksAplikasi context)
    {
        _context = context;
    }

    // GET: /AuditLog
    public async Task<IActionResult> Index([FromQuery] AuditLogFilterViewModel filter)
    {
        var query = _context.AuditLog
            .IgnoreQueryFilters()
            .Include(a => a.Perusahaan)
            .Include(a => a.Pengguna)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.KataKunci))
        {
            var k = filter.KataKunci.Trim();
            query = query.Where(a => (a.NamaPengguna != null && a.NamaPengguna.Contains(k)) ||
                                     (a.AlamatIP != null && a.AlamatIP.Contains(k)) ||
                                     (a.Aksi != null && a.Aksi.Contains(k)) ||
                                     (a.NamaEntitas != null && a.NamaEntitas.Contains(k)) ||
                                     (a.DataBaru != null && a.DataBaru.Contains(k)));
        }

        if (!string.IsNullOrWhiteSpace(filter.Aksi))
        {
            query = query.Where(a => a.Aksi == filter.Aksi.Trim());
        }

        if (filter.PerusahaanId.HasValue && filter.PerusahaanId != Guid.Empty)
        {
            query = query.Where(a => a.PerusahaanId == filter.PerusahaanId.Value);
        }

        if (filter.TanggalMulai.HasValue)
        {
            var tMulai = new DateTimeOffset(filter.TanggalMulai.Value.Date, TimeSpan.Zero);
            query = query.Where(a => a.Waktu >= tMulai);
        }

        if (filter.TanggalSelesai.HasValue)
        {
            var tSelesai = new DateTimeOffset(filter.TanggalSelesai.Value.Date.AddDays(1).AddTicks(-1), TimeSpan.Zero);
            query = query.Where(a => a.Waktu <= tSelesai);
        }

        var totalData = await query.CountAsync();
        var totalHalaman = (int)Math.Ceiling(totalData / (double)filter.UkuranHalaman);
        if (totalHalaman < 1) totalHalaman = 1;
        if (filter.Halaman < 1) filter.Halaman = 1;
        if (filter.Halaman > totalHalaman) filter.Halaman = totalHalaman;

        var items = await query
            .OrderByDescending(a => a.Waktu)
            .Skip((filter.Halaman - 1) * filter.UkuranHalaman)
            .Take(filter.UkuranHalaman)
            .ToListAsync();

        var hariIni = DateTimeOffset.UtcNow.Date;
        var totalHariIni = await _context.AuditLog.IgnoreQueryFilters().CountAsync(a => a.Waktu >= hariIni);
        var totalGagal = await _context.AuditLog.IgnoreQueryFilters().CountAsync(a => a.Aksi.Contains("GAGAL") || a.Aksi.Contains("DITOLAK"));

        var model = new AuditLogPagedViewModel
        {
            DataLog = items,
            HalamanSaatIni = filter.Halaman,
            TotalHalaman = totalHalaman,
            TotalData = totalData,
            TotalLogHariIni = totalHariIni,
            TotalLogGagal = totalGagal,
            Filter = filter
        };

        await SiapkanDropdownFilterAsync(filter.PerusahaanId, filter.Aksi);
        return View(model);
    }

    // GET: /AuditLog/EksporCsv
    public async Task<IActionResult> EksporCsv([FromQuery] AuditLogFilterViewModel filter)
    {
        var query = _context.AuditLog
            .IgnoreQueryFilters()
            .Include(a => a.Perusahaan)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.KataKunci))
        {
            var k = filter.KataKunci.Trim();
            query = query.Where(a => (a.NamaPengguna != null && a.NamaPengguna.Contains(k)) ||
                                     (a.AlamatIP != null && a.AlamatIP.Contains(k)) ||
                                     (a.Aksi != null && a.Aksi.Contains(k)) ||
                                     (a.NamaEntitas != null && a.NamaEntitas.Contains(k)));
        }

        if (!string.IsNullOrWhiteSpace(filter.Aksi))
        {
            query = query.Where(a => a.Aksi == filter.Aksi.Trim());
        }

        if (filter.PerusahaanId.HasValue && filter.PerusahaanId != Guid.Empty)
        {
            query = query.Where(a => a.PerusahaanId == filter.PerusahaanId.Value);
        }

        var items = await query
            .OrderByDescending(a => a.Waktu)
            .Take(5000)
            .ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("Waktu (UTC),Waktu (WIB),Pengguna,Perusahaan,Aksi,Entitas,Kunci Entitas,Alamat IP,Catatan Aktivitas");

        foreach (var l in items)
        {
            var waktuWib = l.Waktu.ToOffset(TimeSpan.FromHours(7)).ToString("yyyy-MM-dd HH:mm:ss");
            var waktuUtc = l.Waktu.ToString("yyyy-MM-dd HH:mm:ss");
            var perusahaan = l.Perusahaan != null ? l.Perusahaan.NamaPerusahaan : "Platform Global";
            var catatan = (l.DataBaru ?? l.DataLama ?? "-").Replace("\"", "\"\"");

            sb.AppendLine($"\"{waktuUtc}\",\"{waktuWib}\",\"{l.NamaPengguna}\",\"{perusahaan}\",\"{l.Aksi}\",\"{l.NamaEntitas}\",\"{l.KunciEntitas}\",\"{l.AlamatIP}\",\"{catatan}\"");
        }

        var bom = new byte[] { 0xEF, 0xBB, 0xBF };
        var bytes = Encoding.UTF8.GetBytes(sb.ToString());
        var hasilBytes = bom.Concat(bytes).ToArray();

        var namaFile = $"AuditLog_Platform_{DateTime.Now:yyyyMMdd_HHmm}.csv";
        return File(hasilBytes, "text/csv; charset=utf-8", namaFile);
    }

    private async Task SiapkanDropdownFilterAsync(Guid? perusahaanIdTerpilih, string? aksiTerpilih)
    {
        var daftarPerusahaan = await _context.Perusahaan
            .IgnoreQueryFilters()
            .Where(p => !p.IsDeleted)
            .OrderBy(p => p.NamaPerusahaan)
            .Select(p => new { p.Id, Nama = $"{p.KodePerusahaan} - {p.NamaPerusahaan}" })
            .ToListAsync();

        ViewBag.DaftarPerusahaanFilter = new SelectList(daftarPerusahaan, "Id", "Nama", perusahaanIdTerpilih);

        var daftarAksi = await _context.AuditLog
            .IgnoreQueryFilters()
            .Select(a => a.Aksi)
            .Distinct()
            .OrderBy(a => a)
            .ToListAsync();

        ViewBag.DaftarAksiFilter = new SelectList(daftarAksi, aksiTerpilih);
    }
}
