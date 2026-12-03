using Reservas.Abstracciones;

namespace Reservas.Flujo;

public class ServicioReservas : IServicioReservas
{
    private static readonly object _candado = new();
    private readonly IRepositorioReservas _reservas;
    private readonly IRepositorioSalas _salas;
    private readonly TimeProvider _reloj;

    public ServicioReservas(IRepositorioReservas reservas, IRepositorioSalas salas, TimeProvider reloj)
    {
        _reservas = reservas;
        _salas = salas;
        _reloj = reloj;
    }

    public IReadOnlyList<Sala> ListarSalas() => _salas.ObtenerTodas();

    public Reserva Obtener(int id) =>
        _reservas.ObtenerPorId(id) ?? throw new NoEncontradoException("Reserva", id);
    public Reserva ObtenerPara(int id, string correo, bool esAdmin)
    {
        var reserva = Obtener(id);

        if (!esAdmin && !string.Equals(reserva.UsuarioCorreo, correo, StringComparison.OrdinalIgnoreCase))
            throw new AccesoDenegadoException();

        return reserva;
    }
    public Reserva Crear(string correo, NuevaReservaDto dto)
    {
        var sala = _salas.ObtenerPorId(dto.SalaId);
        if (sala is null || !sala.Activa)
            throw new ReglaNegocioException("La sala no existe o no está disponible.");
        if (dto.Fin <= dto.Inicio)
            throw new ReglaNegocioException("La hora de fin debe ser posterior a la de inicio.");
        if (dto.Inicio < _reloj.GetLocalNow().DateTime)
            throw new ReglaNegocioException("No se puede reservar en el pasado.");
        var motivo = dto.Motivo?.Trim() ?? string.Empty;
        if (motivo.Length is < 3 or > 200)
            throw new ReglaNegocioException("El motivo debe tener entre 3 y 200 caracteres.");

        var reserva = new Reserva
        {
            SalaId = dto.SalaId,
            UsuarioCorreo = correo,
            Inicio = dto.Inicio,
            Fin = dto.Fin,
            Motivo = motivo,
            Estado = EstadoReserva.Confirmada
        };

        lock (_candado)
        {
            var ocupada = _reservas.ObtenerTodas().Any(r =>
                r.SalaId == dto.SalaId
                && r.Estado == EstadoReserva.Confirmada
                && dto.Inicio < r.Fin
                && dto.Fin > r.Inicio);

            if (ocupada)
                throw new ReglaNegocioException("La sala ya está reservada en ese horario.");

            _reservas.Agregar(reserva);
        }
        return reserva;
    }

    public void Cancelar(int id, string correo, bool esAdmin)
    {
        var reserva = Obtener(id);

        if (!esAdmin && !string.Equals(reserva.UsuarioCorreo, correo, StringComparison.OrdinalIgnoreCase))
            throw new AccesoDenegadoException();

        reserva.Estado = EstadoReserva.Cancelada;
        _reservas.Actualizar(reserva);
    }

    public IReadOnlyList<Reserva> MisReservas(string correo) =>
        _reservas.ObtenerPorUsuario(correo).OrderBy(r => r.Inicio).ToList();

    public IReadOnlyList<Reserva> Todas() => _reservas.ObtenerTodas().OrderBy(r => r.Inicio).ToList();
}