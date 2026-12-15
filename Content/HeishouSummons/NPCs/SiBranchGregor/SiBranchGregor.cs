using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Terraria;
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

        private const float AirSpringStrength = 0.12f;
        private const float AirDamping = 0.82f;
        private const float AirMaxSpeed = 12f;

        public override void SetDefaults()
        {
            NPC.width = 24;
            NPC.height = 42;

            NPC.scale = 0.32f;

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

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = 4;
        }

        public override void AI()
        {
            FollowOwner();

            if (Math.Abs(NPC.velocity.X) > 0.1f)
                animationState = AnimationState.Walking;
            else
                animationState = AnimationState.Idle;
        }

        private int currentAnimationFrame;
        private int animationTimer;

        private const int FrameWidth = 128;
        private const int FrameHeight = 176;

        private const int IdleRow = 0;
        private const int WalkRow = 0;
        private const int HurtRow = 0;
        private const int AttackRow = 0;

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

            animationTimer++;

            if (animationTimer >= frameSpeed)
            {
                animationTimer = 0;
                currentAnimationFrame++;

                if (currentAnimationFrame >= frameCount)
                    currentAnimationFrame = 0;
            }

            // Explicitly select one 64x64 cell from the grid.
            NPC.frame = new Rectangle(
                currentAnimationFrame * FrameWidth,
                row * FrameHeight,
                FrameWidth,
                FrameHeight
            );
        }

        private void FollowOwner()
        {
            int ownerIndex = (int)NPC.ai[0];

            if (ownerIndex < 0 || ownerIndex >= Main.maxPlayers)
                return;

            Player owner = Main.player[ownerIndex];

            if (!owner.active || owner.dead)
                return;

            bool ownerIsAirborne = Math.Abs(owner.velocity.Y) > 0.1f;

            if (ownerIsAirborne)
            {
                FollowOwnerInAir(owner);
            }
            else
            {
                FollowOwnerOnGround(owner);
            }
        }

        private void FollowOwnerOnGround(Player owner)
        {
            NPC.noGravity = false;
            NPC.noTileCollide = false;

            NPC.rotation = 0f;

            float targetX = owner.Center.X - owner.direction * 65f;
            float distanceX = targetX - NPC.Center.X;

            if (Math.Abs(distanceX) > 35f)
            {
                NPC.direction = distanceX > 0 ? 1 : -1;

                NPC.velocity.X += NPC.direction * 0.2f;

                NPC.velocity.X = MathHelper.Clamp(
                    NPC.velocity.X,
                    -4f,
                    4f
                );
            }
            else
            {
                NPC.velocity.X *= 0.8f;

                if (Math.Abs(NPC.velocity.X) < 0.1f)
                    NPC.velocity.X = 0f;
            }

            // Prevent the sprite from facing away from the owner
            // while it is standing still.
            if (Math.Abs(distanceX) > 5f)
                NPC.direction = distanceX > 0 ? 1 : -1;
        }

        private void FollowOwnerInAir(Player owner)
        {
            NPC.noGravity = true;
            NPC.noTileCollide = true;

            // Anchor slightly behind and above the player.
            Vector2 anchor = owner.Center + new Vector2(
                -owner.direction * 28f,
                -8f
            );

            // Calculate displacement from summon to anchor.
            Vector2 displacement = anchor - NPC.Center;

            // Spring acceleration.
            NPC.velocity += displacement * AirSpringStrength;

            // Damping.
            NPC.velocity *= AirDamping;

            // Prevent excessive velocity.
            if (NPC.velocity.Length() > AirMaxSpeed)
            {
                NPC.velocity = Vector2.Normalize(NPC.velocity) * AirMaxSpeed;
            }

            // Face the direction of travel.
            if (Math.Abs(NPC.velocity.X) > 0.2f)
            {
                NPC.direction = NPC.velocity.X > 0 ? 1 : -1;
            }

            // Slightly rotate according to horizontal movement.
            NPC.rotation = MathHelper.Clamp(
                NPC.velocity.X * 0.035f,
                -0.45f,
                0.45f
            );
        }
    }
}
