namespace PTICA.Core;

// Класс Animation: хранит кадры и скорость анимации.
public sealed class Animation
{
    public int[] FrameTextureIds { get; }
    public float FrameDuration { get; }
    public bool Loop { get; }

    public Animation(int[] frames, float frameDuration, bool loop = true)
    {
        FrameTextureIds = frames;
        FrameDuration = frameDuration;
        Loop = loop;
    }
}
