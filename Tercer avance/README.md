# Tercer avance · Evidencias de USR3 y TAR1

Pruebas de la interfaz React con la API .NET y MySQL local. Se utilizaron el usuario ficticio Andrea Mora y la solicitud SOL-014, «Oficina central».

| HU | Criterio probado | Evidencia |
| --- | --- | --- |
| USR3 | La plantilla muestra el nombre y el avatar del usuario arriba a la derecha. A la izquierda aparecen el nombre, el icono y el menú del sistema. | [Bienvenida](USR3/01-bienvenida-plantilla.png) |
| USR3 | La navegación entre las páginas internas conserva la plantilla. | [Solicitudes](USR3/02-plantilla-en-solicitudes.png) · [Tareas](TAR1/01-listado-por-solicitud.png) |
| TAR1 | La acción Tareas de una solicitud abre su mantenimiento. El listado presenta un máximo de 10 tareas por página. | [Acceso desde Solicitudes](USR3/02-plantilla-en-solicitudes.png) · [Primera página](TAR1/01-listado-por-solicitud.png) · [Segunda página](TAR1/02-segunda-pagina.png) |
| TAR1 | Nuevo abre el formulario con el usuario de la sesión preseleccionado. Permite indicar descripción, fecha y horas y regresar al listado. Al guardar, el listado muestra la tarea y el mensaje de éxito. | [Formulario](TAR1/03-formulario-usuario-de-sesion.png) · [Tarea creada](TAR1/04-creacion.png) |
| TAR1 | Editar abre la tarea con sus datos. Al guardar, el listado muestra la descripción y las horas actualizadas. | [Datos precargados](TAR1/05-edicion-precargada.png) · [Actualización](TAR1/06-actualizacion.png) |
| TAR1 | Eliminar pide confirmación. Se seleccionó «No», se comprobó que la tarea seguía en el listado y se repitió la operación con «Sí». | [Confirmación](TAR1/07-confirmacion.png) · [Eliminación](TAR1/08-eliminacion.png) |
| TAR1 | Un registro relacionado impide borrar la tarea. La pantalla muestra el mensaje previsto. | [Eliminación rechazada](TAR1/09-registro-relacionado.png) |
| TAR1 | La bitácora registra la fecha, el usuario y la acción. Conserva los datos de creación y eliminación, los valores anterior y actual al editar y la descripción de las consultas. También registra los errores técnicos. | [Salida de la consulta MySQL](TAR1/11-bitacora.png) · [Mensaje ante un fallo técnico](TAR1/10-error-tecnico.png) |

Para probar el rechazo de eliminación se añadió una referencia a la tarea «Preparar cronograma» solo en la base temporal. Para probar el registro de errores se cambió temporalmente el nombre de la tabla de tareas. La captura de bitácora muestra la salida del cliente MySQL para esa ejecución.
