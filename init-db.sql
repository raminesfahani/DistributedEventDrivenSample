-- Initialize databases for each microservice
CREATE DATABASE orders;
CREATE DATABASE payments;
CREATE DATABASE inventory;
CREATE DATABASE notifications;

-- Connect to each database and create schemas if needed
\c orders;
CREATE SCHEMA IF NOT EXISTS public;

\c payments;
CREATE SCHEMA IF NOT EXISTS public;

\c inventory;
CREATE SCHEMA IF NOT EXISTS public;

\c notifications;
CREATE SCHEMA IF NOT EXISTS public;
