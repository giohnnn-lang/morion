namespace Morion.Player
{
    // Remembers jump presses and recent ground contact so a jump pressed a moment late (after walking off an
    // edge, or while the ground check flickers on a slope) or a moment early (just before landing) still goes.
    // Plain struct with no Unity calls so tests can drive it frame by frame at any frame rate.
    public struct JumpGate
    {
        public float SinceGround;   // seconds since she last touched the ground (0 while grounded)
        public float BufferLeft;    // seconds a press is still remembered (<= 0 = none)
        public bool Rising;         // a jump started and is still going up

        public void Reset() { SinceGround = 0f; BufferLeft = -1f; Rising = false; }

        public void Press(float bufferSeconds) { BufferLeft = bufferSeconds > 0f ? bufferSeconds : 1e-4f; }

        // Call once a frame before trying to jump. grounded = the ground check this frame; vy = vertical speed.
        public void Tick(float dt, bool grounded, float vy)
        {
            SinceGround = grounded ? 0f : SinceGround + dt;
            if (Rising && vy <= 0f) Rising = false;
        }

        // True (and consumes the press) when a remembered press may jump now.
        public bool TryConsume(float coyoteSeconds, float vy)
        {
            bool ok = BufferLeft > 0f && !Rising && vy <= 0.5f && SinceGround <= coyoteSeconds + 1e-5f;
            if (ok) { BufferLeft = -1f; Rising = true; SinceGround = coyoteSeconds + 1f; }
            return ok;
        }

        // Count the remembered press down; call after TryConsume so a fresh press gets its whole window.
        public void Age(float dt) { if (BufferLeft > 0f) BufferLeft -= dt; }
    }
}
