using System;
using System.Collections.Generic;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Presentation-only weapon contract. A generated sprite and the prototype fallback
    /// share the same grip, display bounds and trail configuration.
    /// </summary>
    internal sealed class WeaponVisualSpec
    {
        public WeaponVisualSpec(
            string id,
            string displayName,
            WeaponClassDefinition weaponClass,
            Vector2 displaySize,
            Vector2 gripPivot,
            Color primaryColor,
            Color accentColor,
            Color trailColor,
            Sprite sprite = null)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("A weapon visual requires an id.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new ArgumentException("A weapon visual requires a display name.", nameof(displayName));
            }

            if (weaponClass == null)
            {
                throw new ArgumentNullException(nameof(weaponClass));
            }

            if (!IsFinite(displaySize.x) || !IsFinite(displaySize.y) ||
                displaySize.x < 8f || displaySize.x > 256f ||
                displaySize.y < 32f || displaySize.y > 320f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(displaySize),
                    "Weapon display bounds must fit the mobile combat rig.");
            }

            if (!IsFinite(gripPivot.x) || !IsFinite(gripPivot.y) ||
                gripPivot.x < 0f || gripPivot.x > 1f ||
                gripPivot.y < 0f || gripPivot.y > 0.35f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(gripPivot),
                    "The grip pivot must lie in the lower weapon area.");
            }

            if (sprite != null)
            {
                WeaponSpriteValidator.Validate(sprite);
            }

            Id = id;
            DisplayName = displayName;
            WeaponClassId = weaponClass.Id;
            RigProfile = weaponClass.RigProfile;
            AnimationProfileId = weaponClass.AnimationProfileId;
            DisplaySize = displaySize;
            GripPivot = gripPivot;
            PrimaryColor = primaryColor;
            AccentColor = accentColor;
            TrailColor = trailColor;
            Sprite = sprite;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        public string Id { get; }
        public string DisplayName { get; }
        public WeaponClassId WeaponClassId { get; }
        public WeaponRigProfile RigProfile { get; }
        public string AnimationProfileId { get; }
        public Vector2 DisplaySize { get; }
        public Vector2 GripPivot { get; }
        public Color PrimaryColor { get; }
        public Color AccentColor { get; }
        public Color TrailColor { get; }
        public Sprite Sprite { get; }
        public bool UsesGeneratedSprite => Sprite != null;
    }

    internal static class WeaponSpriteValidator
    {
        public const int MinimumDimension = 32;
        public const int MaximumDimension = 2048;

        public static void Validate(Sprite sprite)
        {
            if (sprite == null)
            {
                throw new ArgumentNullException(nameof(sprite));
            }

            Rect rect = sprite.rect;
            if (rect.width < MinimumDimension || rect.height < MinimumDimension ||
                rect.width > MaximumDimension || rect.height > MaximumDimension)
            {
                throw new ArgumentException(
                    "A generated weapon sprite must be between 32 and 2048 pixels per side.",
                    nameof(sprite));
            }

            if (rect.height <= rect.width)
            {
                throw new ArgumentException(
                    "The current weapon rig expects a portrait-oriented weapon sprite.",
                    nameof(sprite));
            }
        }
    }

    internal static class WeaponVisualCatalog
    {
        private static readonly WeaponVisualSpec TrainingSword = new WeaponVisualSpec(
            "default.training-sword",
            "Trainingsschwert",
            BuiltInClass(WeaponClassIds.OneHandedSword),
            new Vector2(18f, 150f),
            new Vector2(0.5f, 0.03f),
            new Color(0.82f, 0.9f, 1f, 1f),
            new Color(0.95f, 0.68f, 0.2f, 1f),
            new Color(0.45f, 0.85f, 1f, 1f));

        private static readonly WeaponVisualSpec PrototypeGreatsword = new WeaponVisualSpec(
            "default.prototype-greatsword",
            "Prototyp-Grossschwert",
            BuiltInClass(WeaponClassIds.Greatsword),
            new Vector2(34f, 205f),
            new Vector2(0.5f, 0.04f),
            new Color(0.72f, 0.82f, 0.94f, 1f),
            new Color(0.95f, 0.42f, 0.18f, 1f),
            new Color(1f, 0.46f, 0.16f, 1f));

        private static readonly WeaponVisualSpec ObsidianStaff = new WeaponVisualSpec(
            "default.obsidian-staff",
            "Obsidianstab",
            BuiltInClass(WeaponClassIds.Staff),
            new Vector2(42f, 170f),
            new Vector2(0.5f, 0.03f),
            new Color(0.42f, 0.28f, 0.58f, 1f),
            new Color(0.78f, 0.38f, 1f, 1f),
            new Color(0.72f, 0.3f, 1f, 1f));

        public static WeaponVisualSpec ForCharacter(CharacterId characterId)
        {
            CharacterDefinition character = CharacterRoster.GetRequired(characterId);
            return character.PresentationFamily == CharacterPresentationFamily.Magic
                ? ObsidianStaff
                : TrainingSword;
        }

        private static readonly IReadOnlyDictionary<WeaponClassId, WeaponVisualSpec> ByWeaponClass =
            new Dictionary<WeaponClassId, WeaponVisualSpec>
            {
                { WeaponClassIds.OneHandedSword, TrainingSword },
                { WeaponClassIds.Greatsword, PrototypeGreatsword },
                { WeaponClassIds.Staff, ObsidianStaff }
            };

        private static WeaponClassDefinition BuiltInClass(WeaponClassId weaponClassId)
        {
            return RuntimeWeaponClassCatalog.Current.GetRequired(weaponClassId);
        }

        public static WeaponVisualSpec ForWeaponClass(WeaponClassId weaponClassId)
        {
            if (ByWeaponClass.TryGetValue(weaponClassId, out WeaponVisualSpec visual))
            {
                return visual;
            }

            return CreateGenericFallback(
                RuntimeWeaponClassCatalog.Current.GetRequired(weaponClassId));
        }

        private static WeaponVisualSpec CreateGenericFallback(WeaponClassDefinition weaponClass)
        {
            Vector2 size;
            switch (weaponClass.RigProfile)
            {
                case WeaponRigProfile.Blade:
                    size = new Vector2(18f, 150f);
                    break;
                case WeaponRigProfile.HeavyBlade:
                    size = new Vector2(34f, 205f);
                    break;
                case WeaponRigProfile.FocusStaff:
                    size = new Vector2(42f, 170f);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(weaponClass));
            }

            return new WeaponVisualSpec(
                "default.fallback." + weaponClass.Id.Value,
                weaponClass.DisplayName,
                weaponClass,
                size,
                new Vector2(0.5f, 0.03f),
                new Color(0.72f, 0.82f, 0.94f, 1f),
                new Color(0.95f, 0.68f, 0.2f, 1f),
                new Color(0.45f, 0.85f, 1f, 1f));
        }
    }

    /// <summary>
    /// Renders a validated weapon spec on an existing WeaponSocket. All objects are created
    /// once and toggled when a weapon changes, avoiding runtime object churn.
    /// </summary>
    internal sealed class WeaponVisualRenderer
    {
        private readonly RectTransform root;
        private readonly Image trail;
        private readonly Image generatedSprite;
        private readonly Image blade;
        private readonly Image guard;
        private readonly Image pommel;
        private readonly Image staff;
        private readonly Image staffFocus;

        public WeaponVisualRenderer(RectTransform weaponSocket, WeaponVisualSpec initialSpec)
        {
            if (weaponSocket == null)
            {
                throw new ArgumentNullException(nameof(weaponSocket));
            }

            root = CreateRect(weaponSocket, "Weapon Visual Root");
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.sizeDelta = Vector2.zero;
            root.anchoredPosition = Vector2.zero;

            trail = CreateImage(root, "Weapon Trail", Color.clear);
            generatedSprite = CreateImage(root, "Generated Weapon Sprite", Color.clear);
            blade = CreateImage(root, "Weapon", Color.clear);
            guard = CreateImage(root, "Weapon Guard", Color.clear);
            pommel = CreateImage(root, "Weapon Pommel", Color.clear);
            pommel.sprite = RuntimeSpriteCatalog.Circle;
            staff = CreateImage(root, "Mage Staff", Color.clear);
            staffFocus = CreateImage(root, "Staff Focus", Color.clear);
            staffFocus.sprite = RuntimeSpriteCatalog.Circle;

            Equip(initialSpec);
        }

        public string EquippedWeaponId { get; private set; }
        public WeaponClassId EquippedWeaponClassId { get; private set; }
        public Image Trail => trail;

        public void Equip(WeaponVisualSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            Hide(generatedSprite);
            Hide(blade);
            Hide(guard);
            Hide(pommel);
            Hide(staff);
            Hide(staffFocus);

            ConfigureTrail(spec);
            if (spec.UsesGeneratedSprite)
            {
                generatedSprite.gameObject.SetActive(true);
                generatedSprite.sprite = spec.Sprite;
                generatedSprite.preserveAspect = true;
                generatedSprite.color = Color.white;
                ConfigureRect(generatedSprite.rectTransform, spec.DisplaySize, spec.GripPivot, Vector2.zero);
            }
            else if (spec.RigProfile == WeaponRigProfile.FocusStaff)
            {
                ConfigureStaff(spec);
            }
            else
            {
                ConfigureBlade(spec);
            }

            EquippedWeaponId = spec.Id;
            EquippedWeaponClassId = spec.WeaponClassId;
        }

        private void ConfigureTrail(WeaponVisualSpec spec)
        {
            trail.gameObject.SetActive(true);
            Color color = spec.TrailColor;
            color.a = 0f;
            trail.color = color;
            trail.rectTransform.sizeDelta = new Vector2(
                Mathf.Max(42f, spec.DisplaySize.x * 1.5f),
                spec.DisplaySize.y + 32f);
            trail.rectTransform.pivot = new Vector2(0.5f, 0f);
            trail.rectTransform.anchoredPosition = new Vector2(0f, -3f);
        }

        private void ConfigureBlade(WeaponVisualSpec spec)
        {
            blade.gameObject.SetActive(true);
            guard.gameObject.SetActive(true);
            pommel.gameObject.SetActive(true);
            blade.color = spec.PrimaryColor;
            guard.color = spec.AccentColor;
            pommel.color = spec.AccentColor;
            ConfigureRect(blade.rectTransform, spec.DisplaySize, spec.GripPivot, new Vector2(0f, -3f));
            guard.rectTransform.sizeDelta = new Vector2(
                spec.RigProfile == WeaponRigProfile.HeavyBlade ? 76f : 52f,
                spec.RigProfile == WeaponRigProfile.HeavyBlade ? 14f : 10f);
            guard.rectTransform.anchoredPosition = new Vector2(0f, 2f);
            pommel.rectTransform.sizeDelta = new Vector2(18f, 18f);
            pommel.rectTransform.anchoredPosition = new Vector2(0f, -15f);
        }

        private void ConfigureStaff(WeaponVisualSpec spec)
        {
            staff.gameObject.SetActive(true);
            staffFocus.gameObject.SetActive(true);
            staff.color = spec.PrimaryColor;
            staffFocus.color = spec.AccentColor;
            staff.rectTransform.sizeDelta = new Vector2(13f, spec.DisplaySize.y - 12f);
            staff.rectTransform.pivot = spec.GripPivot;
            staff.rectTransform.anchoredPosition = new Vector2(0f, -3f);
            float focusSize = Mathf.Clamp(spec.DisplaySize.x, 32f, 56f);
            staffFocus.rectTransform.sizeDelta = new Vector2(focusSize, focusSize);
            staffFocus.rectTransform.anchoredPosition = new Vector2(0f, spec.DisplaySize.y - 16f);
        }

        private static void ConfigureRect(
            RectTransform rect,
            Vector2 size,
            Vector2 pivot,
            Vector2 position)
        {
            rect.sizeDelta = size;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
        }

        private static void Hide(Image image)
        {
            image.gameObject.SetActive(false);
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            var gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            gameObject.transform.SetParent(parent, false);
            Image image = gameObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform CreateRect(Transform parent, string name)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            return gameObject.GetComponent<RectTransform>();
        }
    }
}
