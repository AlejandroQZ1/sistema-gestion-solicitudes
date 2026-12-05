-- =====================================================================
-- Propuesta de migración EXT7 para SIGES_LOCAL (MySQL 8).
--
-- NO ejecutar sin autorización. No inserta, actualiza ni elimina datos de SIGES.
-- Solo carga filas de especificación en tablas TEMPORARY de la sesión. Agrega
-- columnas nullable, índices, FKs y tablas EXT7 faltantes.
-- No asigna procedencia a desgloses anteriores a EXT7.
--
-- Precondiciones revisadas en el repositorio:
--   * 04_Modulo_Externo.sql creó proveedores, propuestas y
--     desgloses_propuesta; este archivo no vuelve a aplicar ese script.
--   * La tabla desgloses ya tiene IVA/Total generados y SolicitudID.
--   * Las columnas de procedencia faltan en SIGES_LOCAL.
--   * aprobaciones_propuesta e historial_desgloses faltan en SIGES_LOCAL.
--
-- El procedimiento comprueba tipos, motores, columnas, índices y FKs por
-- definición. Si encuentra una definición incompatible, aborta antes de DDL.
-- Los índices equivalentes bajo otro nombre se conservan y no se duplican.
-- Las tablas de aprobación/historial existentes se validan; nunca se recrean.
--
-- DDL MySQL hace commits implícitos. Ejecutar en una ventana sin escrituras
-- concurrentes, con respaldo comprobado. Si falla a mitad, el esquema puede
-- quedar parcialmente aplicado; el procedimiento es reanudable y no modifica
-- filas existentes. Revisar las verificaciones del final antes de habilitar
-- el API.
-- Respaldo sugerido (en una consola de sistema, no en el cliente SQL):
--   mysqldump --single-transaction --routines --triggers SIGES_LOCAL > siges_local_before_ext7.sql
-- Recuperación: no intentar revertir DDL parcialmente con DROP. Restaurar el
-- respaldo primero en una base temporal, validar la aplicación y luego acordar
-- una restauración controlada de SIGES_LOCAL. InnoDB permite snapshot consistente
-- de datos; el esquema debe mantenerse sin cambios concurrentes durante respaldo.
-- =====================================================================

USE SIGES_LOCAL;

-- Las tablas temporales se declaran antes de crear el procedimiento que abre
-- cursores sobre ellas (MySQL resuelve el nombre al compilar el procedimiento).
CREATE TEMPORARY TABLE _siges_ext7_indexes (
    Seq INT NOT NULL,
    TableName VARCHAR(64) NOT NULL,
    IndexName VARCHAR(64) NOT NULL,
    ColumnsList VARCHAR(255) NOT NULL,
    NonUnique TINYINT NOT NULL,
    DdlText TEXT NULL,
    IsPrimary TINYINT NOT NULL DEFAULT 0
);
INSERT INTO _siges_ext7_indexes VALUES
(1,'propuestas','uq_propuestas_id_solicitud','PropuestaID,SolicitudID',0,'ALTER TABLE propuestas ADD UNIQUE KEY uq_propuestas_id_solicitud (PropuestaID,SolicitudID)',0),
(2,'desgloses_propuesta','uq_desgloses_propuesta_id_propuesta','DesglosePropuestaID,PropuestaID',0,'ALTER TABLE desgloses_propuesta ADD UNIQUE KEY uq_desgloses_propuesta_id_propuesta (DesglosePropuestaID,PropuestaID)',0),
(3,'desgloses','uq_desgloses_linea_propuesta','DesglosePropuestaID',0,'ALTER TABLE desgloses ADD UNIQUE KEY uq_desgloses_linea_propuesta (DesglosePropuestaID)',0),
(4,'desgloses','ix_desgloses_propuesta_solicitud','PropuestaID,SolicitudID',1,'ALTER TABLE desgloses ADD KEY ix_desgloses_propuesta_solicitud (PropuestaID,SolicitudID)',0),
(5,'desgloses','ix_desgloses_linea_propuesta_fk','DesglosePropuestaID,PropuestaID',1,'ALTER TABLE desgloses ADD KEY ix_desgloses_linea_propuesta_fk (DesglosePropuestaID,PropuestaID)',0),
(6,'aprobaciones_propuesta','PRIMARY','AprobacionID',0,NULL,1),
(7,'aprobaciones_propuesta','uq_aprobaciones_solicitud','SolicitudID',0,'ALTER TABLE aprobaciones_propuesta ADD UNIQUE KEY uq_aprobaciones_solicitud (SolicitudID)',0),
(8,'aprobaciones_propuesta','uq_aprobaciones_propuesta','PropuestaID',0,'ALTER TABLE aprobaciones_propuesta ADD UNIQUE KEY uq_aprobaciones_propuesta (PropuestaID)',0),
(9,'historial_desgloses','PRIMARY','HistorialDesgloseID',0,NULL,1),
(10,'historial_desgloses','uq_historial_aprobacion_desglose','AprobacionID,DesgloseID',0,'ALTER TABLE historial_desgloses ADD UNIQUE KEY uq_historial_aprobacion_desglose (AprobacionID,DesgloseID)',0),
(11,'propuestas','idx_propuestas_solicitud','SolicitudID',1,'ALTER TABLE propuestas ADD KEY idx_propuestas_solicitud (SolicitudID)',0),
(12,'propuestas','idx_propuestas_proveedor','ProveedorID',1,'ALTER TABLE propuestas ADD KEY idx_propuestas_proveedor (ProveedorID)',0),
(13,'desgloses_propuesta','idx_desgloses_propuesta','PropuestaID',1,'ALTER TABLE desgloses_propuesta ADD KEY idx_desgloses_propuesta (PropuestaID)',0);

