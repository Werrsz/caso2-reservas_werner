using Microsoft.AspNetCore.Mvc;
using Reservas.Abstracciones;
using Reservas.Web.Models;
using Microsoft.AspNetCore.Authorization;
namespace Reservas.Web.Controllers;

[Authorize(Roles = "Admin")]
public class ReservasController : Controller
{
    private readonly IServicioReservas _servicio;

    public ReservasController(IServicioReservas servicio) => _servicio = servicio;

    public IActionResult Index() => View(Mapear(_servicio.MisReservas(User.Identity!.Name!)));

    [HttpGet]
    public IActionResult Crear(int? salaId)
    {
        CargarSalas();
        var inicio = DateTime.Now.AddDays(1).Date.AddHours(9);
        return View(new NuevaReservaVm { SalaId = salaId ?? 0, Inicio = inicio, Fin = inicio.AddHours(1) });
    }

    [HttpPost]
    public IActionResult Crear(NuevaReservaVm vm)
    {
        if (ModelState.IsValid)
        {
            try
            {
                _servicio.Crear(User.Identity!.Name!,
                    new NuevaReservaDto(vm.SalaId, vm.Inicio!.Value, vm.Fin!.Value, vm.Motivo));
                TempData["Exito"] = "Reserva creada.";
                return RedirectToAction(nameof(Index));
            }
            catch (ReglaNegocioException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }

        CargarSalas();
        return View(vm);
    }

    public IActionResult Detalle(int id)
    {
        try
        {
            var reserva = _servicio.ObtenerPara(id, User.Identity!.Name!, User.IsInRole("Admin"));
            return View(MapearUna(reserva));
        }
        catch (NoEncontradoException)
        {
            return NotFound();
        }
        catch (AccesoDenegadoException)
        {
            return Forbid();
        }
    }

    [HttpPost]
    public IActionResult Cancelar(int id)
    {
        try
        {
            _servicio.Cancelar(id, User.Identity!.Name!, User.IsInRole("Admin"));
            TempData["Exito"] = "Reserva cancelada.";
            return RedirectToAction(nameof(Index));
        }
        catch (NoEncontradoException)
        {
            return NotFound();
        }
        catch (AccesoDenegadoException)
        {
            return Forbid();
        }
    }

    private void CargarSalas() => ViewBag.Salas = _servicio.ListarSalas().Where(s => s.Activa).ToList();

    private ReservaVm MapearUna(Reserva r)
    {
        var sala = _servicio.ListarSalas().FirstOrDefault(s => s.Id == r.SalaId);
        return new ReservaVm
        {
            Id = r.Id,
            SalaNombre = sala?.Nombre ?? "Sala desconocida",
            UsuarioCorreo = r.UsuarioCorreo,
            Inicio = r.Inicio,
            Fin = r.Fin,
            Motivo = r.Motivo,
            Estado = r.Estado.ToString()
        };
    }

    private List<ReservaVm> Mapear(IEnumerable<Reserva> reservas) => reservas.Select(MapearUna).ToList();
}