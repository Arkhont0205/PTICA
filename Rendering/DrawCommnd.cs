namespace PTICA.Rendering;

public struct DrawCommand
{
    public const int CmdSprite = 0;
    public const int CmdRect = 1;

    public int Type;
    public int TexId;
    public float X, Y;
    public float Width, Height;
    public float UvScaleX, UvScaleY;
    public float R, G, B, A;
    public bool FlipX;
}
