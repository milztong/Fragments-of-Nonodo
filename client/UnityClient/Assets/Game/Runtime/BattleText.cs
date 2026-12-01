using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient
{
    internal static class BattleText
    {
        public static string Describe(CombatEvent combatEvent)
        {
            var attack = combatEvent as AttackRevealed;
            if (attack != null)
            {
                return PlayerName(attack.PlayerId) + " nutzt A" + attack.Position + ": " +
                    attack.Attack.DisplayName + " (" + attack.Attack.Damage + " Schaden).";
            }

            var defense = combatEvent as DefenseRevealed;
            if (defense != null)
            {
                return PlayerName(defense.PlayerId) + " verteidigt mit V" + defense.Position + ": " +
                    defense.Defense.DisplayName + ".";
            }

            var counter = combatEvent as AttackCountered;
            if (counter != null)
            {
                return "KONTER! Initiative wechselt zu " + PlayerName(counter.DefenderId) + ".";
            }

            var damage = combatEvent as DamageDealt;
            if (damage != null)
            {
                return PlayerName(damage.TargetId) + " verliert " + damage.Amount +
                    " LP und hat noch " + damage.RemainingHealth + ".";
            }

            var blocked = combatEvent as AttackBlocked;
            if (blocked != null)
            {
                return "SCHILD! " + PlayerName(blocked.DefenderId) +
                    " blockiert die gesamte Angriffsaktion.";
            }

            var healing = combatEvent as HealthRestored;
            if (healing != null)
            {
                return PlayerName(healing.TargetId) + " erhält " + healing.Amount +
                    " LP und hat jetzt " + healing.RemainingHealth + ".";
            }

            var cardEffect = combatEvent as CardEffectApplied;
            if (cardEffect != null)
            {
                return "Karteneffekt: " + EffectLabel(cardEffect.EffectType) +
                    " (" + cardEffect.Amount + ").";
            }

            var weaponEffect = combatEvent as WeaponEffectApplied;
            if (weaponEffect != null)
            {
                return "Waffeneffekt · " + weaponEffect.WeaponDisplayName + ": " +
                    WeaponEffectLabel(weaponEffect.EffectType) +
                    " (" + weaponEffect.Amount + ").";
            }

            var statusApplied = combatEvent as StatusEffectApplied;
            if (statusApplied != null)
            {
                return StatusLabel(statusApplied.StatusType) + ": " +
                    PlayerName(statusApplied.TargetId) + " erhält " +
                    statusApplied.AddedStacks + " Stapel (gesamt " +
                    statusApplied.TotalStacks + ").";
            }

            var statusTriggered = combatEvent as StatusEffectTriggered;
            if (statusTriggered != null)
            {
                return StatusLabel(statusTriggered.StatusType) + " verursacht " +
                    statusTriggered.Damage + " Schaden; " +
                    statusTriggered.RemainingStacks + " Stapel bleiben.";
            }

            var roundEnded = combatEvent as RoundEnded;
            if (roundEnded != null)
            {
                return "Runde beendet: " + roundEnded.Reason + ".";
            }

            var matchEnded = combatEvent as MatchEnded;
            if (matchEnded != null)
            {
                return matchEnded.WinnerId.HasValue
                    ? "Match beendet. Gewinner: " + PlayerName(matchEnded.WinnerId.Value) + "."
                    : "Match beendet: Unentschieden.";
            }

            return combatEvent.EventType;
        }

        public static string PhaseLabel(MatchPhase phase)
        {
            switch (phase)
            {
                case MatchPhase.Planning:
                    return "PLANUNG";
                case MatchPhase.Resolving:
                    return "KAMPF";
                case MatchPhase.RoundEnded:
                    return "RUNDENENDE";
                case MatchPhase.MatchEnded:
                    return "MATCHENDE";
                default:
                    return phase.ToString().ToUpperInvariant();
            }
        }

        public static string AttackLabel(AttackType attack)
        {
            switch (attack)
            {
                case AttackType.Light:
                    return "Leicht";
                case AttackType.Heavy:
                    return "Schwer";
                case AttackType.Class:
                    return "Klassenangriff";
                default:
                    return attack.ToString();
            }
        }

        public static string DefenseLabel(DefenseType defense)
        {
            switch (defense)
            {
                case DefenseType.Parry:
                    return "Parieren";
                case DefenseType.Block:
                    return "Blocken";
                case DefenseType.Dodge:
                    return "Ausweichen";
                default:
                    return defense.ToString();
            }
        }

        public static string CounteredAttackLabel(DefenseType defense)
        {
            switch (defense)
            {
                case DefenseType.Parry:
                    return "kontert Leicht";
                case DefenseType.Block:
                    return "kontert Schwer";
                case DefenseType.Dodge:
                    return "kontert Klasse";
                default:
                    return string.Empty;
            }
        }

        public static string PlayerName(PlayerId player)
        {
            return player == PlayerId.PlayerOne ? "Spieler 1" : "Spieler 2";
        }

        private static string EffectLabel(CardEffectType effectType)
        {
            switch (effectType)
            {
                case CardEffectType.DirectDamage:
                    return "Direktschaden";
                case CardEffectType.BonusDamage:
                    return "Zusatzschaden";
                case CardEffectType.LifeSteal:
                    return "Lebensraub %";
                case CardEffectType.Healing:
                    return "Heilung";
                case CardEffectType.Shield:
                    return "Schild";
                default:
                    return effectType.ToString();
            }
        }

        private static string WeaponEffectLabel(WeaponEffectType effectType)
        {
            switch (effectType)
            {
                case WeaponEffectType.BonusDamage:
                    return "Zusatzschaden";
                case WeaponEffectType.LifeSteal:
                    return "Lebensraub %";
                case WeaponEffectType.Healing:
                    return "Heilung";
                case WeaponEffectType.CriticalDamage:
                    return "Kritischer Treffer";
                case WeaponEffectType.ApplyBleed:
                    return "Blutung";
                case WeaponEffectType.ApplyPoison:
                    return "Gift";
                default:
                    return effectType.ToString();
            }
        }

        private static string StatusLabel(StatusEffectType statusType)
        {
            return statusType == StatusEffectType.Bleed ? "BLUTUNG" : "GIFT";
        }
    }
}
