# 1. Repositorio de reservas registrado como Transient
Dónde: Reservas.Datos/RegistroDatos.cs, método AddDatos.
Qué estaba mal: IRepositorioReservas se registraba con AddTransient, por lo que cada
inyección creaba una lista de reservas nueva y vacía.

# 2. Detección de traslape incompleta
Dónde: Reservas.Web/Controllers/ReservasController.cs, acción Crear (POST).
Qué estaba mal: solo se verificaba si la hora de inicio de la nueva reserva caía dentro de una reserva existente. No se consideraba la hora de fin.
Pendiente: la verificación no es atómica 

## 3. Creación de reservas sin validación
Dónde:Reservas.Web/Controllers/ReservasController.cs , acción Crear (POST).
Qué estaba mal: no se revisaba ModelState.IsValid ni se validaba que la sala existiera y
Pendiente: mover estas reglas a la capa Flujo 