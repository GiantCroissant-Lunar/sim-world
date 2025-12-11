namespace SimWorld.WebGpu;

/// <summary>
/// Double-buffering for iterative GPU simulations (RFC-013 §7.1.1).
/// Allows ping-pong between two buffers during multi-iteration passes.
/// </summary>
public class DoubleBuffer
{
    private readonly int _bufferA;
    private readonly int _bufferB;
    private bool _aIsSource = true;

    /// <summary>
    /// Create a double buffer with two pre-allocated buffer IDs.
    /// </summary>
    public DoubleBuffer(int bufferA, int bufferB)
    {
        _bufferA = bufferA;
        _bufferB = bufferB;
    }

    /// <summary>Current source buffer ID.</summary>
    public int Source => _aIsSource ? _bufferA : _bufferB;

    /// <summary>Current target buffer ID.</summary>
    public int Target => _aIsSource ? _bufferB : _bufferA;

    /// <summary>Buffer A ID.</summary>
    public int BufferA => _bufferA;

    /// <summary>Buffer B ID.</summary>
    public int BufferB => _bufferB;

    /// <summary>Swap source and target for the next iteration.</summary>
    public void Swap() => _aIsSource = !_aIsSource;

    /// <summary>Reset to initial state (A is source).</summary>
    public void Reset() => _aIsSource = true;
}
