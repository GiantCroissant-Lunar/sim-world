// Hydraulic erosion compute shader (RFC-013 §6.2)
// Simulates water-based erosion with deterministic behavior for replay

struct Params {
    grid_width: u32,
    grid_height: u32,
    rain_rate: f32,
    evaporation: f32,
    sediment_capacity: f32,
    erosion_speed: f32,
    deposit_speed: f32,
    seed: u32,
}

@group(0) @binding(0) var<uniform> params: Params;
@group(0) @binding(1) var<storage, read_write> heightfield: array<f32>;
@group(0) @binding(2) var<storage, read_write> water: array<f32>;
@group(0) @binding(3) var<storage, read_write> sediment: array<f32>;

// Deterministic hash for reproducibility (RFC-013 §6.3)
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

fn get_water_level(x: i32, y: i32) -> f32 {
    if (x < 0 || y < 0 || u32(x) >= params.grid_width || u32(y) >= params.grid_height) {
        return 0.0;
    }
    return water[get_idx(u32(x), u32(y))];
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

    // Current state
    var h = heightfield[idx];
    var w = water[idx];
    var s = sediment[idx];

    // Add rainfall (deterministic based on seed and position)
    let rain = random(params.seed, x, y) * params.rain_rate;
    w = w + rain;

    // Calculate gradient using neighbors
    let h_left = get_height(ix - 1, iy);
    let h_right = get_height(ix + 1, iy);
    let h_up = get_height(ix, iy - 1);
    let h_down = get_height(ix, iy + 1);

    let total_h = h + w;
    let total_left = h_left + get_water_level(ix - 1, iy);
    let total_right = h_right + get_water_level(ix + 1, iy);
    let total_up = h_up + get_water_level(ix, iy - 1);
    let total_down = h_down + get_water_level(ix, iy + 1);

    // Calculate flow direction (steepest descent)
    var min_neighbor = total_h;
    var flow_x: f32 = 0.0;
    var flow_y: f32 = 0.0;

    if (total_left < min_neighbor) {
        min_neighbor = total_left;
        flow_x = -1.0;
        flow_y = 0.0;
    }
    if (total_right < min_neighbor) {
        min_neighbor = total_right;
        flow_x = 1.0;
        flow_y = 0.0;
    }
    if (total_up < min_neighbor) {
        min_neighbor = total_up;
        flow_x = 0.0;
        flow_y = -1.0;
    }
    if (total_down < min_neighbor) {
        min_neighbor = total_down;
        flow_x = 0.0;
        flow_y = 1.0;
    }

    // Calculate slope
    let slope = total_h - min_neighbor;

    // Erosion and deposition
    if (slope > 0.0 && w > 0.001) {
        // Calculate sediment capacity based on slope and water
        let capacity = max(slope, 0.01) * w * params.sediment_capacity;

        if (s < capacity) {
            // Erode
            let erode_amount = min(params.erosion_speed * (capacity - s), h * 0.1);
            h = h - erode_amount;
            s = s + erode_amount;
        } else {
            // Deposit
            let deposit_amount = min(params.deposit_speed * (s - capacity), s);
            h = h + deposit_amount;
            s = s - deposit_amount;
        }

        // Transport water (simplified - actual implementation would need double buffering)
        let water_flow = min(w * 0.25, slope * 0.5);
        w = w - water_flow;
    }

    // Evaporation
    w = max(0.0, w - params.evaporation);

    // Deposit remaining sediment if water evaporated
    if (w < 0.001 && s > 0.0) {
        h = h + s * 0.5;
        s = s * 0.5;
    }

    // Write back
    heightfield[idx] = h;
    water[idx] = w;
    sediment[idx] = s;
}
