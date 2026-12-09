using System.Windows.Input;

namespace PTICA.Core;

// Класс InputState: текущее состояние клавиатуры и мыши.
public sealed class InputState
{
    private readonly HashSet<Key> _keys = new();
    private readonly HashSet<Key> _justPressed = new();

    public float MouseX, MouseY;
    public bool MouseLeft, MouseLeftPressed;
    public bool MouseRight, MouseRightPressed;
    public bool MouseMiddle, MouseMiddlePressed;

    public bool IsDown(Key k) => _keys.Contains(k);
    public bool WasPressed(Key k) => _justPressed.Contains(k);

    public void KeyDown(Key k) { if (_keys.Add(k)) _justPressed.Add(k); }
    public void KeyUp(Key k) => _keys.Remove(k);

    public void MouseDown(bool left)
    {
        if (left) { MouseLeft = true; MouseLeftPressed = true; }
        else { MouseRight = true; MouseRightPressed = true; }
    }

    public void MouseUp(bool left)
    {
        if (left) MouseLeft = false; else MouseRight = false;
    }

    public void MiddleMouseDown()
    {
        MouseMiddle = true;
        MouseMiddlePressed = true;
    }

    public void MiddleMouseUp() => MouseMiddle = false;

    public void MouseMove(float x, float y) { MouseX = x; MouseY = y; }

    public void EndFrame()
    {
        _justPressed.Clear();
        MouseLeftPressed = false;
        MouseRightPressed = false;
        MouseMiddlePressed = false;
    }

    public void Reset()
    {
        _keys.Clear();
        _justPressed.Clear();
        MouseLeft = MouseLeftPressed = false;
        MouseRight = MouseRightPressed = false;
        MouseMiddle = MouseMiddlePressed = false;
    }
}
