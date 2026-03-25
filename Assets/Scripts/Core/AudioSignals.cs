using System;

public static class AudioSignals
{
    public static event Action OnUiClickRequested;
    public static event Action OnPlayerMoveRequested;
    public static event Action OnPlayerPushRequested;
    public static event Action<bool> OnMusicToggleChanged;
    public static event Action<bool> OnSfxToggleChanged;

    public static void EmitUiClickRequested()
    {
        OnUiClickRequested?.Invoke();
    }

    public static void EmitPlayerMoveRequested()
    {
        OnPlayerMoveRequested?.Invoke();
    }

    public static void EmitPlayerPushRequested()
    {
        OnPlayerPushRequested?.Invoke();
    }

    public static void EmitMusicToggleChanged(bool enabled)
    {
        OnMusicToggleChanged?.Invoke(enabled);
    }

    public static void EmitSfxToggleChanged(bool enabled)
    {
        OnSfxToggleChanged?.Invoke(enabled);
    }
}