CREATE TEMPORARY TABLE _siges_ext7_fks (
    Seq INT NOT NULL,
    TableName VARCHAR(64) NOT NULL,
    FkName VARCHAR(64) NOT NULL,
    ChildColumns VARCHAR(255) NOT NULL,
    RefTable VARCHAR(64) NOT NULL,
    RefColumns VARCHAR(255) NOT NULL,
    DeleteRule VARCHAR(16) NOT NULL,
    UpdateRule VARCHAR(16) NOT NULL,
    DdlText TEXT NOT NULL
);
INSERT INTO _siges_ext7_fks VALUES
(1,'propuestas','fk_propuestas_solicitudes','SolicitudID','solicitudes','SolicitudID','RESTRICT','RESTRICT','ALTER TABLE propuestas ADD CONSTRAINT fk_propuestas_solicitudes FOREIGN KEY (SolicitudID) REFERENCES solicitudes (SolicitudID) ON DELETE RESTRICT ON UPDATE RESTRICT'),
(2,'propuestas','fk_propuestas_proveedores','ProveedorID','proveedores','ProveedorID','RESTRICT','RESTRICT','ALTER TABLE propuestas ADD CONSTRAINT fk_propuestas_proveedores FOREIGN KEY (ProveedorID) REFERENCES proveedores (ProveedorID) ON DELETE RESTRICT ON UPDATE RESTRICT'),
(3,'desgloses_propuesta','fk_desgloses_propuesta_propuestas','PropuestaID','propuestas','PropuestaID','RESTRICT','RESTRICT','ALTER TABLE desgloses_propuesta ADD CONSTRAINT fk_desgloses_propuesta_propuestas FOREIGN KEY (PropuestaID) REFERENCES propuestas (PropuestaID) ON DELETE RESTRICT ON UPDATE RESTRICT'),
(4,'desgloses','fk_desgloses_propuestas_solicitud','PropuestaID,SolicitudID','propuestas','PropuestaID,SolicitudID','RESTRICT','CASCADE','ALTER TABLE desgloses ADD CONSTRAINT fk_desgloses_propuestas_solicitud FOREIGN KEY (PropuestaID,SolicitudID) REFERENCES propuestas (PropuestaID,SolicitudID) ON DELETE RESTRICT ON UPDATE CASCADE'),
(5,'desgloses','fk_desgloses_propuesta_linea','DesglosePropuestaID,PropuestaID','desgloses_propuesta','DesglosePropuestaID,PropuestaID','RESTRICT','CASCADE','ALTER TABLE desgloses ADD CONSTRAINT fk_desgloses_propuesta_linea FOREIGN KEY (DesglosePropuestaID,PropuestaID) REFERENCES desgloses_propuesta (DesglosePropuestaID,PropuestaID) ON DELETE RESTRICT ON UPDATE CASCADE'),
(6,'aprobaciones_propuesta','fk_aprobaciones_propuesta_solicitud','PropuestaID,SolicitudID','propuestas','PropuestaID,SolicitudID','RESTRICT','CASCADE','ALTER TABLE aprobaciones_propuesta ADD CONSTRAINT fk_aprobaciones_propuesta_solicitud FOREIGN KEY (PropuestaID,SolicitudID) REFERENCES propuestas (PropuestaID,SolicitudID) ON DELETE RESTRICT ON UPDATE CASCADE'),
(7,'historial_desgloses','fk_historial_desgloses_aprobacion','AprobacionID','aprobaciones_propuesta','AprobacionID','RESTRICT','CASCADE','ALTER TABLE historial_desgloses ADD CONSTRAINT fk_historial_desgloses_aprobacion FOREIGN KEY (AprobacionID) REFERENCES aprobaciones_propuesta (AprobacionID) ON DELETE RESTRICT ON UPDATE CASCADE');

DELIMITER $$

DROP PROCEDURE IF EXISTS __siges_ext7_assert_column$$
CREATE PROCEDURE __siges_ext7_assert_column(
    IN p_table VARCHAR(64), IN p_column VARCHAR(64),
    IN p_data_type VARCHAR(32), IN p_nullable VARCHAR(3),
    IN p_precision INT, IN p_scale INT, IN p_char_length INT,
    IN p_unsigned TINYINT, IN p_auto_increment TINYINT)
BEGIN
    DECLARE v_ok INT DEFAULT 0;
    SELECT COUNT(*) INTO v_ok
    FROM information_schema.COLUMNS c
    WHERE c.TABLE_SCHEMA = DATABASE()
      AND c.TABLE_NAME = p_table
      AND c.COLUMN_NAME = p_column
      AND LOWER(c.DATA_TYPE) = LOWER(p_data_type)
      AND c.IS_NULLABLE = p_nullable
      AND (p_precision < 0 OR c.NUMERIC_PRECISION = p_precision)
      AND (p_scale < 0 OR c.NUMERIC_SCALE = p_scale)
      AND (p_char_length < 0 OR c.CHARACTER_MAXIMUM_LENGTH = p_char_length)
      AND ((LOCATE('unsigned', LOWER(c.COLUMN_TYPE)) > 0) = p_unsigned)
      AND ((LOCATE('auto_increment', LOWER(c.EXTRA)) > 0) = p_auto_increment);
    IF v_ok <> 1 THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'EXT7: columna ausente o incompatible; revisar SHOW CREATE TABLE.';
    END IF;
END$$

DROP PROCEDURE IF EXISTS __siges_ext7_ensure_index$$
CREATE PROCEDURE __siges_ext7_ensure_index(
    IN p_table VARCHAR(64), IN p_name VARCHAR(64),
    IN p_columns VARCHAR(255), IN p_non_unique TINYINT,
    IN p_ddl TEXT, IN p_primary TINYINT)
