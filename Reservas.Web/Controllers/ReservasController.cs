using Microsoft.AspNetCore.Mvc;
using Reservas.Abstracciones;
using Reservas.Web.Models;

namespace Reservas.Web.Controllers;

public class ReservasController : Controller
{
    private readonly IServicioReservas _servicio;
    private readonly IRepositorioReservas _repoReservas;
    private readonly IRepositorioSalas _repoSalas;

    public ReservasController(IServicioReservas servicio, IRepositorioReservas repoReservas, IRepositorioSalas repoSalas)
    {
        _servicio = servicio;
        _repoReservas = repoReservas;
        _repoSalas = repoSalas;
    }

    public IActionResult Index() => View(Mapear(_servicio.MisReservas(User.Identity!.Name!)));

    [HttpGet]
    public IActionResult Crear(int? salaId)
    {
        ViewBag.Salas = _repoSalas.ObtenerTodas().Where(s => s.Activa).ToList();
        var inicio = DateTime.Now.AddDays(1).Date.AddHours(9);
        return View(new Reserva { SalaId = salaId ?? 0, Inicio = inicio, Fin = inicio.AddHours(1) });
    }

    [HttpPost]
    public IActionResult Crear(Reserva reserva)
    {
        // Si el formulario no trae el usuario, se toma el de la sesión.
        if (string.IsNullOrEmpty(reserva.UsuarioCorreo))
            reserva.UsuarioCorreo = User.Identity!.Name!;
        var sala = _repoSalas.ObtenerPorId(reserva.SalaId);

        if (sala is null || !sala.Activa)
            ModelState.AddModelError(nameof(reserva.SalaId), "La sala no existe o no está disponible.");

        if (reserva.Fin <= reserva.Inicio)
            ModelState.AddModelError(nameof(reserva.Fin), "La hora de fin debe ser posterior a la de inicio.");

        if (reserva.Inicio < DateTime.Now)
            ModelState.AddModelError(nameof(reserva.Inicio), "No se puede reservar en el pasado.");

        if (!ModelState.IsValid)
        {
            ViewBag.Salas = _repoSalas.ObtenerTodas().Where(s => s.Activa).ToList();
            return View(reserva);
        }
        // ¿La sala ya está ocupada a la hora de inicio?
        var ocupada = _repoReservas.ObtenerTodas().Any(r =>
            r.SalaId == reserva.SalaId
            && r.Estado == EstadoReserva.Confirmada
            && reserva.Inicio < r.Fin
            && reserva.Fin > r.Inicio);

        if (ocupada)
        {
            ModelState.AddModelError(string.Empty, "La sala ya está reservada en ese horario.");
            ViewBag.Salas = _repoSalas.ObtenerTodas().Where(s => s.Activa).ToList();
            return View(reserva);
        }

        _repoReservas.Agregar(reserva);
        TempData["Exito"] = "Reserva creada.";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Detalle(int id)
    {
        var reserva = _repoReservas.ObtenerPorId(id);
        return View(MapearUna(reserva!));
    }

    [HttpPost]
    public IActionResult Cancelar(int id)
    {
        _servicio.Cancelar(id);
        TempData["Exito"] = "Reserva cancelada.";
        return RedirectToAction(nameof(Index));
    }

    private ReservaVm MapearUna(Reserva r)
    {
        var sala = _repoSalas.ObtenerPorId(r.SalaId);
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
