// PARA USAR ESTE ARCHIVO
// Qué hace: CRUD de clientes con MVC: Index (búsqueda + paginación), Details, Create, Edit y Delete con confirmación.
//           Valida con DataAnnotations (ModelState), revisa la cédula duplicada en el servidor y avisa con TempData.
// Dónde va: Controllers/
// Depende de: AppDbContext, ClienteFormViewModel, ClientesIndexViewModel, Validaciones/Cedulas.cs y Views/Clientes/*.cshtml.
// Registrar: nada (AddControllersWithViews + MapControllerRoute lo encuentran); AppDbContext sí va en Program.cs.

using ClientesMvc.Data;
using ClientesMvc.Models;
using ClientesMvc.Validaciones;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;

namespace ClientesMvc.Controllers;

public class ClientesController : Controller
{
    // CAMBIA AQUÍ: clientes por página.
    public const int TamanoPagina = 5;

    private readonly AppDbContext _db;

    public ClientesController(AppDbContext db)
    {
        _db = db;
    }

    // GET /Clientes?buscar=perez&pagina=2
    public async Task<IActionResult> Index(string? buscar, int pagina = 1)
    {
        var consulta = _db.Clientes.AsNoTracking();

        // PASO 1: filtro por nombre, apellido, correo o cédula (con o sin guiones).
        // OJO: en SQLite string.Contains distingue mayúsculas; EF.Functions.Like no (en SQL Server depende del collation).
        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var patron = $"%{buscar.Trim()}%";
            var digitos = Cedulas.Normalizar(buscar);
            var buscarCedula = digitos.Length > 0;
            consulta = consulta.Where(c =>
                EF.Functions.Like(c.Nombre, patron) ||
                EF.Functions.Like(c.Apellido, patron) ||
                EF.Functions.Like(c.Email, patron) ||
                (buscarCedula && c.Cedula.Contains(digitos)));
        }

        // PASO 2: paginación. Contar, y luego Skip/Take con un orden fijo (sin OrderBy las páginas salen en cualquier orden).
        var total = await consulta.CountAsync();
        var totalPaginas = Math.Max(1, (int)Math.Ceiling(total / (double)TamanoPagina));
        pagina = Math.Clamp(pagina, 1, totalPaginas);

        var clientes = await consulta
            .OrderBy(c => c.Apellido).ThenBy(c => c.Nombre).ThenBy(c => c.Id)   // el Id desempata nombres repetidos
            .Skip((pagina - 1) * TamanoPagina)
            .Take(TamanoPagina)
            .ToListAsync();

        return View(new ClientesIndexViewModel
        {
            Clientes = clientes,
            Buscar = buscar,
            Pagina = pagina,
            TotalPaginas = totalPaginas,
            TotalClientes = total
        });
    }

    // GET /Clientes/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var cliente = await _db.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        return cliente is null ? NotFound() : View(cliente);
    }

    // GET /Clientes/Create
    public IActionResult Create() => View(new ClienteFormViewModel());

    // POST /Clientes/Create
    [HttpPost]
    [ValidateAntiForgeryToken] // sin el token del formulario responde 400 (protección CSRF)
    public async Task<IActionResult> Create(ClienteFormViewModel vm)
    {
        // PASO 1: la regla que necesita la base (no cabe en un atributo): cédula única.
        await ValidarCedulaUnicaAsync(vm);

        // PASO 2: si algo falló, se devuelve la MISMA vista con lo que escribió y los errores.
        if (!ModelState.IsValid)
            return View(vm);

        // PASO 3: mapear, guardar, avisar con TempData y redirigir (patrón Post/Redirect/Get: F5 no repite el POST).
        var cliente = new Cliente();
        vm.CopiarA(cliente);
        _db.Clientes.Add(cliente);
        await _db.SaveChangesAsync();

        TempData["Exito"] = $"Cliente {cliente.Nombre} {cliente.Apellido} creado.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Clientes/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var cliente = await _db.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        return cliente is null ? NotFound() : View(ClienteFormViewModel.DesdeEntidad(cliente));
    }

    // POST /Clientes/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ClienteFormViewModel vm)
    {
        // OJO: el id de la URL y el del <input type="hidden" asp-for="Id"> tienen que coincidir.
        if (id != vm.Id)
            return BadRequest();

        var cliente = await _db.Clientes.FindAsync(id);
        if (cliente is null)
            return NotFound();

        await ValidarCedulaUnicaAsync(vm);
        if (!ModelState.IsValid)
            return View(vm);

        vm.CopiarA(cliente);
        await _db.SaveChangesAsync();

        TempData["Exito"] = $"Cliente {cliente.Nombre} {cliente.Apellido} actualizado.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Clientes/Delete/5 -> solo muestra la confirmación.
    public async Task<IActionResult> Delete(int id)
    {
        var cliente = await _db.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        return cliente is null ? NotFound() : View(cliente);
    }

    // POST /Clientes/Delete/5 -> borra. OJO: nunca borres en un GET (un enlace o un buscador podría dispararlo).
    // ActionName("Delete"): el método se llama distinto porque C# no deja dos Delete(int id) con la misma firma.
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var cliente = await _db.Clientes.FindAsync(id);
        if (cliente is null)
            return NotFound();

        _db.Clientes.Remove(cliente);
        await _db.SaveChangesAsync();

        TempData["Exito"] = $"Cliente {cliente.Nombre} {cliente.Apellido} eliminado.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidarCedulaUnicaAsync(ClienteFormViewModel vm)
    {
        // Si el formato ya falló, no hace falta ir a la base.
        if (ModelState.GetFieldValidationState(nameof(vm.Cedula)) == ModelValidationState.Invalid)
            return;

        var cedula = Cedulas.Normalizar(vm.Cedula);
        var existe = await _db.Clientes.AnyAsync(c => c.Cedula == cedula && c.Id != vm.Id);

        // El error queda pegado al campo: sale debajo del input que tiene asp-validation-for="Cedula".
        if (existe)
            ModelState.AddModelError(nameof(vm.Cedula), "Ya existe un cliente con esa cédula.");
    }
}
