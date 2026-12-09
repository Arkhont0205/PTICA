using System.Windows.Input;
using PTICA.Core;

namespace PTICA.Gameplay;

// Класс Player: персонаж и его перемещение.
public sealed class Player
{
    public const float SpriteWidth = 1.5f;
    public const float SpriteHeight = 2f;

    public float X, Z;
    public float Speed = 5f;
    public bool FacingLeft { get; private set; }

    private readonly Animation _idleAnim;
    private readonly Animation _walkAnim;
    public SpriteAnimator Animator { get; }

    public Player(Animation idle, Animation walk)
    {
        _idleAnim = idle;
        _walkAnim = walk;
        Animator = new SpriteAnimator(idle);
    }

    public void Update(float dt, InputState input, float worldHalf, Func<float, float, (float, float)> resolve)
    {
        float dx = 0, dz = 0;
        if (input.IsDown(Key.A)) dx -= 1;
        if (input.IsDown(Key.D)) dx += 1;
        if (input.IsDown(Key.W)) dz -= 1;
        if (input.IsDown(Key.S)) dz += 1;

        if (dx != 0)
            FacingLeft = dx < 0;

        bool moving = dx != 0 || dz != 0;
        if (moving)
        {
            float len = MathF.Sqrt(dx * dx + dz * dz);
            float nx = X + dx / len * Speed * dt;
            float nz = Z + dz / len * Speed * dt;

            (nx, nz) = resolve(nx, nz);

            X = Math.Clamp(nx, -worldHalf, worldHalf);
            Z = Math.Clamp(nz, -worldHalf, worldHalf);
            Animator.Play(_walkAnim);
        }
        else
        {
            Animator.Play(_idleAnim);
        }

        Animator.Update(dt);
    }
}
