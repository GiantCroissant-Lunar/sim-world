// Climate simulation compute shader (RFC-013 §4.2.3)
// Simulates temperature, moisture, and pressure with deterministic behavior

struct Params {
    grid_width: u32,
    grid_height: u32,
    solar_constant: f32,
    axial_tilt: f32,
    orbital_position: f32,
    simulation_steps: u32,
    seed: u32,
    _padding: u32,
}

@group(0) @binding(0) var<uniform> params: Params;
@group(0) @binding(1) var<storage, read> heightfield: array<f32>;
@group(0) @binding(2) var<storage, read_write> temperature: array<f32>;
@group(0) @binding(3) var<storage, read_write> moisture: array<f32>;
@group(0) @binding(4) var<storage, read_write> pressure: array<f32>;

const PI: f32 = 3.14159265359;
const LAPSE_RATE: f32 = 6.5; // Temperature decrease per 1000m altitude (°C)
const SEA_LEVEL_PRESSURE: f32 = 1013.25; // hPa

// Deterministic hash for reproducibility
fn hash(x: u32) -> u32 {
    var h = x;
    h = h ^ (h >> 16u);
    h = h * 0x85ebca6bu;
    h = h ^ (h >> 13u);
    h = h * 0xc2b2ae35u;
    h = h ^ (h >> 16u);
    return h;
}

fn random(seed: u32, x: u32, y: u32) -> f32 {
    let h = hash(seed ^ hash(x) ^ hash(y << 16u));
    return f32(h) / f32(0xFFFFFFFFu);
}

fn get_idx(x: u32, y: u32) -> u32 {
    return y * params.grid_width + x;
}

fn get_height(x: i32, y: i32) -> f32 {
    if (x < 0 || y < 0 || u32(x) >= params.grid_width || u32(y) >= params.grid_height) {
        return 0.0;
    }
    return heightfield[get_idx(u32(x), u32(y))];
}

fn get_temp(x: i32, y: i32) -> f32 {
    if (x < 0 || y < 0 || u32(x) >= params.grid_width || u32(y) >= params.grid_height) {
        return 15.0; // Default temperature
    }
    return temperature[get_idx(u32(x), u32(y))];
}

fn get_moisture_val(x: i32, y: i32) -> f32 {
    if (x < 0 || y < 0 || u32(x) >= params.grid_width || u32(y) >= params.grid_height) {
        return 0.5;
    }
    return moisture[get_idx(u32(x), u32(y))];
}

// Calculate latitude from grid position (-90 to 90 degrees)
fn get_latitude(y: u32) -> f32 {
    let normalized_y = f32(y) / f32(params.grid_height);
    return (normalized_y - 0.5) * 180.0;
}

// Calculate solar intensity based on latitude and season
fn calculate_solar_intensity(latitude: f32) -> f32 {
    // Convert to radians
    let lat_rad = latitude * PI / 180.0;
    let tilt_rad = params.axial_tilt * PI / 180.0;

    // Calculate solar declination based on orbital position (0-1 = full year)
    let declination = tilt_rad * sin(params.orbital_position * 2.0 * PI);

    // Calculate solar angle
    let solar_angle = sin(lat_rad) * sin(declination) + cos(lat_rad) * cos(declination);

    // Clamp and scale
    return max(0.0, solar_angle) * params.solar_constant;
}

@compute @workgroup_size(16, 16, 1)
fn main(@builtin(global_invocation_id) global_id: vec3<u32>) {
    let x = global_id.x;
    let y = global_id.y;

    if (x >= params.grid_width || y >= params.grid_height) {
        return;
    }

    let idx = get_idx(x, y);
    let ix = i32(x);
    let iy = i32(y);

    let h = heightfield[idx];
    let latitude = get_latitude(y);

    // === TEMPERATURE CALCULATION ===

    // Base temperature from solar radiation
    let solar_intensity = calculate_solar_intensity(latitude);
    var base_temp = -20.0 + solar_intensity * 50.0; // Range roughly -20°C to +30°C

    // Altitude adjustment (lapse rate)
    let altitude_km = max(0.0, h) / 1000.0;
    let altitude_adjustment = -LAPSE_RATE * altitude_km;
    var temp = base_temp + altitude_adjustment;

    // Diffusion with neighbors (heat transfer)
    let temp_left = get_temp(ix - 1, iy);
    let temp_right = get_temp(ix + 1, iy);
    let temp_up = get_temp(ix, iy - 1);
    let temp_down = get_temp(ix, iy + 1);
    let avg_neighbor_temp = (temp_left + temp_right + temp_up + temp_down) / 4.0;

    // Blend current with neighbors (thermal diffusion)
    temp = temp * 0.8 + avg_neighbor_temp * 0.2;

    // Add small noise for natural variation
    let temp_noise = (random(params.seed, x, y) - 0.5) * 2.0;
    temp = temp + temp_noise;

    // Clamp to reasonable range
    temp = clamp(temp, -50.0, 50.0);

    // === MOISTURE CALCULATION ===

    var moist: f32;

    // Ocean cells have high moisture
    if (h < 0.0) {
        moist = 0.9 + random(params.seed + 1u, x, y) * 0.1;
    } else {
        // Land moisture depends on:
        // 1. Distance from water (simplified)
        // 2. Temperature (warmer = more evaporation potential)
        // 3. Altitude (orographic effects)

        // Base moisture
        moist = 0.3;

        // Temperature effect
        let temp_factor = clamp((temp + 20.0) / 50.0, 0.0, 1.0);
        moist = moist + temp_factor * 0.2;

        // Altitude effect (rain shadow on leeward side)
        if (altitude_km > 1.0) {
            moist = moist - (altitude_km - 1.0) * 0.1;
        }

        // Diffusion with neighbors
        let moist_left = get_moisture_val(ix - 1, iy);
        let moist_right = get_moisture_val(ix + 1, iy);
        let moist_up = get_moisture_val(ix, iy - 1);
        let moist_down = get_moisture_val(ix, iy + 1);
        let avg_neighbor_moist = (moist_left + moist_right + moist_up + moist_down) / 4.0;

        moist = moist * 0.6 + avg_neighbor_moist * 0.4;
    }

    moist = clamp(moist, 0.0, 1.0);

    // === PRESSURE CALCULATION ===

    // Pressure based on altitude and temperature
    // Barometric formula (simplified)
    var press = SEA_LEVEL_PRESSURE * exp(-altitude_km / 8.5);

    // Temperature correction (warm air = lower pressure at surface)
    let temp_correction = (temp - 15.0) * 0.5;
    press = press - temp_correction;

    // Normalize to 0-1 range for storage
    press = clamp((press - 900.0) / 200.0, 0.0, 1.0);

    // Write results
    temperature[idx] = temp;
    moisture[idx] = moist;
    pressure[idx] = press;
}