BEGIN
    DECLARE v_named INT DEFAULT 0;
    DECLARE v_exact_named INT DEFAULT 0;
    DECLARE v_equivalent INT DEFAULT 0;
    DECLARE v_column_count INT DEFAULT 0;
    DECLARE v_sql TEXT;

    SET v_column_count = 1 + LENGTH(p_columns) - LENGTH(REPLACE(p_columns, ',', ''));

    SELECT COUNT(*) INTO v_named
    FROM information_schema.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = p_table
      AND INDEX_NAME = p_name;

    SELECT COUNT(*) INTO v_exact_named
    FROM (
        SELECT INDEX_NAME
        FROM information_schema.STATISTICS
        WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = p_table
          AND INDEX_NAME = p_name AND NON_UNIQUE = p_non_unique
          AND INDEX_TYPE = 'BTREE'
        GROUP BY INDEX_NAME
        HAVING COUNT(*) = v_column_count
           AND GROUP_CONCAT(COLUMN_NAME ORDER BY SEQ_IN_INDEX SEPARATOR ',') = p_columns
           AND SUM(SUB_PART IS NOT NULL) = 0
    ) ix;

    IF v_named > 0 AND v_exact_named = 0 THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'EXT7: nombre de índice existente con definición distinta; intervención manual requerida.';
    END IF;

    SELECT COUNT(*) INTO v_equivalent
    FROM (
        SELECT INDEX_NAME
        FROM information_schema.STATISTICS
        WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = p_table
          AND NON_UNIQUE = p_non_unique AND INDEX_TYPE = 'BTREE'
        GROUP BY INDEX_NAME
        HAVING COUNT(*) = v_column_count
           AND GROUP_CONCAT(COLUMN_NAME ORDER BY SEQ_IN_INDEX SEPARATOR ',') = p_columns
           AND SUM(SUB_PART IS NOT NULL) = 0
    ) ix;

    IF v_equivalent = 0 THEN
        IF p_primary = 1 OR p_ddl IS NULL THEN
            SIGNAL SQLSTATE '45000'
                SET MESSAGE_TEXT = 'EXT7: falta una clave primaria requerida; intervención manual requerida.';
        END IF;
        SET @ext7_dynamic_ddl = p_ddl;
        PREPARE ext7_stmt FROM @ext7_dynamic_ddl;
        EXECUTE ext7_stmt;
        DEALLOCATE PREPARE ext7_stmt;
    END IF;
END$$

DROP PROCEDURE IF EXISTS __siges_ext7_ensure_fk$$
CREATE PROCEDURE __siges_ext7_ensure_fk(
    IN p_table VARCHAR(64), IN p_name VARCHAR(64),
    IN p_columns VARCHAR(255), IN p_ref_table VARCHAR(64),
    IN p_ref_columns VARCHAR(255), IN p_delete_rule VARCHAR(16),
    IN p_update_rule VARCHAR(16), IN p_ddl TEXT)
BEGIN
    DECLARE v_named INT DEFAULT 0;
    DECLARE v_exact_named INT DEFAULT 0;
    DECLARE v_equivalent INT DEFAULT 0;
    DECLARE v_conflicting INT DEFAULT 0;
    DECLARE v_column_count INT DEFAULT 0;
    DECLARE v_sql TEXT;

    SET v_column_count = 1 + LENGTH(p_columns) - LENGTH(REPLACE(p_columns, ',', ''));

    SELECT COUNT(*) INTO v_named
    FROM information_schema.TABLE_CONSTRAINTS
    WHERE CONSTRAINT_SCHEMA = DATABASE() AND TABLE_NAME = p_table
      AND CONSTRAINT_NAME = p_name AND CONSTRAINT_TYPE = 'FOREIGN KEY';

    SELECT COUNT(*) INTO v_exact_named
    FROM (
        SELECT k.CONSTRAINT_NAME
        FROM information_schema.KEY_COLUMN_USAGE k
        JOIN information_schema.REFERENTIAL_CONSTRAINTS r
          ON r.CONSTRAINT_SCHEMA = k.CONSTRAINT_SCHEMA
         AND r.TABLE_NAME = k.TABLE_NAME
         AND r.CONSTRAINT_NAME = k.CONSTRAINT_NAME
        WHERE k.CONSTRAINT_SCHEMA = DATABASE() AND k.TABLE_NAME = p_table
          AND k.CONSTRAINT_NAME = p_name
          AND k.REFERENCED_TABLE_SCHEMA = DATABASE()
        GROUP BY k.CONSTRAINT_NAME
        HAVING COUNT(*) = v_column_count
           AND GROUP_CONCAT(k.COLUMN_NAME ORDER BY k.ORDINAL_POSITION SEPARATOR ',') = p_columns
           AND MIN(k.REFERENCED_TABLE_NAME) = p_ref_table
           AND GROUP_CONCAT(k.REFERENCED_COLUMN_NAME ORDER BY k.ORDINAL_POSITION SEPARATOR ',') = p_ref_columns
           AND MIN(r.DELETE_RULE) = p_delete_rule
           AND MIN(r.UPDATE_RULE) = p_update_rule
    ) fk;

    IF v_named > 0 AND v_exact_named = 0 THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'EXT7: nombre de FK existente con definición distinta; intervención manual requerida.';
    END IF;

    SELECT COUNT(*) INTO v_equivalent
    FROM (
        SELECT k.CONSTRAINT_NAME
        FROM information_schema.KEY_COLUMN_USAGE k
        JOIN information_schema.REFERENTIAL_CONSTRAINTS r
          ON r.CONSTRAINT_SCHEMA = k.CONSTRAINT_SCHEMA
         AND r.TABLE_NAME = k.TABLE_NAME
         AND r.CONSTRAINT_NAME = k.CONSTRAINT_NAME
        WHERE k.CONSTRAINT_SCHEMA = DATABASE() AND k.TABLE_NAME = p_table
          AND k.REFERENCED_TABLE_SCHEMA = DATABASE()
        GROUP BY k.CONSTRAINT_NAME
        HAVING COUNT(*) = v_column_count
           AND GROUP_CONCAT(k.COLUMN_NAME ORDER BY k.ORDINAL_POSITION SEPARATOR ',') = p_columns
           AND MIN(k.REFERENCED_TABLE_NAME) = p_ref_table
           AND GROUP_CONCAT(k.REFERENCED_COLUMN_NAME ORDER BY k.ORDINAL_POSITION SEPARATOR ',') = p_ref_columns
           AND MIN(r.DELETE_RULE) = p_delete_rule
           AND MIN(r.UPDATE_RULE) = p_update_rule
    ) fk;

    IF v_equivalent = 0 THEN
        SELECT COUNT(DISTINCT CONSTRAINT_NAME) INTO v_conflicting
        FROM information_schema.KEY_COLUMN_USAGE
        WHERE CONSTRAINT_SCHEMA = DATABASE() AND TABLE_NAME = p_table
          AND REFERENCED_TABLE_NAME IS NOT NULL
          AND FIND_IN_SET(COLUMN_NAME, p_columns) > 0;
        IF v_conflicting > 0 THEN
            SIGNAL SQLSTATE '45000'
                SET MESSAGE_TEXT = 'EXT7: columnas de FK ya participan en otra relación; intervención manual requerida.';
        END IF;
        SET @ext7_dynamic_ddl = p_ddl;
        PREPARE ext7_stmt FROM @ext7_dynamic_ddl;
        EXECUTE ext7_stmt;
        DEALLOCATE PREPARE ext7_stmt;
    END IF;
