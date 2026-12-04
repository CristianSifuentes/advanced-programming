-- Avanzado 06 · Esquema de AutoShop en MySQL.
-- Lo usan docker-compose.yml (carpeta de arranque de la imagen de MySQL) y los tests de integración (lección 10).

CREATE TABLE IF NOT EXISTS clientes (
    nif      VARCHAR(16)  NOT NULL PRIMARY KEY,
    nombre   VARCHAR(100) NOT NULL,
    email    VARCHAR(254) NULL,
    idioma   VARCHAR(16)  NOT NULL DEFAULT 'es-ES'   -- Avanzado 14: nombre de cultura (es-ES, en-GB, pt-PT...)
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_0900_ai_ci;

-- Una tabla para toda la jerarquía VehiculoMotorizado (single table inheritance): 'tipo' dice qué clase es
-- y las columnas propias de cada derivada (traccion, cilindrada, capacidad_carga...) son NULL en las demás.
CREATE TABLE IF NOT EXISTS vehiculos (
    matricula         CHAR(8)       NOT NULL PRIMARY KEY,     -- ya normalizada: '1234 BCD'
    tipo              ENUM('Coche', 'Moto', 'Camion') NOT NULL,
    marca             VARCHAR(60)   NOT NULL,
    modelo            VARCHAR(60)   NOT NULL,
    velocidad_maxima  DECIMAL(6, 1) NOT NULL,
    numero_ruedas     TINYINT       NOT NULL,
    potencia_motor    DECIMAL(7, 1) NOT NULL,
    tipo_combustible  VARCHAR(20)   NOT NULL,
    traccion          VARCHAR(20)   NULL,
    cilindrada        INT           NULL,
    capacidad_carga   DECIMAL(9, 1) NULL,
    numero_ejes       TINYINT       NULL,
    carga_actual      DECIMAL(9, 1) NULL,
    propietario_nif   VARCHAR(16)   NULL,
    CONSTRAINT fk_vehiculos_clientes FOREIGN KEY (propietario_nif) REFERENCES clientes (nif)
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS inspecciones (
    id         BIGINT      NOT NULL AUTO_INCREMENT PRIMARY KEY,
    matricula  CHAR(8)     NOT NULL,
    aprobado   BOOLEAN     NOT NULL,
    fecha      DATETIME(6) NOT NULL,                        -- siempre en UTC
    CONSTRAINT fk_inspecciones_vehiculos FOREIGN KEY (matricula) REFERENCES vehiculos (matricula),
    INDEX ix_inspecciones_matricula_fecha (matricula, fecha)
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_0900_ai_ci;
