using Coralite.Core;
using Coralite.Core.Loaders;
using Coralite.Helpers;
using InnoVault.PRT;
using InnoVault.Vectors;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace Coralite.Content.Bosses.ShadowBalls
{
    /// <summary>
    /// ai0控制状态，0追踪大球，1追踪小球<br></br>
    /// ai1填入追踪的NPC索引
    /// </summary>
    [VaultLoaden(AssetDirectory.ShadowBalls)]
    public class ShadowProj : ModProjectile, IDrawPrimitive
    {
        public override string Texture => AssetDirectory.Blank;

        public ref float State => ref Projectile.ai[0];
        public ref float ChaseIndex => ref Projectile.ai[1];
        public ref float Timer => ref Projectile.ai[2];

        public ref float Recorder => ref Projectile.localAI[0];
        public ref float TrailWidth => ref Projectile.localAI[1];

        private int wanderCountdown;
        private float wanderTurn;
        private float wanderTargetTurn;
        private float wanderTargetSpeed;

        public StrokeStyle trailStyle;
        public static ATex ShadowProjGradient { get; private set; }

        //public override void SetStaticDefaults()
        //{
        //    //Projectile.QuickTrailSets(Helper.TrailingMode.OnlyPosition, 20);
        //}

        public override void SetDefaults()
        {
            Projectile.tileCollide = false;
            Projectile.width = Projectile.height = 16;
            Projectile.hostile = true;
        }

        public override void AI()
        {
            if (Helper.NotServer && trailStyle == null)
            {
                trailStyle ??= new StrokeStyle
                {
                    Parameterization = StrokeParameterization.PointIndex,
                    WidthFunction = ShadowTrailWidth,
                    ColorFunction = ShadowTrailColor,
                };

                Projectile.InitOldPosCache(28);
            }

            switch (State)
            {
                default://状态1：追踪大球，
                case 0:
                    ChaseBigBall();
                    break;
                case 1://状态2：追踪小球，追到后让小球扩展
                    ChaseSmallBall();
                    break;
            }

            if (Helper.NotServer)
            {
                Projectile.UpdateOldPosCache();
                if (Timer % 12 == 0)
                {
                    PRTLoader.NewParticle(Projectile.oldPos[^6] + Main.rand.NextVector2Circular(8, 8), Helper.NextVec2Dir(0.2f, 0.5f), Main.rand.NextFromList(PRTLoader.GetParticleID<SmallBlackBall>(), PRTLoader.GetParticleID<MiddleBlackBall>()), Color.White * Main.rand.NextFloat(0.3f, 0.8f), 1);
                }
            }
        }

        public void ChaseBigBall()
        {
            if (!ChaseIndex.GetNPCOwner<ShadowBall>(out NPC ball, Projectile.Kill))
                return;

            if (Timer <= 15)
            {
                TrailWidth = Helper.X2Ease(Timer / 15f) * 30;
            }

            if (Timer < 60)//弹幕随心飞，妈妈永相随
            {
                const float minSpeed = 3f;
                const float maxSpeed = 10f;
                const float maxTurn = 0.14f;

                // 间隔一段时间重新选择目标转速和速度。
                if (wanderCountdown <= 0)
                {
                    wanderCountdown = Main.rand.Next(8, 17);
                    wanderTargetTurn = Main.rand.NextFloat(-maxTurn, maxTurn);
                    wanderTargetSpeed = Main.rand.NextFloat(minSpeed, maxSpeed);
                }

                wanderCountdown--;

                // 平滑改变转速和速度，让随机运动保持连续。
                wanderTurn = MathHelper.Lerp(wanderTurn, wanderTargetTurn, 0.12f);
                float speed = MathHelper.Lerp(Projectile.velocity.Length(), wanderTargetSpeed, 0.08f);
                speed = MathHelper.Clamp(speed, minSpeed, maxSpeed);

                Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
                direction = direction.RotatedBy(wanderTurn);
                Projectile.velocity = direction * speed;

                Timer++;
            }
            else if (Timer == 60)//一直一直追
            {
                float distance = Vector2.DistanceSquared(Projectile.Center, ball.Center);
                Projectile.ChaseGradually(ball.Center, 20, 20, 21);

                if (distance < 21 * 21)//终于等到你~还好我没放弃~
                {
                    Projectile.velocity *= 0.2f;
                    Projectile.netUpdate = true;

                    Timer++;
                }
            }
            else if (Timer < 60 + 20)
            {
                Projectile.velocity *= 0.7f;

                TrailWidth = Helper.SqrtEase(1 - (Timer - 60) / 20f) * 40;
                Timer++;
            }
            else if (Timer >= 60 + 20)
            {
                Projectile.Kill();
            }
        }

        public void ChaseSmallBall()
        {
            if (!ChaseIndex.GetNPCOwner<SmallShadowBall>(out NPC smallBall, Projectile.Kill))
                return;

            if (Timer <= 20)
            {
                TrailWidth = Helper.X2Ease(Timer / 20f) * 30;
            }

            if (Timer < 60)//弹幕随心飞，妈妈永相随
            {
                const float minSpeed = 2f;
                const float maxSpeed = 6f;
                const float maxTurn = 0.14f;

                // 间隔一段时间重新选择目标转速和速度。
                if (wanderCountdown <= 0)
                {
                    wanderCountdown = Main.rand.Next(8, 17);
                    wanderTargetTurn = Main.rand.NextFloat(-maxTurn, maxTurn);
                    wanderTargetSpeed = Main.rand.NextFloat(minSpeed, maxSpeed);
                }

                wanderCountdown--;

                // 平滑改变转速和速度，让随机运动保持连续。
                wanderTurn = MathHelper.Lerp(wanderTurn, wanderTargetTurn, 0.12f);
                float speed = MathHelper.Lerp(Projectile.velocity.Length(), wanderTargetSpeed, 0.08f);
                speed = MathHelper.Clamp(speed, minSpeed, maxSpeed);

                Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
                direction = direction.RotatedBy(wanderTurn);
                Projectile.velocity = direction * speed;

                Timer++;
            }
            else if (Timer == 60)//一直一直追
            {
                float distance = Vector2.DistanceSquared(Projectile.Center, smallBall.Center);

                if (distance < 100 * 100)
                    Projectile.ChaseGradually(smallBall.Center, 30, 3, 4);
                else
                    Projectile.ChaseGradually(smallBall.Center, 20, 15, 16);

                if (distance < 21 * 21)//终于等到你~还好我没放弃~
                {
                    //Projectile.Center = smallBall.Center;
                    Projectile.velocity *= 0.2f;
                    Projectile.netUpdate = true;

                    if (!VaultUtils.isClient)
                        (smallBall.ModNPC as SmallShadowBall).AcceptShadow();

                    Timer++;
                }
            }
            else if (Timer < 60 + 20)
            {
                //Projectile.ChaseGradually(smallBall.Center, 5, 20, 21);

                Projectile.velocity *= 0.7f;

                TrailWidth = Helper.SqrtEase(1 - (Timer - 60) / 20f) * 40;
                Timer++;
            }
            else if (Timer >= 60 + 20)
            {
                Projectile.Kill();
            }
        }

        public override bool PreDraw(ref Color lightColor) => false;

        public void DrawPrimitives()
        {
            if (trailStyle == null)
                return;

            Effect effect = ShaderLoader.GetShader("StarsTrail");

            effect.Parameters["sampleTexture"].SetValue(CoraliteAssets.Trail.LightShot.Value);
            effect.Parameters["gradientTexture"].SetValue(ShadowProjGradient.Value);
            effect.Parameters["worldSize"].SetValue(new Vector2(Main.screenWidth, Main.screenHeight));
            effect.Parameters["uTime"].SetValue(Main.GlobalTimeWrappedHourly / 5);
            effect.Parameters["uExchange"].SetValue(0.3f);

            VectorRenderer.DrawStroke(Projectile.oldPos, trailStyle, new VectorDrawOptions(VectorSpace.World, effect)
            {
                Blend = BlendState.AlphaBlend,
                MatrixParameter = "transformMatrix",
            });
        }

        private float ShadowTrailWidth(float t) => TrailWidth * 2f; //全宽
        private Color ShadowTrailColor(float t, float side) => Color.White;
    }
}