END$$

-- Esta fase solo comprueba colisiones por nombre y relaciones incompatibles;
-- se ejecuta antes de cualquier ALTER/CREATE TABLE de la migración.
DROP PROCEDURE IF EXISTS __siges_ext7_precheck_objects$$
CREATE PROCEDURE __siges_ext7_precheck_objects()
BEGIN
    DECLARE v_done TINYINT DEFAULT 0;
    DECLARE v_table VARCHAR(64);
    DECLARE v_name VARCHAR(64);
    DECLARE v_columns VARCHAR(255);
    DECLARE v_non_unique TINYINT;
    DECLARE v_primary TINYINT;
    DECLARE v_count INT DEFAULT 0;
    DECLARE v_child_columns VARCHAR(255);
    DECLARE v_parent VARCHAR(64);
    DECLARE v_parent_columns VARCHAR(255);
    DECLARE v_delete_rule VARCHAR(16);
    DECLARE v_update_rule VARCHAR(16);
    DECLARE cur_i CURSOR FOR
        SELECT TableName, IndexName, ColumnsList, NonUnique, IsPrimary
        FROM _siges_ext7_indexes ORDER BY Seq;
    DECLARE cur_f CURSOR FOR
        SELECT TableName, FkName, ChildColumns, RefTable, RefColumns, DeleteRule, UpdateRule
        FROM _siges_ext7_fks ORDER BY Seq;
    DECLARE CONTINUE HANDLER FOR NOT FOUND SET v_done = 1;

    OPEN cur_i;
    index_check: LOOP
        FETCH cur_i INTO v_table, v_name, v_columns, v_non_unique, v_primary;
        IF v_done = 1 THEN LEAVE index_check; END IF;
        SELECT COUNT(*) INTO v_count
        FROM information_schema.STATISTICS
        WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME=v_table AND INDEX_NAME=v_name;
        IF v_count > 0 THEN
            SELECT COUNT(*) INTO v_count FROM (
                SELECT INDEX_NAME FROM information_schema.STATISTICS
                WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME=v_table AND INDEX_NAME=v_name
                  AND NON_UNIQUE=v_non_unique AND INDEX_TYPE='BTREE'
                GROUP BY INDEX_NAME
                HAVING COUNT(*)=1+LENGTH(v_columns)-LENGTH(REPLACE(v_columns,',',''))
                   AND GROUP_CONCAT(COLUMN_NAME ORDER BY SEQ_IN_INDEX SEPARATOR ',')=v_columns
                   AND SUM(SUB_PART IS NOT NULL)=0
            ) q;
            IF v_count = 0 THEN
                SIGNAL SQLSTATE '45000'
                    SET MESSAGE_TEXT='EXT7: nombre de índice oficial ya ocupado por otra definición; no se aplicó DDL.';
            END IF;
        END IF;
    END LOOP;
    CLOSE cur_i;

    SET v_done=0;
    OPEN cur_f;
    fk_check: LOOP
        FETCH cur_f INTO v_table,v_name,v_child_columns,v_parent,v_parent_columns,v_delete_rule,v_update_rule;
        IF v_done = 1 THEN LEAVE fk_check; END IF;
        SELECT COUNT(*) INTO v_count
        FROM information_schema.TABLE_CONSTRAINTS
        WHERE CONSTRAINT_SCHEMA=DATABASE() AND TABLE_NAME=v_table
          AND CONSTRAINT_NAME=v_name AND CONSTRAINT_TYPE='FOREIGN KEY';
        IF v_count > 0 THEN
            SELECT COUNT(*) INTO v_count FROM (
                SELECT k.CONSTRAINT_NAME
                FROM information_schema.KEY_COLUMN_USAGE k
                JOIN information_schema.REFERENTIAL_CONSTRAINTS r
                  ON r.CONSTRAINT_SCHEMA=k.CONSTRAINT_SCHEMA AND r.TABLE_NAME=k.TABLE_NAME
                 AND r.CONSTRAINT_NAME=k.CONSTRAINT_NAME
                WHERE k.CONSTRAINT_SCHEMA=DATABASE() AND k.TABLE_NAME=v_table
                  AND k.CONSTRAINT_NAME=v_name AND k.REFERENCED_TABLE_SCHEMA=DATABASE()
                GROUP BY k.CONSTRAINT_NAME
                HAVING COUNT(*)=1+LENGTH(v_child_columns)-LENGTH(REPLACE(v_child_columns,',',''))
                   AND GROUP_CONCAT(k.COLUMN_NAME ORDER BY k.ORDINAL_POSITION SEPARATOR ',')=v_child_columns
                   AND MIN(k.REFERENCED_TABLE_NAME)=v_parent
                   AND GROUP_CONCAT(k.REFERENCED_COLUMN_NAME ORDER BY k.ORDINAL_POSITION SEPARATOR ',')=v_parent_columns
                   AND MIN(r.DELETE_RULE)=v_delete_rule AND MIN(r.UPDATE_RULE)=v_update_rule
            ) q;
            IF v_count = 0 THEN
                SIGNAL SQLSTATE '45000'
                    SET MESSAGE_TEXT='EXT7: nombre de FK oficial ya ocupado por otra definición; no se aplicó DDL.';
            END IF;
        END IF;
        SELECT COUNT(DISTINCT CONSTRAINT_NAME) INTO v_count
        FROM information_schema.KEY_COLUMN_USAGE
        WHERE CONSTRAINT_SCHEMA=DATABASE() AND TABLE_NAME=v_table
          AND REFERENCED_TABLE_NAME IS NOT NULL
          AND FIND_IN_SET(COLUMN_NAME,v_child_columns)>0
          AND CONSTRAINT_NAME<>v_name;
        IF v_count > 0 THEN
            -- Una FK equivalente con otro nombre se admite; otra relación no.
            SELECT COUNT(*) INTO v_count FROM (
                SELECT k.CONSTRAINT_NAME
                FROM information_schema.KEY_COLUMN_USAGE k
                JOIN information_schema.REFERENTIAL_CONSTRAINTS r
                  ON r.CONSTRAINT_SCHEMA=k.CONSTRAINT_SCHEMA AND r.TABLE_NAME=k.TABLE_NAME
                 AND r.CONSTRAINT_NAME=k.CONSTRAINT_NAME
                WHERE k.CONSTRAINT_SCHEMA=DATABASE() AND k.TABLE_NAME=v_table
                  AND k.REFERENCED_TABLE_SCHEMA=DATABASE()
                GROUP BY k.CONSTRAINT_NAME
                HAVING COUNT(*)=1+LENGTH(v_child_columns)-LENGTH(REPLACE(v_child_columns,',',''))
                   AND GROUP_CONCAT(k.COLUMN_NAME ORDER BY k.ORDINAL_POSITION SEPARATOR ',')=v_child_columns
                   AND MIN(k.REFERENCED_TABLE_NAME)=v_parent
                   AND GROUP_CONCAT(k.REFERENCED_COLUMN_NAME ORDER BY k.ORDINAL_POSITION SEPARATOR ',')=v_parent_columns
                   AND MIN(r.DELETE_RULE)=v_delete_rule AND MIN(r.UPDATE_RULE)=v_update_rule
            ) q;
            IF v_count=0 THEN
                SIGNAL SQLSTATE '45000'
                    SET MESSAGE_TEXT='EXT7: columnas ya participan en una FK diferente; no se aplicó DDL.';
            END IF;
        END IF;
    END LOOP;
    CLOSE cur_f;
