using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ChinaManWuxiaNovel.Content.HeishouSummons.NPCs.SiBranchGregor
{
    public class SiBranchGregor : ModNPC
    {
        private enum AnimationState
        {
            Idle,
            Walking,
            Attack,
            Hurt
        }

        private AnimationState animationState = AnimationState.Idle;
        private AnimationState lastAnimationState = AnimationState.Idle;

        // ---------------------------------------------------------------
        // SPRITE / HITBOX TUNING
        // ---------------------------------------------------------------
        private const int FrameWidth = 128;
        private const int FrameHeight = 176;
        private const float DrawScale = 0.32f;
        private const int FootPadding = 26;          // transparent px under the feet in each cell
        private const bool SpriteFacesRight = true;  // false if your art faces LEFT

        private const int HitboxWidth = 18;
        private const int HitboxHeight = 40;

        // ---------------------------------------------------------------
        // FOLLOW BOUNDARIES (all in world pixels, 16px = 1 tile)
        // ---------------------------------------------------------------
        // Farther than this from the owner -> forced to FLY to the owner.
        private const float LeashRadius = 360f;
        // Flight ends once this close to the owner -> allowed to walk again.
        private const float ArriveRadius = 48f;
        // While walking, it never strays further than this (horizontally) from the owner.
        // Keep it comfortably smaller than LeashRadius.
        private const float WanderRadius = 220f;

        private const float WalkSpeed = 1.2f;
        private const float FlyMaxSpeed = 22f;
        private const float FlyMinSpeed = 3f;

        // ---------------------------------------------------------------
        // SPEECH BUBBLE
        // ---------------------------------------------------------------
        private const float SpeechRange = 120f;      // must be this close to the owner to talk
        private const int SpeechDuration = 240;      // ticks the bubble stays up
        private const int SpeechCooldownMin = 600;   // ticks between lines (while standing still)
        private const int SpeechCooldownMax = 1500;

        private static readonly string[] SpeechLines =
        {
            "My Lord...",
            "...",
            "Your servant stands ready.",
            "Shall we press on, my Lord?",
            "The wind smells of blood tonight...",
            "Command me, my Lord.",
            "Hmm... all is quiet."
        };

        private string speechText = "";
        private int speechTimer;
        private int speechCooldown = 420;

        // ---------------------------------------------------------------
        // STATE (synced through NPC.ai so multiplayer clients agree)
        //   ai[0] = owner player index
        //   ai[1] = 0 walking/wandering, 1 flying to owner
        //   ai[2] = wander timer
        //   ai[3] = wander direction (-1, 0, 1)
        // ---------------------------------------------------------------
        private bool IsFlying => NPC.ai[1] == 1f;

        private float flyTime;

        // Animation
        private int currentAnimationFrame;
        private int animationTimer;

        private const int IdleRow = 0;
        private const int WalkRow = 0;
        private const int HurtRow = 0;
        private const int AttackRow = 0;

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = 1;
        }

        public override void SetDefaults()
        {
            NPC.width = HitboxWidth;
            NPC.height = HitboxHeight;
            NPC.scale = 1f;

            NPC.damage = 20;
            NPC.defense = 10;
            NPC.lifeMax = 500;

            NPC.npcSlots = 1;

            NPC.friendly = true;
            NPC.townNPC = false;

            NPC.noGravity = false;
            NPC.noTileCollide = false;

            NPC.knockBackResist = 0f;
        }

        public override void AI()
        {
            FollowOwner();

            NPC.spriteDirection = NPC.direction;

            if (IsFlying || Math.Abs(NPC.velocity.X) > 0.1f)
                animationState = AnimationState.Walking;
            else
                animationState = AnimationState.Idle;
        }

        // -----------------------------------------------------------------
        // DRAWING
        // -----------------------------------------------------------------
        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Texture2D texture = TextureAssets.Npc[Type].Value;

            float hitboxHalfHeightInSprite = HitboxHeight / DrawScale / 2f;
            Vector2 origin = new Vector2(
                FrameWidth / 2f,
                FrameHeight - FootPadding - hitboxHalfHeightInSprite
            );

            bool facingRight = NPC.spriteDirection == 1;
            SpriteEffects effects = (facingRight == SpriteFacesRight)
                ? SpriteEffects.None
                : SpriteEffects.FlipHorizontally;

            Vector2 drawPos = NPC.Center - screenPos + new Vector2(0f, NPC.gfxOffY);

            spriteBatch.Draw(
                texture,
                drawPos,
                NPC.frame,
                drawColor,
                NPC.rotation,
                origin,
                DrawScale,
                effects,
                0f
            );

            return false;
        }

        public override void PostDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            DrawSpeechBubble(spriteBatch, screenPos);
        }

        private void DrawSpeechBubble(SpriteBatch spriteBatch, Vector2 screenPos)
        {
            if (speechTimer <= 0 || string.IsNullOrEmpty(speechText))
                return;

            // Fade in / out.
            float fade = Math.Min(1f, Math.Min(speechTimer, SpeechDuration - speechTimer) / 20f);
            fade = MathHelper.Clamp(fade, 0f, 1f);
            if (fade <= 0f)
                return;

            var font = FontAssets.MouseText.Value;
            const float textScale = 0.4f;
            const int pad = 2;

            Vector2 textSize = font.MeasureString(speechText) * textScale;

            int boxW = (int)textSize.X + pad * 2;
            int boxH = (int)textSize.Y + pad * 2;

            Vector2 top = NPC.Top - screenPos;
            int boxX = (int)(top.X - boxW / 2f);
            int boxY = (int)(top.Y - boxH - 14f);

            Texture2D px = TextureAssets.MagicPixel.Value;
            Rectangle src = new Rectangle(0, 0, 1, 1);

            Color border = new Color(40, 30, 50) * fade;
            Color fill = new Color(235, 230, 240) * (fade * 0.92f);

            // Box + border.
            spriteBatch.Draw(px, new Rectangle(boxX - 2, boxY - 2, boxW + 4, boxH + 4), src, border);
            spriteBatch.Draw(px, new Rectangle(boxX, boxY, boxW, boxH), src, fill);

            // Little tail pointing at the summon.
            int tailX = (int)(top.X - 3f);
            spriteBatch.Draw(px, new Rectangle(tailX - 2, boxY + boxH, 10, 6), src, border);
            spriteBatch.Draw(px, new Rectangle(tailX, boxY + boxH, 6, 4), src, fill);

            Utils.DrawBorderString(
                spriteBatch,
                speechText,
                new Vector2(boxX + pad, boxY + pad),
                new Color(30, 20, 40) * fade,
                textScale
            );
        }

        public override void FindFrame(int frameHeight)
        {
            int row;
            int frameCount;
            int frameSpeed;

            switch (animationState)
            {
                case AnimationState.Idle:
                    row = IdleRow;
                    frameCount = 16;
                    frameSpeed = 12;
                    break;

                case AnimationState.Walking:
                    row = WalkRow;
                    frameCount = 1;
                    frameSpeed = 1;
                    break;

                case AnimationState.Hurt:
                    row = HurtRow;
                    frameCount = 1;
                    frameSpeed = 1;
                    break;

                case AnimationState.Attack:
                    row = AttackRow;
                    frameCount = 10;
                    frameSpeed = 4;
                    break;

                default:
                    row = IdleRow;
                    frameCount = 16;
                    frameSpeed = 12;
                    break;
            }

            if (animationState != lastAnimationState)
            {
                lastAnimationState = animationState;
                currentAnimationFrame = 0;
                animationTimer = 0;
            }

            animationTimer++;

            if (animationTimer >= frameSpeed)
            {
                animationTimer = 0;
                currentAnimationFrame++;
            }

            if (currentAnimationFrame >= frameCount)
                currentAnimationFrame = 0;

            NPC.frame = new Rectangle(
                currentAnimationFrame * FrameWidth,
                row * FrameHeight,
                FrameWidth,
                FrameHeight
            );
        }

        // -----------------------------------------------------------------
        // FOLLOW LOGIC
        // -----------------------------------------------------------------
        private void FollowOwner()
        {
            int ownerIndex = (int)NPC.ai[0];

            if (ownerIndex < 0 || ownerIndex >= Main.maxPlayers)
                return;

            Player owner = Main.player[ownerIndex];

            if (!owner.active || owner.dead)
                return;

            float distance = Vector2.Distance(NPC.Center, owner.Center);

            // Mode switching (server / singleplayer decides, clients receive ai[]).
            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                if (!IsFlying && distance > LeashRadius)
                {
                    // Owner walked out of range: forced to fly back.
                    NPC.ai[1] = 1f;
                    NPC.netUpdate = true;
                }
                else if (IsFlying
                         && distance < ArriveRadius
                         && !Collision.SolidCollision(NPC.position, NPC.width, NPC.height))
                {
                    // Reached the owner (and isn't inside a block): back to walking.
                    NPC.ai[1] = 0f;
                    NPC.ai[2] = 60f;   // stand for a moment before wandering
                    NPC.ai[3] = 0f;
                    NPC.netUpdate = true;
                }
            }

            if (IsFlying)
            {
                FlyToOwner(owner);
                CancelSpeech();
            }
            else
            {
                WanderNearOwner(owner);
                UpdateSpeech(distance);
            }
        }

        /// <summary>
        /// Continuous flight toward the owner. No teleporting: speed scales with
        /// distance so it catches up fast, then eases in as it arrives.
        /// </summary>
        private void FlyToOwner(Player owner)
        {
            NPC.noGravity = true;
            NPC.noTileCollide = true;

            flyTime += 0.2f;

            // Aim slightly above and behind the owner.
            Vector2 target = owner.Center + new Vector2(-owner.direction * 24f, -10f);
            Vector2 toTarget = target - NPC.Center;
            float dist = toTarget.Length();

            float speed = MathHelper.Clamp(dist * 0.08f, FlyMinSpeed, FlyMaxSpeed);
            Vector2 desired = dist > 1f ? toTarget / dist * speed : Vector2.Zero;

            // Close in? Also match the owner's motion so it doesn't lag behind.
            if (dist < 120f)
                desired += owner.velocity * 0.6f;

            NPC.velocity = Vector2.Lerp(NPC.velocity, desired, 0.12f);

            // Small flapping bob.
            NPC.velocity.Y += (float)Math.Sin(flyTime) * 0.06f;

            // Face travel direction (or the owner when almost still).
            if (Math.Abs(NPC.velocity.X) > 0.5f)
                NPC.direction = NPC.velocity.X > 0f ? 1 : -1;
            else
                NPC.direction = owner.Center.X > NPC.Center.X ? 1 : -1;

            // Lean into the movement.
            float targetRotation = MathHelper.Clamp(NPC.velocity.X * 0.035f, -0.5f, 0.5f);
            NPC.rotation = NPC.rotation.AngleLerp(targetRotation, 0.15f);
        }

        /// <summary>
        /// Town-NPC style behaviour: idle or stroll back and forth, but never
        /// further than WanderRadius from the owner. It does NOT chase the owner;
        /// only leaving LeashRadius triggers flight again.
        /// </summary>
        private void WanderNearOwner(Player owner)
        {
            NPC.noGravity = false;
            NPC.noTileCollide = false;

            // Stand upright again after flying.
            NPC.rotation = NPC.rotation.AngleLerp(0f, 0.25f);
            if (Math.Abs(NPC.rotation) < 0.01f)
                NPC.rotation = 0f;

            // Platforms: stand on them normally, but drop through them
            // if the owner is clearly below us.
            NPC.directionY = owner.Bottom.Y > NPC.Bottom.Y + 40f ? 1 : -1;

            float dx = NPC.Center.X - owner.Center.X;
            bool grounded = NPC.velocity.Y == 0f;

            if (Main.netMode != NetmodeID.MultiplayerClient && grounded)
            {
                NPC.ai[2]--;

                if (Math.Abs(dx) > WanderRadius)
                {
                    // At the edge of the boundary: turn back toward the owner.
                    NPC.ai[3] = dx > 0f ? -1f : 1f;
                    if (NPC.ai[2] < 20f)
                        NPC.ai[2] = 20f;
                    NPC.netUpdate = true;
                }
                else if (NPC.collideX && NPC.ai[3] != 0f)
                {
                    // Bumped into a wall: turn around and pause briefly.
                    NPC.ai[3] = -NPC.ai[3];
                    NPC.ai[2] = Main.rand.Next(30, 70);
                    NPC.netUpdate = true;
                }
                else if (NPC.ai[2] <= 0f)
                {
                    if (Main.rand.NextBool(2))
                    {
                        NPC.ai[3] = 0f; // stand still
                        NPC.ai[2] = Main.rand.Next(90, 260);
                    }
                    else
                    {
                        NPC.ai[3] = Main.rand.NextBool() ? 1f : -1f;
                        NPC.ai[2] = Main.rand.Next(60, 150);
                    }
                    NPC.netUpdate = true;
                }
            }

            int dir = (int)NPC.ai[3];

            if (dir != 0)
            {
                NPC.direction = dir;
                NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, dir * WalkSpeed, 0.15f);
            }
            else
            {
                NPC.velocity.X *= 0.8f;
                if (Math.Abs(NPC.velocity.X) < 0.05f)
                    NPC.velocity.X = 0f;

                // Standing around: look toward the owner.
                if (Math.Abs(dx) > 16f)
                    NPC.direction = dx > 0f ? -1 : 1;
            }
        }

        // -----------------------------------------------------------------
        // SPEECH
        // -----------------------------------------------------------------
        private void CancelSpeech()
        {
            speechTimer = 0;
        }

        private void UpdateSpeech(float distanceToOwner)
        {
            if (Main.netMode == NetmodeID.Server)
                return;

            bool standingStill = NPC.velocity.Y == 0f
                && Math.Abs(NPC.velocity.X) < 0.1f
                && distanceToOwner < SpeechRange;

            // Walking away or owner left: drop the bubble.
            if (!standingStill)
            {
                speechTimer = 0;
                return;
            }

            if (speechTimer > 0)
            {
                speechTimer--;
                return;
            }

            speechCooldown--;

            if (speechCooldown <= 0)
            {
                speechText = Main.rand.Next(SpeechLines);
                speechTimer = SpeechDuration;
                speechCooldown = Main.rand.Next(SpeechCooldownMin, SpeechCooldownMax);
            }
        }
    }
}