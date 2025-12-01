-- PostgreSQL initialization script for sim-world
-- This runs automatically when the container first starts

-- Enable PostGIS extension for spatial/tile data
CREATE EXTENSION IF NOT EXISTS postgis;
CREATE EXTENSION IF NOT EXISTS postgis_raster;

-- Create tiles database for BruTile/map tile storage
CREATE DATABASE tiles;

-- Grant permissions
GRANT ALL PRIVILEGES ON DATABASE letta TO letta;
GRANT ALL PRIVILEGES ON DATABASE tiles TO letta;

-- Connect to tiles database and set up PostGIS
\c tiles

CREATE EXTENSION IF NOT EXISTS postgis;
CREATE EXTENSION IF NOT EXISTS postgis_raster;

-- Create tiles table for map tile caching
CREATE TABLE IF NOT EXISTS map_tiles (
    id SERIAL PRIMARY KEY,
    zoom_level INTEGER NOT NULL,
    tile_column INTEGER NOT NULL,
    tile_row INTEGER NOT NULL,
    tile_data BYTEA NOT NULL,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    UNIQUE (zoom_level, tile_column, tile_row)
);

-- Create index for fast tile lookups
CREATE INDEX IF NOT EXISTS idx_tiles_zoom_col_row
    ON map_tiles (zoom_level, tile_column, tile_row);

-- Create metadata table for tile set information
CREATE TABLE IF NOT EXISTS tile_metadata (
    name TEXT PRIMARY KEY,
    value TEXT NOT NULL
);

-- Insert default metadata
INSERT INTO tile_metadata (name, value) VALUES
    ('name', 'sim-world-tiles'),
    ('type', 'baselayer'),
    ('version', '1.0.0'),
    ('description', 'Procedurally generated world tiles for sim-world'),
    ('format', 'png')
ON CONFLICT (name) DO NOTHING;

-- Grant permissions on tiles database
GRANT ALL PRIVILEGES ON ALL TABLES IN SCHEMA public TO letta;
GRANT ALL PRIVILEGES ON ALL SEQUENCES IN SCHEMA public TO letta;
