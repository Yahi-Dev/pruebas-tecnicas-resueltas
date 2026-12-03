-- PARA USAR ESTE ARCHIVO
-- Qué hace: crea la base CuentasDapperAdo si no existe y deja la sesión en ella. Después van 02 y 03.
-- Cómo se corre (los tres juntos, en la misma sesión):
--   sqlcmd -S "(localdb)\MSSQLLocalDB" -f 65001 -b -i sql/01-crear-base.sql -i sql/02-esquema.sql -i sql/03-datos.sql
-- CAMBIA AQUÍ: el nombre de la base; si lo cambias, también en ConnectionStrings:Banco de appsettings.json.

IF DB_ID(N'CuentasDapperAdo') IS NULL
    CREATE DATABASE CuentasDapperAdo;
GO

USE CuentasDapperAdo;
GO
