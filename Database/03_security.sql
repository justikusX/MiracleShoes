-- =====================================================================
--  «Чудо Обувь» — отдельная учётная запись PostgreSQL для приложения.
--  Выполнять в DBeaver в базе miracle_shoes целиком (Alt+X)
--  после 01_schema.sql и 02_data.sql, под пользователем postgres.
--
--  Приложение подключается как shoes_app (см. appsettings.json),
--  поэтому ему не нужен пароль суперпользователя postgres.
-- =====================================================================

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'shoes_app') THEN
        CREATE ROLE shoes_app LOGIN PASSWORD 'Shoes_App_2027';
    ELSE
        ALTER ROLE shoes_app LOGIN PASSWORD 'Shoes_App_2027';
    END IF;

    EXECUTE format('GRANT CONNECT ON DATABASE %I TO shoes_app', current_database());
END;
$$;

GRANT USAGE ON SCHEMA public TO shoes_app;

-- Каталог, пользователи и справочники — только чтение
GRANT SELECT ON roles, users, categories, subcategories, manufacturers,
                sizes, products, stock_items TO shoes_app;
GRANT SELECT ON v_catalog, v_orders, v_order_lines TO shoes_app;

-- Заказы приложение создаёт, изменяет и удаляет.
-- Остатки (stock_items) меняет только триггер fn_order_items_stock.
GRANT SELECT, INSERT, UPDATE, DELETE ON orders, order_items TO shoes_app;
GRANT USAGE, SELECT ON SEQUENCE orders_id_seq, order_items_id_seq TO shoes_app;
