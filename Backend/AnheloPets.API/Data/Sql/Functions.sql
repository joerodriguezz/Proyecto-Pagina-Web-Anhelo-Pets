-- ============================================================
-- Funciones de base de datos que usa la API.
--
-- Las ejecuta la migración BaselineExistingSchema (solo en una base vacía),
-- ANTES de Tables.sql, porque las tablas usan generate_id()/generate_user_id()
-- como valor por defecto de sus llaves primarias.
--
-- El resto de funciones del antiguo database/routines.sql se eliminó: eran del
-- esquema anterior (IDs numéricos), ya no compilaban y la API no las usa.
-- ============================================================

CREATE OR REPLACE FUNCTION generate_user_id() RETURNS text AS $$
    DECLARE
        next_value bigint;
    BEGIN
        -- Obtén el siguiente valor de una secuencia (si no existe, crea una)
        CREATE SEQUENCE IF NOT EXISTS user_id_seq START WITH 1 INCREMENT BY 1;
        next_value := nextval('user_id_seq');
     
        -- Formatea el número como 'USR-000001'
        RETURN 'USR-' || LPAD(next_value::text, 3, '0');
    END;
    $$ LANGUAGE plpgsql
    SET search_path = anhelopets, public;

CREATE OR REPLACE FUNCTION generate_id(p_tipo_id TEXT) RETURNS text AS $$
DECLARE
    next_value bigint;
    seq_name text;
BEGIN
    -- Limpiamos y normalizamos el nombre de la secuencia en minúsculas
    seq_name := lower(p_tipo_id) || '_id_seq';

  
    EXECUTE format('CREATE SEQUENCE IF NOT EXISTS %I START WITH 1 INCREMENT BY 1', seq_name);
 
    -- Obtenemos el siguiente valor de la secuencia
    next_value := nextval(seq_name::regclass);
 
    -- Formatea el número como 'USR-000001' (guion y 6 dígitos de relleno)
    RETURN upper(p_tipo_id) || '-' || LPAD(next_value::text, 6, '0');
END;
$$ LANGUAGE plpgsql
SET search_path = anhelopets, public;

CREATE OR REPLACE FUNCTION fn_get_pet_catalog(
    p_species text DEFAULT NULL,
    p_status text DEFAULT 'Disponible',
    p_search text DEFAULT NULL
)
RETURNS TABLE (
    animal_id text,
    animal_name varchar(100),
    species varchar(100),
    breed varchar(100),
    birth_date date,
    age_years integer,
    age_months integer,
    sex varchar(20),
    size varchar(20),
    animal_status varchar(50),
    health_status varchar(50),
    description text,
    photo_url text,
    personality varchar(200)
)
LANGUAGE sql
STABLE
SET search_path = anhelopets, public
AS $$
    SELECT
        a.animal_id,
        a.animal_name,
        a.species,
        a.breed,
        a.birth_date,
        CASE
            WHEN a.birth_date IS NULL THEN NULL
            ELSE date_part('year', age(CURRENT_DATE, a.birth_date))::integer
        END AS age_years,
        CASE
            WHEN a.birth_date IS NULL THEN NULL
            ELSE (
                date_part('year', age(CURRENT_DATE, a.birth_date))::integer * 12
                + date_part('month', age(CURRENT_DATE, a.birth_date))::integer
            )
        END AS age_months,
        a.sex,
        a.size,
        a.animal_status,
        a.health_status,
        a.description,
        ap.photo_url,
        a.personality
    FROM animals a
    LEFT JOIN LATERAL (
        SELECT animal_photos.photo_url
        FROM animal_photos
        WHERE animal_photos.animal_id = a.animal_id
        ORDER BY animal_photos.is_primary DESC, animal_photos.display_order, animal_photos.animal_photo_id
        LIMIT 1
    ) ap ON true
    WHERE (p_species IS NULL OR btrim(p_species) = '' OR a.species = btrim(p_species))
      AND (p_status IS NULL OR btrim(p_status) = '' OR p_status = 'Todos' OR a.animal_status = btrim(p_status))
      AND (
          p_search IS NULL OR btrim(p_search) = ''
          OR a.animal_name ILIKE '%' || btrim(p_search) || '%'
          OR a.breed ILIKE '%' || btrim(p_search) || '%'
      )
    ORDER BY a.created_at DESC NULLS LAST, a.animal_id DESC;
$$;
