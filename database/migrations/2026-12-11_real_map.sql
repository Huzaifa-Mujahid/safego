-- =============================================================================
-- SafeGo migration: real-map journeys
-- Run once against an existing database (already included in database/schema.sql).
--   psql "$CONNECTION_STRING" -f database/migrations/2026-12-11_real_map.sql
-- =============================================================================

alter table journeys add column if not exists distance_meters integer;
alter table journeys add column if not exists start_lat      double precision;
alter table journeys add column if not exists start_lng      double precision;
alter table journeys add column if not exists dest_lat       double precision;
alter table journeys add column if not exists dest_lng       double precision;
alter table journeys add column if not exists route_geometry jsonb;

alter table journey_events add column if not exists latitude  double precision;
alter table journey_events add column if not exists longitude double precision;
