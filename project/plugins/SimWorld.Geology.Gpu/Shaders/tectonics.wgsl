// Tectonic plate simulation compute shader (RFC-013 §4.2.1)
// Simulates plate movement, collision detection, and uplift

struct Params {
    grid_width: u32,
    grid_height: u32,
    delta_time: f32,
    subduction_rate: f32,
    collision_uplift_rate: f32,
    seed: u32,
    _padding: vec2<u32>,
}

@group(0) @binding(0) var<uniform> params: Params;
@group(0) @binding(1) var<storage, read> plate_map: array<u32>;
@group(0) @binding(2) var<storage, read> plate_velocities: array<vec2<f32>>;
@group(0) @binding(3) var<storage, read_write> heightfield: array<f32>;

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

fn get_plate(x: i32, y: i32) -> u32 {
    if (x < 0 || y < 0 || u32(x) >= params.grid_width || u32(y) >= params.grid_height) {
        return 0xFFFFFFFFu; // Invalid plate
    }
    return plate_map[get_idx(u32(x), u32(y))];
}

fn get_plate_velocity(plate_id: u32) -> vec2<f32> {
    if (plate_id >= 16u) {
        return vec2<f32>(0.0, 0.0);
    }
    return plate_velocities[plate_id];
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

    var h = heightfield[idx];
    let my_plate = plate_map[idx];
    let my_velocity = get_plate_velocity(my_plate);

    // Check neighbors for plate boundaries
    let plate_left = get_plate(ix - 1, iy);
    let plate_right = get_plate(ix + 1, iy);
    let plate_up = get_plate(ix, iy - 1);
    let plate_down = get_plate(ix, iy + 1);

    var is_boundary = false;
    var boundary_plates: array<u32, 4>;
    var boundary_count: u32 = 0u;

    if (plate_left != my_plate && plate_left != 0xFFFFFFFFu) {
        boundary_plates[boundary_count] = plate_left;
        boundary_count = boundary_count + 1u;
        is_boundary = true;
    }
    if (plate_right != my_plate && plate_right != 0xFFFFFFFFu) {
        boundary_plates[boundary_count] = plate_right;
        boundary_count = boundary_count + 1u;
        is_boundary = true;
    }
    if (plate_up != my_plate && plate_up != 0xFFFFFFFFu) {
        boundary_plates[boundary_count] = plate_up;
        boundary_count = boundary_count + 1u;
        is_boundary = true;
    }
    if (plate_down != my_plate && plate_down != 0xFFFFFFFFu) {
        boundary_plates[boundary_count] = plate_down;
        boundary_count = boundary_count + 1u;
        is_boundary = true;
    }

    if (is_boundary && boundary_count > 0u) {
        // Process plate boundary interactions
        for (var i: u32 = 0u; i < boundary_count; i = i + 1u) {
            let other_plate = boundary_plates[i];
            let other_velocity = get_plate_velocity(other_plate);

            // Calculate relative velocity
            let rel_velocity = my_velocity - other_velocity;
            let rel_speed = length(rel_velocity);

            // Determine boundary type based on relative motion
            // Convergent: plates moving toward each other
            // Divergent: plates moving apart
            // Transform: plates sliding past each other

            // Simplified: check if plates are converging
            let boundary_normal = normalize(vec2<f32>(
                f32(ix) - f32(params.grid_width) / 2.0,
                f32(iy) - f32(params.grid_height) / 2.0
            ));

            let convergence = -dot(rel_velocity, boundary_normal);

            if (convergence > 0.0) {
                // Convergent boundary - uplift (mountain building)
                let uplift = convergence * params.collision_uplift_rate * params.delta_time;
                h = h + uplift;

                // Add some noise for natural variation
                let noise = (random(params.seed, x, y) - 0.5) * 0.2;
                h = h + uplift * noise;
            } else if (convergence < -0.1) {
                // Divergent boundary - rift valley / subduction
                let subsidence = abs(convergence) * params.subduction_rate * params.delta_time;
                h = h - subsidence * 0.5;
            }
        }
    } else {
        // Interior plate - minor adjustments based on plate motion
        let interior_adjustment = length(my_velocity) * 0.001 * params.delta_time;
        let noise = (random(params.seed + 1u, x, y) - 0.5) * 0.1;
        h = h + interior_adjustment * noise;
    }

    // Clamp height to reasonable bounds
    h = clamp(h, -10000.0, 10000.0);

    heightfield[idx] = h;
}
