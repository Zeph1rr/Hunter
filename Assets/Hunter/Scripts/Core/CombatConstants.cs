using UnityEngine;

namespace Hunter.Core
{
    /// <summary>
    /// Общие правила боя, не зависящие от конкретного персонажа.
    /// </summary>
    public static class CombatConstants
    {
        /// <summary>Минимальный множитель урона после учёта брони.</summary>
        public const float MinDamageMultiplier = 0.1f;

        /// <summary>Максимальный множитель урона после учёта брони.</summary>
        public const float MaxDamageMultiplier = 3f;

        /// <summary>Минимальное скалярное произведение направления на цель и прицела.</summary>
        public const float AttackAimMinDot = 0.2f;

        /// <summary>Порог длины вектора, ниже которого направление считается нулевым.</summary>
        public const float DirectionEpsilon = 0.0001f;

        /// <summary>Длительность подсветки попадания в секундах.</summary>
        public const float HitFlashDuration = 0.09f;

        /// <summary>Порог здоровья, ниже которого включается пассивка Берсерка.</summary>
        public const float BerserkPassiveThreshold = 0.5f;

        /// <summary>Максимальная прибавка к урону от пассивки Берсерка (50%).</summary>
        public const float BerserkPassiveMaxBonus = 0.5f;

        /// <summary>Максимальная прибавка к скорости атаки от пассивки Берсерка (50%).</summary>
        public const float BerserkAttackSpeedMaxBonus = 0.5f;
    }

    /// <summary>
    /// Параметры снежного зверя — врага ближнего боя.
    /// </summary>
    public static class SnowBeastDefaults
    {
        public const float MaxHealth = 60f;
        public const float Armor = 0f;
        public const float MoveSpeed = 3.2f;
        public const float CollisionRadius = 0.4f;
        public const float Damage = 10f;
        /// <summary>Дистанция удара без учёта радиусов обоих участников.</summary>
        public const float AttackRange = 0.5f;
        public const float AttackCooldown = 1.2f;
        public const int DangerValue = 1;
        public const int DropAmount = 1;
    }

    /// <summary>
    /// Параметры северного стрелка — врага дальнего боя.
    /// </summary>
    public static class NorthernShooterDefaults
    {
        public const float MaxHealth = 35f;
        public const float Armor = 0f;
        public const float MoveSpeed = 2.4f;
        public const float CollisionRadius = 0.35f;
        public const float Damage = 8f;
        /// <summary>Максимальная дистанция стрельбы по центру цели.</summary>
        public const float AttackRange = 6.5f;
        /// <summary>Дистанция, ближе которой стрелок отступает.</summary>
        public const float PreferredDistance = 4.5f;
        public const float AttackCooldown = 1.8f;
        public const float ProjectileSpeed = 7f;
        public const float ProjectileLifetime = 3f;
        public const float ProjectileRadius = 0.15f;
        public const int DangerValue = 2;
        public const int DropAmount = 1;
    }

    /// <summary>
    /// Параметры снежного спринтера — врага с телеграфированным рывком.
    /// Урон наносится только при столкновении во время рывка.
    /// </summary>
    public static class SprinterDefaults
    {
        public const float MaxHealth = 45f;
        public const float Armor = 0f;
        public const float MoveSpeed = 3.6f;
        public const float CollisionRadius = 0.38f;
        /// <summary>Урон при столкновении во время рывка.</summary>
        public const float ChargeDamage = 16f;
        /// <summary>Минимальная дистанция рывка: ближе спринтер отходит назад.</summary>
        public const float MinRange = 3f;
        /// <summary>Максимальная дистанция, с которой начинается рывок.</summary>
        public const float MaxRange = 7.5f;
        /// <summary>Сколько спринтер готовится к рывку.</summary>
        public const float TelegraphTime = 0.6f;
        /// <summary>Скорость рывка в мировых единицах в секунду.</summary>
        public const float DashSpeed = 12f;
        /// <summary>Длительность рывка.</summary>
        public const float DashDuration = 0.35f;
        /// <summary>Окно уязвимости после рывка.</summary>
        public const float RecoverTime = 1.1f;
        /// <summary>Пауза между рывками.</summary>
        public const float Cooldown = 3.2f;
        /// <summary>Допуск на столкновение с игроком во время рывка.</summary>
        public const float ContactPadding = 0.12f;
        public const int DangerValue = 2;
        public const int DropAmount = 1;
    }

