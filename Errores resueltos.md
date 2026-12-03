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

# 4. Over-posting y lógica de negocio en el controlador
Dónde:Reservas.Web/Controllers/ReservasController.cs (acción Crear) y IServicioReservas.
Qué estaba mal:el POST recibía la entidad Reserva completa (el usuario podía mandar
UsuarioCorreo, Estado o Id), el controlador inyectaba repositorios y hacía el chequeo de
disponibilidad y el guardado en pasos separados, saltándose la capa Flujo.

# 5. Cancelar reservas sin verificar el dueño (IDOR)
Dónde:ServicioReservas.Cancelar y ReservasController.Cancelar.
Qué estaba mal: cualquier usuario autenticado podía cancelar cualquier reserva enviando su id; el servicio nunca comprobaba de quién era. La AccesoDenegadoException existía sin usarse,y un id inexistente provocaba una excepción sin manejar.

# 6. Detalle de reserva sin verificar el dueño y sin manejo de id inexistente
Dónde: ReservasController.Detalle (y IServicioReservas).
Qué estaba mal: cualquier usuario autenticado podía abrir el detalle de cualquier reserva cambiando el id en la URL. Además, un id inexistente producía una excepción no controlada (reserva! sobre un valor nulo en el código original).

# 7. Pantalla de administración accesible para cualquier usuario
Dónde: Reservas.Web/Controllers/AdminController.cs.
Qué estaba mal: el controlador no tenía [Authorize(Roles = "Admin")]; la política global solo
exige estar autenticado. El menú ocultaba el enlace a los no administradores, pero la URL seguía funcionando.

# 8. Contraseñas registradas en texto plano en los logs
Dónde: Reservas.Web/Controllers/CuentaController.cs, acción Ingresar (POST).
Qué estaba mal: cada intento de inicio de sesión escribía en el log el correo y la contraseña tal como el usuario la escribió.

# 9. Open redirect en el inicio de sesión
Dónde: Reservas.Web/Controllers/CuentaController.cs, acción Ingresar (POST).
Qué estaba mal: tras autenticarse, el sistema redirigía a cualquier returnUrl recibido en la URL, sin comprobar que perteneciera al propio sitio.

# 10. Falta de protección CSRF en los formularios
Dónde: Reservas.Web/Program.cs (configuración de MVC).
Qué estaba mal: aunque los formularios generaban el token antiforgery, el servidor nunca lo

# 11. Cookie de sesión legible desde JavaScript y con vigencia excesiva
Dónde: Reservas.Web/Program.cs, configuración de la cookie de autenticación.
Qué estaba mal: Cookie.HttpOnly = false dejaba la cookie accesible a scripts del navegador, y la sesión duraba 30 días con renovación automática.