END$$

DROP PROCEDURE IF EXISTS __siges_ext7_migrate_local$$
CREATE PROCEDURE __siges_ext7_migrate_local()
BEGIN
    DECLARE v_count INT DEFAULT 0;
    DECLARE v_engine_count INT DEFAULT 0;
    DECLARE v_done TINYINT DEFAULT 0;
    DECLARE v_table VARCHAR(64);
    DECLARE v_index VARCHAR(64);
    DECLARE v_columns VARCHAR(255);
    DECLARE v_non_unique TINYINT;
    DECLARE v_ddl TEXT;
    DECLARE v_primary TINYINT;
    DECLARE v_child VARCHAR(64);
    DECLARE v_fk VARCHAR(64);
    DECLARE v_child_columns VARCHAR(255);
    DECLARE v_parent VARCHAR(64);
    DECLARE v_parent_columns VARCHAR(255);
    DECLARE v_delete_rule VARCHAR(16);
    DECLARE v_update_rule VARCHAR(16);
    DECLARE v_fk_ddl TEXT;

    DECLARE cur_indexes CURSOR FOR
        SELECT TableName, IndexName, ColumnsList, NonUnique, DdlText, IsPrimary
        FROM _siges_ext7_indexes ORDER BY Seq;
    DECLARE cur_fks CURSOR FOR
        SELECT TableName, FkName, ChildColumns, RefTable, RefColumns,
               DeleteRule, UpdateRule, DdlText
        FROM _siges_ext7_fks ORDER BY Seq;
    DECLARE CONTINUE HANDLER FOR NOT FOUND SET v_done = 1;

    IF DATABASE() IS NULL OR DATABASE() <> 'SIGES_LOCAL' THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'EXT7: seleccione SIGES_LOCAL antes de continuar.';
    END IF;

    CALL __siges_ext7_precheck_objects();

    SELECT COUNT(*) INTO v_count
    FROM information_schema.TABLES
    WHERE TABLE_SCHEMA = DATABASE()
      AND TABLE_NAME IN ('solicitudes', 'desgloses', 'proveedores', 'propuestas', 'desgloses_propuesta');
    IF v_count <> 5 THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'EXT7: faltan tablas base EXT1/EXT4; revisar 04_Modulo_Externo.sql.';
    END IF;

    SELECT COUNT(*) INTO v_engine_count
    FROM information_schema.TABLES
    WHERE TABLE_SCHEMA = DATABASE()
      AND TABLE_NAME IN ('solicitudes', 'desgloses', 'proveedores', 'propuestas', 'desgloses_propuesta')
      AND ENGINE = 'InnoDB';
    IF v_engine_count <> 5 THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'EXT7: todas las tablas base deben usar InnoDB.';
    END IF;

    -- Tipos usados por las relaciones compuestas (INT firmado, no UNSIGNED).
    CALL __siges_ext7_assert_column('solicitudes','SolicitudID','int','NO',10,0,-1,0,1);
    CALL __siges_ext7_assert_column('desgloses','SolicitudID','int','NO',10,0,-1,0,0);
    CALL __siges_ext7_assert_column('propuestas','PropuestaID','int','NO',10,0,-1,0,1);
    CALL __siges_ext7_assert_column('propuestas','SolicitudID','int','NO',10,0,-1,0,0);
    CALL __siges_ext7_assert_column('propuestas','ProveedorID','int','NO',10,0,-1,0,0);
    CALL __siges_ext7_assert_column('propuestas','Aprobada','tinyint','NO',3,0,-1,0,0);
    CALL __siges_ext7_assert_column('proveedores','ProveedorID','int','NO',10,0,-1,0,1);
    CALL __siges_ext7_assert_column('desgloses_propuesta','DesglosePropuestaID','int','NO',10,0,-1,0,1);
    CALL __siges_ext7_assert_column('desgloses_propuesta','PropuestaID','int','NO',10,0,-1,0,0);

    -- IVA/Total deben seguir siendo columnas generadas; este script no las toca.
    CALL __siges_ext7_assert_column('desgloses','Horas','decimal','YES',10,2,-1,0,0);
    CALL __siges_ext7_assert_column('desgloses','Monto','decimal','YES',14,2,-1,0,0);
    CALL __siges_ext7_assert_column('desgloses','IVA','decimal','YES',14,2,-1,0,0);
    CALL __siges_ext7_assert_column('desgloses','Total','decimal','YES',15,2,-1,0,0);
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.COLUMNS
        WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'desgloses'
          AND COLUMN_NAME = 'IVA' AND EXTRA LIKE '%GENERATED%'
          AND LOWER(REPLACE(REPLACE(REPLACE(REPLACE(GENERATION_EXPRESSION,' ',''),'`',''),'(',''),')',''))='round(monto*0.13,2)'
    ) OR NOT EXISTS (
        SELECT 1 FROM information_schema.COLUMNS
        WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'desgloses'
          AND COLUMN_NAME = 'Total' AND EXTRA LIKE '%GENERATED%'
          AND LOWER(REPLACE(REPLACE(REPLACE(REPLACE(GENERATION_EXPRESSION,' ',''),'`',''),'(',''),')','')) IN ('monto+iva','monto+round(monto*0.13,2)')
    ) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'EXT7: IVA y Total deben ser columnas generadas en desgloses.';
    END IF;

    -- Una columna de procedencia existente debe coincidir con el DDL oficial.
    SELECT COUNT(*) INTO v_count
    FROM information_schema.COLUMNS
    WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='desgloses'
      AND COLUMN_NAME IN ('PropuestaID','DesglosePropuestaID');
    IF v_count=1 THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'EXT7: solo existe una de las columnas de procedencia; revisar instalación parcial antes de migrar.';
    END IF;
    IF EXISTS (SELECT 1 FROM information_schema.COLUMNS WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='desgloses' AND COLUMN_NAME='PropuestaID') THEN
        CALL __siges_ext7_assert_column('desgloses','PropuestaID','int','YES',10,0,-1,0,0);
    END IF;
    IF EXISTS (SELECT 1 FROM information_schema.COLUMNS WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='desgloses' AND COLUMN_NAME='DesglosePropuestaID') THEN
        CALL __siges_ext7_assert_column('desgloses','DesglosePropuestaID','int','YES',10,0,-1,0,0);
    END IF;

    -- Si las tablas EXT7 ya existen, deben coincidir en columnas y tipos.
    IF EXISTS (SELECT 1 FROM information_schema.TABLES WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='aprobaciones_propuesta') THEN
        IF (SELECT ENGINE FROM information_schema.TABLES WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='aprobaciones_propuesta') <> 'InnoDB'
           OR (SELECT TABLE_COLLATION FROM information_schema.TABLES WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='aprobaciones_propuesta') <> 'utf8mb4_unicode_ci'
           OR (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='aprobaciones_propuesta') <> 7 THEN
            SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'EXT7: aprobaciones_propuesta tiene definición incompatible.';
        END IF;
        CALL __siges_ext7_assert_column('aprobaciones_propuesta','AprobacionID','int','NO',10,0,-1,0,1);
        CALL __siges_ext7_assert_column('aprobaciones_propuesta','SolicitudID','int','NO',10,0,-1,0,0);
        CALL __siges_ext7_assert_column('aprobaciones_propuesta','PropuestaID','int','NO',10,0,-1,0,0);
        CALL __siges_ext7_assert_column('aprobaciones_propuesta','Usuario','varchar','NO',-1,-1,50,0,0);
        CALL __siges_ext7_assert_column('aprobaciones_propuesta','FechaAprobacion','datetime','NO',-1,-1,-1,0,0);
        CALL __siges_ext7_assert_column('aprobaciones_propuesta','DatosAnterioresJson','longtext','NO',-1,-1,-1,0,0);
        CALL __siges_ext7_assert_column('aprobaciones_propuesta','DatosNuevosJson','longtext','NO',-1,-1,-1,0,0);
    END IF;

    IF EXISTS (SELECT 1 FROM information_schema.TABLES WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='historial_desgloses') THEN
        IF (SELECT ENGINE FROM information_schema.TABLES WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='historial_desgloses') <> 'InnoDB'
           OR (SELECT TABLE_COLLATION FROM information_schema.TABLES WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='historial_desgloses') <> 'utf8mb4_unicode_ci'
           OR (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='historial_desgloses') <> 14 THEN
            SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'EXT7: historial_desgloses tiene definición incompatible.';
        END IF;
        CALL __siges_ext7_assert_column('historial_desgloses','HistorialDesgloseID','int','NO',10,0,-1,0,1);
        CALL __siges_ext7_assert_column('historial_desgloses','AprobacionID','int','NO',10,0,-1,0,0);
        CALL __siges_ext7_assert_column('historial_desgloses','DesgloseID','int','NO',10,0,-1,0,0);
        CALL __siges_ext7_assert_column('historial_desgloses','SolicitudID','int','NO',10,0,-1,0,0);
        CALL __siges_ext7_assert_column('historial_desgloses','DesglosePropuestaID','int','YES',10,0,-1,0,0);
        CALL __siges_ext7_assert_column('historial_desgloses','PropuestaID','int','YES',10,0,-1,0,0);
        CALL __siges_ext7_assert_column('historial_desgloses','Mes','tinyint','YES',3,0,-1,1,0);
        CALL __siges_ext7_assert_column('historial_desgloses','Anio','smallint','YES',5,0,-1,1,0);
        CALL __siges_ext7_assert_column('historial_desgloses','Horas','decimal','YES',10,2,-1,0,0);
        CALL __siges_ext7_assert_column('historial_desgloses','Monto','decimal','YES',14,2,-1,0,0);
        CALL __siges_ext7_assert_column('historial_desgloses','IVA','decimal','YES',14,2,-1,0,0);
        CALL __siges_ext7_assert_column('historial_desgloses','Total','decimal','YES',15,2,-1,0,0);
        CALL __siges_ext7_assert_column('historial_desgloses','Observaciones','text','YES',-1,-1,-1,0,0);
        CALL __siges_ext7_assert_column('historial_desgloses','PorcentajeCobro','decimal','YES',5,2,-1,0,0);
    END IF;

    -- No se infiere ni se rellena el origen de filas antiguas. Si ya hay una
    -- aprobación, detenerse para que el equipo clasifique manualmente antes.
    SELECT COUNT(*) INTO v_count FROM propuestas WHERE Aprobada = 1;
    IF v_count > 0 THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'EXT7: hay propuestas aprobadas previas; clasificar procedencia manualmente antes de migrar.';
    END IF;
    IF EXISTS (SELECT 1 FROM information_schema.TABLES WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='aprobaciones_propuesta') THEN
        SET @ext7_count_sql = 'SELECT COUNT(*) INTO @ext7_approval_rows FROM SIGES_LOCAL.aprobaciones_propuesta';
        PREPARE ext7_count_stmt FROM @ext7_count_sql;
        EXECUTE ext7_count_stmt;
        DEALLOCATE PREPARE ext7_count_stmt;
        IF @ext7_approval_rows > 0 THEN
            SIGNAL SQLSTATE '45000'
                SET MESSAGE_TEXT = 'EXT7: existen aprobaciones históricas sin columnas de procedencia; revisión manual requerida.';
        END IF;
    END IF;

    -- Validar relaciones base EXT4 y evitar que una FK nueva oculte huérfanos.
    IF EXISTS (SELECT 1 FROM propuestas p LEFT JOIN solicitudes s ON s.SolicitudID=p.SolicitudID WHERE s.SolicitudID IS NULL)
       OR EXISTS (SELECT 1 FROM propuestas p LEFT JOIN proveedores v ON v.ProveedorID=p.ProveedorID WHERE v.ProveedorID IS NULL)
       OR EXISTS (SELECT 1 FROM desgloses_propuesta dp LEFT JOIN propuestas p ON p.PropuestaID=dp.PropuestaID WHERE p.PropuestaID IS NULL) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'EXT7: hay relaciones EXT4 huérfanas; corregir manualmente antes de migrar.';
    END IF;

    -- No crear las FKs si ya hay una trazabilidad parcial o huérfana. Los
    -- pares NULL/NULL representan correctamente desgloses anteriores a EXT7.
    IF EXISTS (SELECT 1 FROM information_schema.COLUMNS WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='desgloses' AND COLUMN_NAME='PropuestaID')
       AND EXISTS (SELECT 1 FROM information_schema.COLUMNS WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='desgloses' AND COLUMN_NAME='DesglosePropuestaID') THEN
        IF EXISTS (
            SELECT 1 FROM desgloses d
            LEFT JOIN propuestas p ON p.PropuestaID=d.PropuestaID AND p.SolicitudID=d.SolicitudID
            LEFT JOIN desgloses_propuesta dp ON dp.DesglosePropuestaID=d.DesglosePropuestaID AND dp.PropuestaID=d.PropuestaID
            WHERE (d.PropuestaID IS NULL) <> (d.DesglosePropuestaID IS NULL)
               OR (d.PropuestaID IS NOT NULL AND p.PropuestaID IS NULL)
               OR (d.DesglosePropuestaID IS NOT NULL AND dp.DesglosePropuestaID IS NULL)
        ) OR EXISTS (
            SELECT 1 FROM desgloses
            WHERE DesglosePropuestaID IS NOT NULL
            GROUP BY DesglosePropuestaID HAVING COUNT(*) > 1
        ) THEN
            SIGNAL SQLSTATE '45000'
                SET MESSAGE_TEXT = 'EXT7: desgloses contiene procedencia parcial, huérfana o duplicada; revisión manual requerida.';
        END IF;
    END IF;

    -- No inferir ni volver a asociar filas históricas existentes en estas
    -- tablas; una instalación con datos necesita validación de EXT7 manual.
    IF EXISTS (SELECT 1 FROM information_schema.TABLES WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='historial_desgloses') THEN
        SET @ext7_history_sql = 'SELECT COUNT(*) INTO @ext7_history_rows FROM SIGES_LOCAL.historial_desgloses';
        PREPARE ext7_history_stmt FROM @ext7_history_sql;
        EXECUTE ext7_history_stmt;
        DEALLOCATE PREPARE ext7_history_stmt;
        IF @ext7_history_rows > 0 THEN
            SIGNAL SQLSTATE '45000'
                SET MESSAGE_TEXT = 'EXT7: historial_desgloses ya contiene filas; validar integridad/manual antes de migrar.';
        END IF;
    END IF;

    -- Columnas nuevas nullable: todas las filas actuales permanecen sin origen.
    IF NOT EXISTS (SELECT 1 FROM information_schema.COLUMNS WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='desgloses' AND COLUMN_NAME='PropuestaID') THEN
        ALTER TABLE desgloses ADD COLUMN PropuestaID INT NULL;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM information_schema.COLUMNS WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='desgloses' AND COLUMN_NAME='DesglosePropuestaID') THEN
        ALTER TABLE desgloses ADD COLUMN DesglosePropuestaID INT NULL;
    END IF;

    -- Crear las tablas oficiales solamente si realmente faltan.
    IF NOT EXISTS (SELECT 1 FROM information_schema.TABLES WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='aprobaciones_propuesta') THEN
        CREATE TABLE aprobaciones_propuesta (
            AprobacionID INT NOT NULL AUTO_INCREMENT,
            SolicitudID INT NOT NULL,
            PropuestaID INT NOT NULL,
            Usuario VARCHAR(50) NOT NULL,
            FechaAprobacion DATETIME NOT NULL,
            DatosAnterioresJson LONGTEXT NOT NULL,
            DatosNuevosJson LONGTEXT NOT NULL,
            PRIMARY KEY (AprobacionID)
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.TABLES WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='historial_desgloses') THEN
        CREATE TABLE historial_desgloses (
            HistorialDesgloseID INT NOT NULL AUTO_INCREMENT,
            AprobacionID INT NOT NULL,
            DesgloseID INT NOT NULL,
            SolicitudID INT NOT NULL,
            DesglosePropuestaID INT NULL,
            PropuestaID INT NULL,
            Mes TINYINT UNSIGNED NULL,
            Anio SMALLINT UNSIGNED NULL,
            Horas DECIMAL(10,2) NULL,
            Monto DECIMAL(14,2) NULL,
            IVA DECIMAL(14,2) NULL,
            Total DECIMAL(15,2) NULL,
            Observaciones TEXT NULL,
            PorcentajeCobro DECIMAL(5,2) NULL,
            PRIMARY KEY (HistorialDesgloseID)
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
    END IF;

    -- Índices: se crean solo cuando no hay uno equivalente por definición.
    SET v_done = 0;
    OPEN cur_indexes;
    index_loop: LOOP
        FETCH cur_indexes INTO v_table, v_index, v_columns, v_non_unique, v_ddl, v_primary;
        IF v_done = 1 THEN LEAVE index_loop; END IF;
        CALL __siges_ext7_ensure_index(v_table,v_index,v_columns,v_non_unique,v_ddl,v_primary);
    END LOOP;
    CLOSE cur_indexes;

    -- Relaciones EXT4 oficiales y FKs compuestas EXT7.
    SET v_done = 0;
    OPEN cur_fks;
    fk_loop: LOOP
        FETCH cur_fks INTO v_table,v_fk,v_child_columns,v_parent,v_parent_columns,v_delete_rule,v_update_rule,v_fk_ddl;
        IF v_done = 1 THEN LEAVE fk_loop; END IF;
        CALL __siges_ext7_ensure_fk(v_table,v_fk,v_child_columns,v_parent,v_parent_columns,v_delete_rule,v_update_rule,v_fk_ddl);
    END LOOP;
    CLOSE cur_fks;

    -- Comprobación final mínima antes de retirar el procedimiento.
    IF NOT EXISTS (SELECT 1 FROM information_schema.COLUMNS WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='desgloses' AND COLUMN_NAME='PropuestaID' AND DATA_TYPE='int' AND IS_NULLABLE='YES')
       OR NOT EXISTS (SELECT 1 FROM information_schema.COLUMNS WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='desgloses' AND COLUMN_NAME='DesglosePropuestaID' AND DATA_TYPE='int' AND IS_NULLABLE='YES')
       OR NOT EXISTS (SELECT 1 FROM information_schema.TABLES WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='aprobaciones_propuesta' AND ENGINE='InnoDB')
       OR NOT EXISTS (SELECT 1 FROM information_schema.TABLES WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='historial_desgloses' AND ENGINE='InnoDB') THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'EXT7: la verificación posterior no pasó; detener el despliegue.';
    END IF;
END$$

DELIMITER ;

DELIMITER $$
CALL __siges_ext7_migrate_local()$$
DELIMITER ;

DROP PROCEDURE IF EXISTS __siges_ext7_migrate_local;
DROP PROCEDURE IF EXISTS __siges_ext7_precheck_objects;
DROP PROCEDURE IF EXISTS __siges_ext7_ensure_fk;
DROP PROCEDURE IF EXISTS __siges_ext7_ensure_index;
DROP PROCEDURE IF EXISTS __siges_ext7_assert_column;
DROP TEMPORARY TABLE IF EXISTS _siges_ext7_fks;
DROP TEMPORARY TABLE IF EXISTS _siges_ext7_indexes;

-- =====================================================================
-- Consultas posteriores (solo lectura; revisar sus resultados).
-- =====================================================================
SELECT TABLE_NAME, ENGINE, TABLE_COLLATION
FROM information_schema.TABLES
WHERE TABLE_SCHEMA = 'SIGES_LOCAL'
  AND TABLE_NAME IN ('desgloses','aprobaciones_propuesta','historial_desgloses');

SELECT TABLE_NAME, COLUMN_NAME, COLUMN_TYPE, IS_NULLABLE, EXTRA,
       GENERATION_EXPRESSION
FROM information_schema.COLUMNS
WHERE TABLE_SCHEMA = 'SIGES_LOCAL'
  AND ((TABLE_NAME='desgloses' AND COLUMN_NAME IN ('PropuestaID','DesglosePropuestaID','IVA','Total'))
    OR TABLE_NAME IN ('aprobaciones_propuesta','historial_desgloses'))
ORDER BY TABLE_NAME, ORDINAL_POSITION;

SELECT TABLE_NAME, INDEX_NAME, NON_UNIQUE, SEQ_IN_INDEX, COLUMN_NAME, INDEX_TYPE
FROM information_schema.STATISTICS
WHERE TABLE_SCHEMA = 'SIGES_LOCAL'
  AND TABLE_NAME IN ('propuestas','desgloses_propuesta','desgloses','aprobaciones_propuesta','historial_desgloses')
ORDER BY TABLE_NAME, INDEX_NAME, SEQ_IN_INDEX;

SELECT k.TABLE_NAME, k.CONSTRAINT_NAME, k.COLUMN_NAME, k.ORDINAL_POSITION,
       k.REFERENCED_TABLE_NAME, k.REFERENCED_COLUMN_NAME,
       r.DELETE_RULE, r.UPDATE_RULE
FROM information_schema.KEY_COLUMN_USAGE k
LEFT JOIN information_schema.REFERENTIAL_CONSTRAINTS r
  ON r.CONSTRAINT_SCHEMA=k.CONSTRAINT_SCHEMA
 AND r.TABLE_NAME=k.TABLE_NAME
 AND r.CONSTRAINT_NAME=k.CONSTRAINT_NAME
WHERE k.CONSTRAINT_SCHEMA='SIGES_LOCAL'
  AND k.TABLE_NAME IN ('propuestas','desgloses_propuesta','desgloses','aprobaciones_propuesta','historial_desgloses')
ORDER BY k.TABLE_NAME, k.CONSTRAINT_NAME, k.ORDINAL_POSITION;

-- Las filas previas conservan NULL en ambas columnas de procedencia.
SELECT COUNT(*) AS DesglosesSinProcedencia FROM SIGES_LOCAL.desgloses
WHERE PropuestaID IS NULL AND DesglosePropuestaID IS NULL;
