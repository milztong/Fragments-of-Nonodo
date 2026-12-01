using System;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Rendering contract consumed by the combat director. Implementations may use
    /// procedural transforms, Unity Animator, sprite sheets or an external runtime.
    /// </summary>
    internal interface ICombatActorRig
    {
        Vector2 StagePosition { get; }
        float FacingDirection { get; }

        void EquipWeapon(WeaponVisualSpec weaponVisual);
        RectTransform CreateUprightAttachment(string name, Vector2 localPosition);
        void SetHomePosition(Vector2 position);
        void ResetToHome();
        void CommitWorldMovement(float horizontalDistance);
        void SetWorldOffset(float horizontalDistance);
        void ResetPose();
        void SetIdle(float phase);
        void SetAdvance(float progress, float distance, CombatPoseProfile pose);
        void SetAttackPose(float progress, CombatPoseProfile pose);
        void SetDefensePose(float progress, DefenseType type);
        void SetDuelReaction(CombatDuelFrame frame, float strength);
        void SetHitReaction(float progress, float strength);
        void SetPhraseStaging(CombatPhraseRole role, float phase);
        void SetPhraseHitReaction(CombatPhraseRole role, float progress, float strength);
        void SetCounterRecoil(float progress);
        void SetEyeGlow(float intensity);
        void SetContactGlow(float intensity);
        void SetWeaponTrail(float intensity);
        void ConfigurePhaseAppearance(Color color, float auraIntensity, float eyeIntensity);
        void ClearPhaseAppearance();
        void SetPhaseAura(Color color, float intensity);
    }

    internal sealed class CombatActorRigRequest
    {
        public CombatActorRigRequest(
            Transform parent,
            string name,
            CharacterId characterId,
            Vector2 position,
            bool facesRight,
            Color color,
            WeaponVisualSpec weaponVisual,
            StickFigureStyle stickFigureStyle = null)
        {
            Parent = parent != null
                ? parent
                : throw new ArgumentNullException(nameof(parent));
            Name = !string.IsNullOrWhiteSpace(name)
                ? name
                : throw new ArgumentException("A rig name is required.", nameof(name));
            CharacterId = characterId;
            Position = position;
            FacesRight = facesRight;
            Color = color;
            WeaponVisual = weaponVisual;
            StickFigureStyle = stickFigureStyle;
        }

        public Transform Parent { get; }
        public string Name { get; }
        public CharacterId CharacterId { get; }
        public Vector2 Position { get; }
        public bool FacesRight { get; }
        public Color Color { get; }
        public WeaponVisualSpec WeaponVisual { get; }
        public StickFigureStyle StickFigureStyle { get; }
    }

    internal interface ICombatActorRigFactory
    {
        ICombatActorRig Create(CombatActorRigRequest request);
    }

    internal sealed class StickFigureRigFactory : ICombatActorRigFactory
    {
        public ICombatActorRig Create(CombatActorRigRequest request)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            return new StickFigureRig(
                request.Parent,
                request.Name,
                request.CharacterId,
                request.Position,
                request.FacesRight,
                request.Color,
                request.WeaponVisual,
                request.StickFigureStyle);
        }
    }
}
