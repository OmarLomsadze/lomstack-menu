#!/bin/sh
set -eu
psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname postgres <<SQL
CREATE ROLE menu LOGIN PASSWORD 'menu_local';
CREATE DATABASE menu OWNER menu;
CREATE DATABASE jobs_lock;
GRANT CONNECT ON DATABASE jobs_lock TO menu;
SQL
