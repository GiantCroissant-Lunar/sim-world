namespace SimWorld.Window.Avalonia.ViewModels;

/// <summary>
/// Simple typed UI event used as the payload for the MessagePipe channel.
/// This can be evolved or replaced by generated types later.
/// </summary>
public sealed record UiEvent(long Tick, string Kind, string Message);
