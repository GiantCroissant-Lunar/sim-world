// Terrain anchoring compute shader (RFC-015 §6.2)
// Applies anchoring constraints to keep simulated terrain near keyframe targets
// Deterministic behavior for replay (seeded operations only)

struct Params {
    grid_width: u32,
    grid_height: u32,
    interpolation_fraction: f32,
    anchor_strength: f32,
    max_drift_meters: f32,
    lock_bathymetry: u32,
    sea_level_meters: f32,
    seed: u32,
}

@group(0) @binding(0) var<uniform> params: Params;
@group(0) @binding(1) var<storage, read_write> simulated: array<f32>;
@group(0) @binding(2) var<storage, read> previous_keyframe: array<f32>;
@group(0) @binding(3) var<storage, read> next_keyframe: array<f32>;

fn get_idx(x: u32, y: u32) -> u32 {
    return y * params.grid_width + x;
}

// Linear interpolation
fn lerp(a: f32, b: f32, t: f32) -> f32 {
    return a + (b - a) * t;
}

// Clamp value to range
fn clamp_val(val: f32, min_val: f32, max_val: f32) -> f32 {
    return max(min_val, min(max_val, val));
}

// Check if elevation is land (above sea level)
fn is_land(elevation: f32) -> bool {
    return elevation >= params.sea_level_meters;
}

@compute @workgroup_size(16, 16, 1)
fn main(@builtin(global_invocation_id) global_id: vec3<u32>) {
    let x = global_id.x;
    let y = global_id.y;

    // Bounds check
    if (x >= params.grid_width || y >= params.grid_height) {
        return;
    }

    let idx = get_idx(x, y);

    // Get current simulated height
    let h_current = simulated[idx];

    // Get keyframe heights
    let h_prev = previous_keyframe[idx];
    let h_next = next_keyframe[idx];

    // Compute target height by interpolating between keyframes (RFC-015 §6.2)
    // H_target = blend(H_KFi, H_KFi+1, u) where u = interpolation_fraction
    let h_target = lerp(h_prev, h_next, params.interpolation_fraction);

    // Skip anchoring if strength is zero (free tectonics mode)
    if (params.anchor_strength <= 0.0) {
        return;
    }

    // Compute difference and clamp to max drift (RFC-015 §6.2)
    // diff = clamp(h_target - h_current, -maxDrift, maxDrift)
    let raw_diff = h_target - h_current;
    let clamped_diff = clamp_val(raw_diff, -params.max_drift_meters, params.max_drift_meters);

    // Apply anchoring with strength factor
    // h_anchored = h_current + anchorStrength * diff
    var h_anchored = h_current + params.anchor_strength * clamped_diff;

    // Bathymetry locking: prevent land↔ocean sign changes from anchoring alone (RFC-015 §6.2)
    if (params.lock_bathymetry != 0u) {
        let was_land = is_land(h_current);
        let will_be_land = is_land(h_anchored);

        // If sign would change, clamp to sea level boundary
        if (was_land && !will_be_land) {
            // Was land, would become ocean - clamp at sea level
            h_anchored = params.sea_level_meters;
        } else if (!was_land && will_be_land) {
            // Was ocean, would become land - clamp just below sea level
            h_anchored = params.sea_level_meters - 0.001;
        }
    }

    // Write anchored height back
    simulated[idx] = h_anchored;
}
