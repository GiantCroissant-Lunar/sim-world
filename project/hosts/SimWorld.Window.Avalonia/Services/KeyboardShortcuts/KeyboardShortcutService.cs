using System;
using System.Collections.Generic;
using System.Windows.Input;
using Avalonia.Input;
using CommunityToolkit.Mvvm.Input;

namespace SimWorld.Window.Avalonia.Services.KeyboardShortcuts;

/// <summary>
/// Manages keyboard shortcuts for the application.
/// RFC-014 Phase 3: Keyboard shortcuts.
/// </summary>
public sealed class KeyboardShortcutService
{
    private readonly Dictionary<KeyGesture, ShortcutAction> _shortcuts = new();

    /// <summary>
    /// Registers a keyboard shortcut.
    /// </summary>
    public void Register(KeyGesture gesture, string name, string description, Action action)
    {
        _shortcuts[gesture] = new ShortcutAction(name, description, action);
    }

    /// <summary>
    /// Registers a keyboard shortcut with a key and modifier.
    /// </summary>
    public void Register(Key key, KeyModifiers modifiers, string name, string description, Action action)
    {
        Register(new KeyGesture(key, modifiers), name, description, action);
    }

    /// <summary>
    /// Tries to handle a key event.
    /// </summary>
    /// <returns>True if the key was handled by a shortcut.</returns>
    public bool TryHandle(KeyEventArgs e)
    {
        var gesture = new KeyGesture(e.Key, e.KeyModifiers);

        if (_shortcuts.TryGetValue(gesture, out var shortcut))
        {
            shortcut.Action();
            e.Handled = true;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Gets all registered shortcuts for help display.
    /// </summary>
    public IEnumerable<ShortcutInfo> GetAllShortcuts()
    {
        foreach (var kvp in _shortcuts)
        {
            yield return new ShortcutInfo(
                kvp.Key.ToString(),
                kvp.Value.Name,
                kvp.Value.Description);
        }
    }

    private sealed record ShortcutAction(string Name, string Description, Action Action);
}

/// <summary>
/// Information about a registered shortcut for help display.
/// </summary>
public sealed record ShortcutInfo(string Gesture, string Name, string Description);
