-- =============================================================================
-- SafeGo Database Schema
-- Apply this in the Supabase SQL Editor.
-- =============================================================================

-- Phase 1
create table if not exists journeys (
  id            text primary key,              -- "J-101"
  user_id       text not null,
  start_place   text not null,
  destination   text not null,
  route         jsonb not null,                -- ["Home","B","D","Uni"]
  eta_minutes   integer not null check (eta_minutes >= 0),
  status        text not null default 'ACTIVE' -- ACTIVE | SOS | COMPLETED | CANCELLED
                check (status in ('ACTIVE','SOS','COMPLETED','CANCELLED')),
  is_synthetic  boolean not null default false, -- true for generated analysis data
  created_at    timestamptz not null default now()
);
create index if not exists idx_journeys_user_created on journeys (user_id, created_at desc);

-- Phase 2
create table if not exists journey_events (
  id           bigint generated always as identity primary key,
  journey_id   text not null references journeys(id) on delete cascade,
  event_type   text not null
               check (event_type in ('STARTED','LOCATION_UPDATE','IM_SAFE','SAFETY_CHECK',
                                     'DEVIATION','SOS','ARRIVED')),
  priority     smallint not null check (priority between 1 and 3),
  place        text,
  note         text,
  is_synthetic boolean not null default false,
  created_at   timestamptz not null default now()
);
create index if not exists idx_events_journey_time on journey_events (journey_id, created_at);
create index if not exists idx_events_type_time on journey_events (event_type, created_at);

-- Optional (Phase 6/7)
create table if not exists trusted_contacts (
  id        bigint generated always as identity primary key,
  user_id   text not null,
  name      text not null,
  phone     text not null
);

-- Row Level Security
alter table journeys enable row level security;
alter table journey_events enable row level security;
alter table trusted_contacts enable row level security;

-- -----------------------------------------------------------------------------
-- Real-map journeys (OpenStreetMap geometry, chosen by our Dijkstra)
-- Safe to run on an existing database: every statement is idempotent.
-- -----------------------------------------------------------------------------
alter table journeys add column if not exists distance_meters integer;
alter table journeys add column if not exists start_lat      double precision;
alter table journeys add column if not exists start_lng      double precision;
alter table journeys add column if not exists dest_lat       double precision;
alter table journeys add column if not exists dest_lng       double precision;
alter table journeys add column if not exists route_geometry jsonb; -- [[lat,lng], ...]

-- GPS coordinates attached to a LOCATION_UPDATE event
alter table journey_events add column if not exists latitude  double precision;
alter table journey_events add column if not exists longitude double precision;

