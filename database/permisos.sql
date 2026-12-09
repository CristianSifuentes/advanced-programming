-- ============================================================================
-- Avanzado 21 · El usuario de la APLICACIÓN, con los permisos justos.
-- https://www.netmentor.es/entrada/utilidad-test-integracion
--
-- La aplicación no se conecta como root ni como el dueño del esquema: si alguien consigue ejecutar SQL a través
-- de ella, solo puede hacer lo que la aplicación hace. Los permisos salen de lo que hace RepositorioVehiculosMySql:
--   clientes       SELECT (Buscar, con JOIN) · INSERT + UPDATE (Registrar: INSERT ... ON DUPLICATE KEY UPDATE)
--   vehiculos      SELECT (Buscar, Matriculas) · INSERT + UPDATE (Registrar, ídem)
--   inspecciones   SELECT (Historial) · INSERT (GuardarInspeccion)
-- Y lo que NO hace, a propósito: ningún DELETE (no se borra nada), ningún UPDATE de inspecciones (el historial no se
-- reescribe: es lo que se enseña a la ITV) y nada de DDL (CREATE, ALTER, DROP: eso es de las migraciones).
--
-- El primer borrador daba solo SELECT en vehiculos/clientes e INSERT en inspecciones, "lo que hace una
-- inspección". Los 354 tests unitarios pasaban (usan dobles, no MySQL). Los de integración, que se conectan con
-- ESTE usuario, fallaron 13 de 18: "INSERT, UPDATE command denied ... for table 'vehiculos'". En producción habría
-- sido el primer registro de un vehículo.
--
-- docker-compose lo ejecuta después de schema.sql (02-permisos.sql); los tests de integración, igual.
-- La contraseña es SOLO de desarrollo: en otros entornos, el usuario lo crea el despliegue con un secreto.
-- ============================================================================
CREATE USER IF NOT EXISTS 'autoshop_app'@'%' IDENTIFIED BY 'autoshop-app-dev';

GRANT SELECT, INSERT, UPDATE ON autoshop.clientes     TO 'autoshop_app'@'%';
GRANT SELECT, INSERT, UPDATE ON autoshop.vehiculos    TO 'autoshop_app'@'%';
GRANT SELECT, INSERT         ON autoshop.inspecciones TO 'autoshop_app'@'%';
