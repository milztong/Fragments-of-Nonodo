using System;
using System.Collections.Generic;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    internal enum DuelSpritePoseId
    {
        GuardLow,
        Guard,
        GuardHigh,
        Windup,
        SlashHigh,
        SlashLow,
        SlashThrust,
        Pressure,
        HitHigh,
        HitLow,
        Recoil,
        Parry,
        CounterReady,
        Airborne,
        Grounded,
        AdvanceLead,
        AdvanceRear,
        LightRunIn,
        LightLowPlant,
        LightSpinBack,
        LightSweepHigh,
        LightCrossReady,
        LightSpinThrough,
        LightSweepWide,
        LightRunOut
    }

    internal readonly struct DuelStickSpritePose
    {
        public DuelStickSpritePose(
            Vector2 head,
            Vector2 neck,
            Vector2 hip,
            Vector2 weaponElbow,
            Vector2 weaponHand,
            Vector2 guardElbow,
            Vector2 guardHand,
            Vector2 frontKnee,
            Vector2 frontAnkle,
            Vector2 frontToe,
            Vector2 backKnee,
            Vector2 backAnkle,
            Vector2 backToe,
            float weaponAngle)
        {
            Head = head;
            Neck = neck;
            Hip = hip;
            WeaponElbow = weaponElbow;
            WeaponHand = weaponHand;
            GuardElbow = guardElbow;
            GuardHand = guardHand;
            FrontKnee = frontKnee;
            FrontAnkle = frontAnkle;
            FrontToe = frontToe;
            BackKnee = backKnee;
            BackAnkle = backAnkle;
            BackToe = backToe;
            WeaponAngle = weaponAngle;
        }

        public Vector2 Head { get; }
        public Vector2 Neck { get; }
        public Vector2 Hip { get; }
        public Vector2 WeaponElbow { get; }
        public Vector2 WeaponHand { get; }
        public Vector2 GuardElbow { get; }
        public Vector2 GuardHand { get; }
        public Vector2 FrontKnee { get; }
        public Vector2 FrontAnkle { get; }
        public Vector2 FrontToe { get; }
        public Vector2 BackKnee { get; }
        public Vector2 BackAnkle { get; }
        public Vector2 BackToe { get; }
        public float WeaponAngle { get; }
    }

    /// <summary>
    /// Development-only source for complete fallback sprites. Runtime animation never receives
    /// joints: each pose is rasterized once and exposed as one immutable full-body Sprite.
    /// Authored PNG sprite sheets replace this factory without changing the player contract.
    /// </summary>
    internal sealed class DuelStickSpriteFactory
    {
        private const int Width = 256;
        private const int Height = 320;
        private const float PixelsPerUnit = 82f;
        private const float BaselinePixels = 14f;
        private const float ClassicHeadRadius = 0.215f;
        private readonly Dictionary<string, DuelSpriteFrame> cache =
            new Dictionary<string, DuelSpriteFrame>();

        public DuelSpriteFrame CreateFrame(
            CharacterId characterId,
            Color accent,
            DuelSpritePoseId poseId)
        {
            string key = characterId + "." + poseId + "." + ColorUtility.ToHtmlStringRGBA(accent);
            if (cache.TryGetValue(key, out DuelSpriteFrame existing))
            {
                return existing;
            }

            DuelStickSpritePose pose = ResolvePose(poseId);
            Sprite sprite = Rasterize(characterId, accent, poseId, pose);
            var frame = new DuelSpriteFrame(
                sprite,
                Vector2.zero,
                pose.WeaponHand,
                pose.WeaponAngle,
                false,
                ResolveContactAnchor(poseId));
            cache.Add(key, frame);
            return frame;
        }

        private static Sprite Rasterize(
            CharacterId characterId,
            Color accent,
            DuelSpritePoseId poseId,
            DuelStickSpritePose pose)
        {
            var pixels = new Color[Width * Height];
            bool classicSwordsman = CharacterRoster.GetRequired(characterId).PresentationFamily ==
                CharacterPresentationFamily.Blade;
            Color ink = classicSwordsman
                ? Color.black
                : new Color(0.012f, 0.014f, 0.018f, 1f);
            float bodyRadius = classicSwordsman ? 6.5f : 4.1f;
            float legRadius = classicSwordsman ? 7.2f : bodyRadius + 0.5f;
            Vector2 shoulder = pose.Neck + new Vector2(0f, -0.1f);
            Vector2 frontHip = pose.Hip + new Vector2(0.035f, 0f);
            Vector2 backHip = pose.Hip + new Vector2(-0.035f, 0f);

            if (classicSwordsman)
            {
                DrawTaperedTorso(pixels, pose.Neck, pose.Hip, 0.075f, 0.2f, ink);
            }
            else
            {
                DrawCapsule(pixels, pose.Neck, pose.Hip, bodyRadius + 0.8f, ink);
            }

            DrawCapsule(pixels, shoulder, pose.WeaponElbow, bodyRadius, ink);
            DrawCapsule(
                pixels,
                pose.WeaponElbow,
                pose.WeaponHand,
                classicSwordsman ? bodyRadius : bodyRadius * 0.9f,
                ink);
            DrawCapsule(pixels, shoulder, pose.GuardElbow, bodyRadius, ink);
            DrawCapsule(
                pixels,
                pose.GuardElbow,
                pose.GuardHand,
                classicSwordsman ? bodyRadius : bodyRadius * 0.9f,
                ink);
            DrawCapsule(pixels, frontHip, pose.FrontKnee, legRadius, ink);
            DrawCapsule(
                pixels,
                pose.FrontKnee,
                pose.FrontAnkle,
                classicSwordsman ? legRadius : legRadius * 0.9f,
                ink);
            DrawCapsule(
                pixels,
                pose.FrontAnkle,
                pose.FrontToe,
                classicSwordsman ? legRadius : legRadius * 0.82f,
                ink);
            DrawCapsule(pixels, backHip, pose.BackKnee, legRadius, ink);
            DrawCapsule(
                pixels,
                pose.BackKnee,
                pose.BackAnkle,
                classicSwordsman ? legRadius : legRadius * 0.9f,
                ink);
            DrawCapsule(
                pixels,
                pose.BackAnkle,
                pose.BackToe,
                classicSwordsman ? legRadius : legRadius * 0.82f,
                ink);
            DrawCircle(
                pixels,
                pose.Head,
                classicSwordsman ? ClassicHeadRadius : 0.245f,
                ink);
            if (!classicSwordsman)
            {
                DrawCapsule(
                    pixels,
                    pose.WeaponHand + new Vector2(-0.055f, 0f),
                    pose.WeaponHand + new Vector2(0.055f, 0f),
                    bodyRadius * 1.05f,
                    ink);
                DrawCapsule(
                    pixels,
                    pose.GuardHand + new Vector2(-0.045f, 0f),
                    pose.GuardHand + new Vector2(0.045f, 0f),
                    bodyRadius,
                    ink);
                DrawCapsule(
                    pixels,
                    pose.Head + new Vector2(-0.23f, 0.04f),
                    pose.Head + new Vector2(0.2f, 0.04f),
                    2.2f,
                    accent);
            }

            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                name = "Duel Sprite " + characterId + " " + poseId,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixels(pixels);
            texture.Apply();
            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, Width, Height),
                new Vector2(0.5f, BaselinePixels / Height),
                PixelsPerUnit);
            sprite.name = texture.name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static void DrawCircle(Color[] pixels, Vector2 center, float radius, Color color)
        {
            Vector2 pixelCenter = ToPixel(center);
            float pixelRadius = radius * PixelsPerUnit;
            int minX = Mathf.Max(0, Mathf.FloorToInt(pixelCenter.x - pixelRadius - 1f));
            int maxX = Mathf.Min(Width - 1, Mathf.CeilToInt(pixelCenter.x + pixelRadius + 1f));
            int minY = Mathf.Max(0, Mathf.FloorToInt(pixelCenter.y - pixelRadius - 1f));
            int maxY = Mathf.Min(Height - 1, Mathf.CeilToInt(pixelCenter.y + pixelRadius + 1f));
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), pixelCenter);
                    Blend(pixels, x, y, color, Mathf.Clamp01(pixelRadius + 0.65f - distance));
                }
            }
        }

        private static void DrawCapsule(
            Color[] pixels,
            Vector2 from,
            Vector2 to,
            float pixelRadius,
            Color color)
        {
            Vector2 first = ToPixel(from);
            Vector2 second = ToPixel(to);
            int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(first.x, second.x) - pixelRadius - 1f));
            int maxX = Mathf.Min(Width - 1, Mathf.CeilToInt(Mathf.Max(first.x, second.x) + pixelRadius + 1f));
            int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(first.y, second.y) - pixelRadius - 1f));
            int maxY = Mathf.Min(Height - 1, Mathf.CeilToInt(Mathf.Max(first.y, second.y) + pixelRadius + 1f));
            Vector2 segment = second - first;
            float lengthSquared = segment.sqrMagnitude;
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 point = new Vector2(x, y);
                    float progress = lengthSquared <= 0.001f
                        ? 0f
                        : Mathf.Clamp01(Vector2.Dot(point - first, segment) / lengthSquared);
                    float distance = Vector2.Distance(point, first + segment * progress);
                    Blend(pixels, x, y, color, Mathf.Clamp01(pixelRadius + 0.65f - distance));
                }
            }
        }

        private static void DrawTaperedTorso(
            Color[] pixels,
            Vector2 neck,
            Vector2 hip,
            float neckHalfWidth,
            float hipHalfWidth,
            Color color)
        {
            Vector2 axis = hip - neck;
            Vector2 perpendicular = axis.sqrMagnitude <= 0.001f
                ? Vector2.right
                : new Vector2(-axis.y, axis.x).normalized;
            Vector2[] points =
            {
                ToPixel(neck - perpendicular * neckHalfWidth),
                ToPixel(neck + perpendicular * neckHalfWidth),
                ToPixel(hip + perpendicular * hipHalfWidth),
                ToPixel(hip - perpendicular * hipHalfWidth)
            };
            float minXValue = Mathf.Min(points[0].x, points[1].x, points[2].x, points[3].x);
            float maxXValue = Mathf.Max(points[0].x, points[1].x, points[2].x, points[3].x);
            float minYValue = Mathf.Min(points[0].y, points[1].y, points[2].y, points[3].y);
            float maxYValue = Mathf.Max(points[0].y, points[1].y, points[2].y, points[3].y);
            int minX = Mathf.Max(0, Mathf.FloorToInt(minXValue));
            int maxX = Mathf.Min(Width - 1, Mathf.CeilToInt(maxXValue));
            int minY = Mathf.Max(0, Mathf.FloorToInt(minYValue));
            int maxY = Mathf.Min(Height - 1, Mathf.CeilToInt(maxYValue));
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    if (IsInsideConvexPolygon(new Vector2(x + 0.5f, y + 0.5f), points))
                    {
                        Blend(pixels, x, y, color, 1f);
                    }
                }
            }
        }

        private static bool IsInsideConvexPolygon(Vector2 point, IReadOnlyList<Vector2> polygon)
        {
            float direction = 0f;
            for (int index = 0; index < polygon.Count; index++)
            {
                Vector2 first = polygon[index];
                Vector2 second = polygon[(index + 1) % polygon.Count];
                float cross = (second.x - first.x) * (point.y - first.y) -
                    (second.y - first.y) * (point.x - first.x);
                if (Mathf.Abs(cross) <= 0.001f)
                {
                    continue;
                }

                float currentDirection = Mathf.Sign(cross);
                if (direction == 0f)
                {
                    direction = currentDirection;
                }
                else if (currentDirection != direction)
                {
                    return false;
                }
            }

            return true;
        }

        private static void Blend(Color[] pixels, int x, int y, Color color, float alpha)
        {
            int index = y * Width + x;
            if (alpha <= pixels[index].a)
            {
                return;
            }

            pixels[index] = new Color(color.r, color.g, color.b, alpha * color.a);
        }

        private static Vector2 ToPixel(Vector2 world)
        {
            return new Vector2(
                Width * 0.5f + world.x * PixelsPerUnit,
                BaselinePixels + world.y * PixelsPerUnit);
        }

        private static DuelStickSpritePose ResolvePose(DuelSpritePoseId poseId)
        {
            switch (poseId)
            {
                case DuelSpritePoseId.GuardLow:
                    return Pose(0.03f, 2.56f, 1.36f, 0.34f, 1.91f, 0.67f, 2.03f,
                        0.18f, 1.86f, 0.48f, 1.92f, -34f, 0.39f, 0.72f);
                case DuelSpritePoseId.GuardHigh:
                    return Pose(-0.02f, 2.65f, 1.47f, 0.41f, 2.12f, 0.72f, 2.3f,
                        0.26f, 2.01f, 0.53f, 2.15f, -52f, 0.31f, 0.78f);
                case DuelSpritePoseId.Windup:
                    return Pose(-0.08f, 2.62f, 1.4f, -0.28f, 2.23f, -0.58f, 2.48f,
                        0.24f, 1.92f, 0.5f, 2.04f, 42f, 0.33f, 0.8f);
                case DuelSpritePoseId.SlashHigh:
                    return Pose(0.09f, 2.61f, 1.43f, 0.42f, 2.39f, 0.86f, 2.27f,
                        0.22f, 1.9f, 0.55f, 1.87f, -72f, 0.46f, 0.68f);
                case DuelSpritePoseId.SlashLow:
                    return Pose(0.12f, 2.57f, 1.38f, 0.43f, 2.02f, 0.83f, 1.72f,
                        0.21f, 1.93f, 0.52f, 2.08f, 68f, 0.5f, 0.65f);
                case DuelSpritePoseId.SlashThrust:
                    return Pose(0.18f, 2.58f, 1.39f, 0.48f, 2.13f, 0.96f, 2.12f,
                        0.25f, 1.9f, 0.56f, 1.99f, -88f, 0.56f, 0.59f);
                case DuelSpritePoseId.Pressure:
                    return Pose(0.12f, 2.6f, 1.41f, 0.41f, 2.08f, 0.72f, 2.2f,
                        0.23f, 1.91f, 0.51f, 2.03f, -54f, 0.51f, 0.62f);
                case DuelSpritePoseId.HitHigh:
                    return Pose(-0.15f, 2.57f, 1.34f, 0.13f, 2.0f, 0.43f, 2.34f,
                        -0.27f, 2.02f, -0.54f, 2.17f, -18f, -0.36f, 0.7f);
                case DuelSpritePoseId.HitLow:
                    return Pose(-0.18f, 2.5f, 1.3f, 0.19f, 1.84f, 0.47f, 1.65f,
                        -0.32f, 1.92f, -0.58f, 1.73f, 31f, -0.42f, 0.64f);
                case DuelSpritePoseId.Recoil:
                    return Pose(-0.2f, 2.55f, 1.31f, -0.19f, 2.02f, -0.43f, 2.28f,
                        0.16f, 1.83f, 0.35f, 1.62f, 24f, -0.38f, 0.69f);
                case DuelSpritePoseId.Parry:
                    return Pose(0.05f, 2.61f, 1.4f, 0.32f, 2.21f, 0.55f, 2.51f,
                        0.18f, 1.99f, 0.48f, 2.31f, -16f, 0.38f, 0.72f);
                case DuelSpritePoseId.CounterReady:
                    return Pose(0.1f, 2.61f, 1.41f, 0.44f, 2.17f, 0.72f, 2.38f,
                        0.25f, 1.94f, 0.54f, 2.1f, -44f, 0.49f, 0.65f);
                case DuelSpritePoseId.Airborne:
                    return Pose(0.05f, 2.8f, 1.62f, 0.4f, 2.36f, 0.7f, 2.51f,
                        -0.2f, 2.36f, -0.5f, 2.5f, -36f, 0.18f, 1.25f);
                case DuelSpritePoseId.Grounded:
                    return Pose(0.5f, 0.55f, 0.31f, 0.78f, 0.41f, 1.08f, 0.32f,
                        0.46f, 0.19f, 0.74f, 0.13f, -72f, 0.62f, 0.18f);
                case DuelSpritePoseId.AdvanceLead:
                    return StepPose(true);
                case DuelSpritePoseId.AdvanceRear:
                    return StepPose(false);
                case DuelSpritePoseId.LightRunIn:
                    return LightRunInPose();
                case DuelSpritePoseId.LightLowPlant:
                    return LightLowPlantPose();
                case DuelSpritePoseId.LightSpinBack:
                    return LightSpinBackPose();
                case DuelSpritePoseId.LightSweepHigh:
                    return LightSweepHighPose();
                case DuelSpritePoseId.LightCrossReady:
                    return LightCrossReadyPose();
                case DuelSpritePoseId.LightSpinThrough:
                    return LightSpinThroughPose();
                case DuelSpritePoseId.LightSweepWide:
                    return LightSweepWidePose();
                case DuelSpritePoseId.LightRunOut:
                    return LightRunOutPose();
                default:
                    return Pose(0f, 2.61f, 1.42f, 0.36f, 2.02f, 0.69f, 2.13f,
                        0.2f, 1.9f, 0.51f, 2f, -43f, 0.4f, 0.72f);
            }
        }

        private static Vector2 ResolveContactAnchor(DuelSpritePoseId poseId)
        {
            switch (poseId)
            {
                case DuelSpritePoseId.HitHigh:
                case DuelSpritePoseId.Recoil:
                case DuelSpritePoseId.Airborne:
                    return new Vector2(0f, 2.42f);
                case DuelSpritePoseId.HitLow:
                    return new Vector2(0f, 1.58f);
                case DuelSpritePoseId.Grounded:
                    return new Vector2(0.42f, 0.42f);
                default:
                    return new Vector2(0f, 2.02f);
            }
        }

        private static DuelStickSpritePose StepPose(bool leadFootForward)
        {
            Vector2 forwardKnee = leadFootForward
                ? new Vector2(0.48f, 0.78f)
                : new Vector2(-0.04f, 0.72f);
            Vector2 forwardAnkle = leadFootForward
                ? new Vector2(0.86f, 0.11f)
                : new Vector2(-0.28f, 0.12f);
            Vector2 forwardToe = leadFootForward
                ? new Vector2(1.01f, 0.1f)
                : new Vector2(-0.13f, 0.1f);
            Vector2 rearKnee = leadFootForward
                ? new Vector2(-0.31f, 0.86f)
                : new Vector2(0.46f, 0.82f);
            Vector2 rearAnkle = leadFootForward
                ? new Vector2(-0.56f, 0.12f)
                : new Vector2(0.8f, 0.11f);
            Vector2 rearToe = leadFootForward
                ? new Vector2(-0.41f, 0.1f)
                : new Vector2(0.95f, 0.1f);

            return new DuelStickSpritePose(
                new Vector2(0.08f, 2.58f),
                new Vector2(0.03f, 2.34f),
                new Vector2(0f, 1.39f),
                new Vector2(0.35f, 2.02f),
                new Vector2(0.7f, 2.12f),
                new Vector2(0.18f, 1.88f),
                new Vector2(0.5f, 1.98f),
                forwardKnee,
                forwardAnkle,
                forwardToe,
                rearKnee,
                rearAnkle,
                rearToe,
                -42f);
        }

        private static DuelStickSpritePose LightRunInPose()
        {
            return new DuelStickSpritePose(
                new Vector2(0.2f, 2.48f),
                new Vector2(0.1f, 2.25f),
                new Vector2(-0.05f, 1.34f),
                new Vector2(-0.32f, 2.08f),
                new Vector2(-0.72f, 2.2f),
                new Vector2(0.36f, 1.96f),
                new Vector2(0.68f, 2.05f),
                new Vector2(0.48f, 0.76f),
                new Vector2(0.82f, 0.11f),
                new Vector2(0.96f, 0.1f),
                new Vector2(-0.27f, 0.84f),
                new Vector2(-0.5f, 0.12f),
                new Vector2(-0.37f, 0.1f),
                24f);
        }

        private static DuelStickSpritePose LightLowPlantPose()
        {
            return new DuelStickSpritePose(
                new Vector2(0.08f, 2.28f),
                new Vector2(0.01f, 2.05f),
                new Vector2(0f, 1.17f),
                new Vector2(-0.28f, 1.96f),
                new Vector2(-0.56f, 2.2f),
                new Vector2(0.28f, 1.73f),
                new Vector2(0.57f, 1.82f),
                new Vector2(0.42f, 0.62f),
                new Vector2(0.72f, 0.11f),
                new Vector2(0.85f, 0.1f),
                new Vector2(-0.5f, 0.62f),
                new Vector2(-0.8f, 0.12f),
                new Vector2(-0.67f, 0.1f),
                112f);
        }

        private static DuelStickSpritePose LightSpinBackPose()
        {
            return new DuelStickSpritePose(
                new Vector2(-0.05f, 2.48f),
                new Vector2(0f, 2.25f),
                new Vector2(0f, 1.35f),
                new Vector2(-0.38f, 2.12f),
                new Vector2(-0.76f, 2.2f),
                new Vector2(0.34f, 2.02f),
                new Vector2(0.7f, 1.98f),
                new Vector2(0.45f, 0.77f),
                new Vector2(0.7f, 0.11f),
                new Vector2(0.83f, 0.1f),
                new Vector2(-0.42f, 0.79f),
                new Vector2(-0.68f, 0.12f),
                new Vector2(-0.55f, 0.1f),
                -166f);
        }

        private static DuelStickSpritePose LightSweepHighPose()
        {
            return new DuelStickSpritePose(
                new Vector2(0.12f, 2.52f),
                new Vector2(0.04f, 2.29f),
                new Vector2(0f, 1.39f),
                new Vector2(0.44f, 2.25f),
                new Vector2(0.88f, 2.2f),
                new Vector2(-0.2f, 2.04f),
                new Vector2(0.18f, 1.94f),
                new Vector2(0.43f, 0.78f),
                new Vector2(0.69f, 0.11f),
                new Vector2(0.82f, 0.1f),
                new Vector2(-0.38f, 0.82f),
                new Vector2(-0.65f, 0.12f),
                new Vector2(-0.52f, 0.1f),
                -82f);
        }

        private static DuelStickSpritePose LightCrossReadyPose()
        {
            return new DuelStickSpritePose(
                new Vector2(0.02f, 2.46f),
                new Vector2(0f, 2.23f),
                new Vector2(0f, 1.34f),
                new Vector2(-0.35f, 2.08f),
                new Vector2(-0.73f, 1.98f),
                new Vector2(0.26f, 1.92f),
                new Vector2(0.52f, 1.7f),
                new Vector2(0.39f, 0.75f),
                new Vector2(0.61f, 0.11f),
                new Vector2(0.74f, 0.1f),
                new Vector2(-0.38f, 0.76f),
                new Vector2(-0.62f, 0.12f),
                new Vector2(-0.49f, 0.1f),
                -103f);
        }

        private static DuelStickSpritePose LightSpinThroughPose()
        {
            return new DuelStickSpritePose(
                new Vector2(-0.1f, 2.46f),
                new Vector2(-0.02f, 2.23f),
                new Vector2(0f, 1.32f),
                new Vector2(0.2f, 2.13f),
                new Vector2(0.52f, 2.25f),
                new Vector2(-0.3f, 1.97f),
                new Vector2(-0.6f, 2.02f),
                new Vector2(0.4f, 0.72f),
                new Vector2(0.66f, 0.11f),
                new Vector2(0.79f, 0.1f),
                new Vector2(-0.45f, 0.74f),
                new Vector2(-0.7f, 0.12f),
                new Vector2(-0.57f, 0.1f),
                164f);
        }

        private static DuelStickSpritePose LightSweepWidePose()
        {
            return new DuelStickSpritePose(
                new Vector2(0.16f, 2.4f),
                new Vector2(0.05f, 2.18f),
                new Vector2(0f, 1.25f),
                new Vector2(0.46f, 1.99f),
                new Vector2(0.93f, 1.78f),
                new Vector2(-0.18f, 1.93f),
                new Vector2(0.16f, 1.8f),
                new Vector2(0.5f, 0.62f),
                new Vector2(0.82f, 0.11f),
                new Vector2(0.95f, 0.1f),
                new Vector2(-0.52f, 0.62f),
                new Vector2(-0.84f, 0.12f),
                new Vector2(-0.71f, 0.1f),
                72f);
        }

        private static DuelStickSpritePose LightRunOutPose()
        {
            return new DuelStickSpritePose(
                new Vector2(0.2f, 2.45f),
                new Vector2(0.1f, 2.22f),
                new Vector2(0f, 1.31f),
                new Vector2(-0.3f, 1.94f),
                new Vector2(-0.65f, 1.78f),
                new Vector2(0.35f, 1.9f),
                new Vector2(0.65f, 1.99f),
                new Vector2(0.5f, 0.75f),
                new Vector2(0.82f, 0.11f),
                new Vector2(0.95f, 0.1f),
                new Vector2(-0.22f, 0.83f),
                new Vector2(-0.42f, 0.12f),
                new Vector2(-0.29f, 0.1f),
                32f);
        }

        private static DuelStickSpritePose Pose(
            float headX,
            float headY,
            float hipY,
            float weaponElbowX,
            float weaponElbowY,
            float weaponHandX,
            float weaponHandY,
            float guardElbowX,
            float guardElbowY,
            float guardHandX,
            float guardHandY,
            float weaponAngle,
            float frontKneeX,
            float backKneeX)
        {
            return new DuelStickSpritePose(
                new Vector2(headX, headY),
                new Vector2(headX * 0.35f, 2.35f),
                new Vector2(0f, hipY),
                new Vector2(weaponElbowX, weaponElbowY),
                new Vector2(weaponHandX, weaponHandY),
                new Vector2(guardElbowX, guardElbowY),
                new Vector2(guardHandX, guardHandY),
                new Vector2(frontKneeX, 0.76f),
                new Vector2(frontKneeX + 0.18f, 0.11f),
                new Vector2(frontKneeX + 0.31f, 0.1f),
                new Vector2(-backKneeX, 0.8f),
                new Vector2(-backKneeX - 0.14f, 0.12f),
                new Vector2(-backKneeX - 0.01f, 0.1f),
                weaponAngle);
        }
    }
}
