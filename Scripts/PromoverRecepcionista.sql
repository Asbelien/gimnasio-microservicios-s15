-- El registro público (POST /api/auth/registro) siempre crea usuarios con el rol Entrenador.
-- Este script promueve al usuario de prueba de recepción para poder probar las escrituras (201, 204).
-- Ejecútalo después de registrar recepcion.prueba@gimnasio.com por el gateway.
-- En la nube, ejecútalo sobre la base del proveedor (sin el USE, indicando la base con -d en sqlcmd).
USE GimnasioDB;
GO

UPDATE Usuarios
SET Rol = 'Recepcionista'
WHERE Correo = 'recepcion.prueba@gimnasio.com';
GO