    /// <summary>
    /// Параметры босса пятой волны: две фазы, чередование удара и снаряда.
    /// </summary>
    public static class BossDefaults
    {
        public const float MaxHealth = 700f;
        public const float Armor = 0.1f;
        public const float MoveSpeed = 2.6f;
        public const float CollisionRadius = 0.8f;
        public const float Damage = 22f;
        /// <summary>
        /// Дистанция ближнего удара без учёта радиусов участников.
        /// Уменьшена в период разработки: прежние 1.8 давали слишком большую зону поражения
        /// из-за прибавки радиусов босса и игрока.
        /// </summary>
        public const float AttackRange = 1f;
        public const float AttackCooldown = 2.2f;
        public const float ProjectileSpeed = 8f;
        public const float ProjectileLifetime = 3f;
        public const float ProjectileRadius = 0.22f;
        public const float ProjectileCooldown = 3.4f;
        public const int DangerValue = 20;

        /// <summary>Сколько Припасов выпадает из босса; Реликвии считаются отдельно.</summary>
        public const int DropAmount = 10;

        /// <summary>Номер первой фазы босса.</summary>
        public const int FirstPhase = 1;

        /// <summary>Номер второй фазы босса.</summary>
        public const int SecondPhase = 2;

        /// <summary>Доля здоровья, при которой босс переходит во вторую фазу.</summary>
        public const float PhaseThreshold = 0.5f;
        public const float Phase2MoveSpeedMultiplier = 1.35f;
        public const float Phase2DamageMultiplier = 1.3f;
        public const float Phase2CooldownMultiplier = 0.75f;
        /// <summary>Сколько снарядов летит веером во второй фазе.</summary>
        public const int Phase2FanCount = 3;
        /// <summary>Полный угол веера второй фазы в градусах.</summary>
        public const float Phase2FanSpreadDegrees = 36f;

        /// <summary>Сколько снежных зверей призывает босс при переходе во вторую фазу.</summary>
        public const int SummonCount = 2;
        /// <summary>Радиус, на котором появляются призванные звери.</summary>
        public const float SummonRadius = 1.6f;
    }

    /// <summary>Общие параметры снарядов.</summary>
    public static class ProjectileDefaults
    {
        /// <summary>Отступ точки появления снаряда от края стрелка.</summary>
        public const float SpawnOffset = 0.1f;

        /// <summary>Запас за границей арены, после которого снаряд уничтожается.</summary>
        public const float OutsideMargin = 1.5f;
    }

    /// <summary>Общие параметры ресурсов, выпадающих из врагов.</summary>
    public static class PickupDefaults
    {
        /// <summary>Стоимость одного подобранного ресурса.</summary>
        public const int Value = 1;

        /// <summary>Радиус коллайдера предмета.</summary>
        public const float CollisionRadius = 0.2f;

        /// <summary>Радиус подбора предмета игроком.</summary>
        public const float CollectRadius = 0.6f;

        /// <summary>Масштаб представления предмета.</summary>
        public const float ViewScale = 0.35f;

        /// <summary>Цвет представления Припасов.</summary>
        public static readonly Color Tint = new Color(0.42f, 0.9f, 0.55f, 1f);

        /// <summary>Цвет представления Реликвий: холодный синий, чтобы отличать от Припасов.</summary>
        public static readonly Color RelicTint = new Color(0.5f, 0.75f, 1f, 1f);

        /// <summary>Шанс, что вместе с ресурсами из врага выпадет лечебный предмет.</summary>
        public const float HealChance = 0.05f;

        /// <summary>Сколько здоровья восстанавливает лечебный предмет.</summary>
        public const float HealAmount = 15f;

        /// <summary>Масштаб представления лечебного предмета: чуть крупнее ресурса.</summary>
        public const float HealViewScale = 0.45f;

        /// <summary>Цвет представления лечебного предмета.</summary>
        public static readonly Color HealTint = new Color(0.95f, 0.32f, 0.36f, 1f);
    }

    /// <summary>
    /// Параметры показа коллайдера ближнего удара.
    /// </summary>
    public static class MeleeEffectDefaults
    {
        /// <summary>Сколько секунд виден коллайдер удара.</summary>
        public const float Duration = 0.22f;

        /// <summary>
        /// Сколько событий можно накопить, если presentation-слой не успевает их забрать.
        /// Защищает буфер от бесконечного роста в тестах и при отключённом HUD.
        /// </summary>
        public const int MaxQueued = 64;

        /// <summary>Минимальный радиус, ниже которого событие не отображается.</summary>
        public const float MinRadius = 0.05f;
    }

    /// <summary>
    /// Стартовые характеристики Берсерка для M1.
    /// </summary>
    public static class BerserkDefaults
    {
        public const float MaxHealth = 120f;
        public const float Armor = -0.1f;
        public const float Damage = 22f;
        public const float AttackRange = 2.2f;
        public const float AttackCooldown = 0.55f;
        public const float SplashRadius = 1.6f;
        public const float SplashSecondaryDamageRatio = 0.5f;
        public const float AbilityDamage = 55f;
        public const float AbilityCooldown = 8f;
        public const float AbilityRadius = 3f;
        public const float CollisionRadius = 0.45f;
    }
}
