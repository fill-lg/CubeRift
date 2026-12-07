using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CubeRift
{
    /// <summary>Small, code-owned EN/RU catalogue for the vertical-slice UI.</summary>
    public static class Localization
    {
        public const string English = "en";
        public const string Russian = "ru";

        private static readonly Dictionary<string, string> En = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["menu.eyebrow"] = "A VOXEL ROGUELIKE",
            ["menu.tagline"] = "CLEAR THE ROOMS. CROSS THE RIFT.\nHOW DEEP CAN YOU GO?",
            ["menu.start"] = "START",
            ["menu.quit"] = "QUIT",
            ["menu.settings"] = "SETTINGS",
            ["menu.choose_hero"] = "CHOOSE YOUR HERO",
            ["menu.controls"] = "WASD - MOVE     MOUSE - CAMERA     LMB - ATTACK     RMB - ABILITY     E - SECOND SKILL\nSPACE - DODGE     Q / MMB - TARGET     ESC - PAUSE     F9 - FPS",
            ["menu.class_hint"] = "PRESS 1 / 2 / 3 OR CLICK A CLASS  -  YOUR CHOICE IS KEPT ON RESTART",

            ["pause.title"] = "PAUSED",
            ["pause.resume"] = "RESUME",
            ["pause.restart"] = "RESTART",
            ["pause.menu"] = "MENU",
            ["pause.settings"] = "SETTINGS",

            ["settings.title"] = "SETTINGS",
            ["settings.music"] = "MUSIC VOLUME",
            ["settings.sfx"] = "EFFECTS VOLUME",
            ["settings.camera_sensitivity"] = "CAMERA SENSITIVITY",
            ["settings.fps_limit"] = "FPS LIMIT",
            ["settings.fps_limit_unlimited"] = "UNLIMITED",
            ["settings.fullscreen"] = "FULLSCREEN",
            ["settings.reduced_flashes"] = "REDUCED FLASHES",
            ["settings.camera_shake"] = "CAMERA SHAKE",
            ["settings.language"] = "LANGUAGE",
            ["settings.language_toggle"] = "LANGUAGE: EN",
            ["settings.back"] = "BACK",
            ["settings.accessibility_hint"] = "REDUCED FLASHES LIMITS BRIGHT COMBAT PULSES AND BLOOM.",

            ["results.victory"] = "RIFT OPENED",
            ["results.defeat"] = "YOU FELL",
            ["results.retry"] = "PLAY AGAIN",
            ["results.menu"] = "MENU",
            ["results.time"] = "TIME",
            ["results.strikes"] = "STRIKES",
            ["results.depth"] = "DEPTH",
            ["results.rift_rank"] = "RIFT RANK",
            ["results.meta_xp"] = "META XP",
            ["results.stats"] = "{0}  LV {1}     TIME  {2:0.0}s\nSTRIKES  {3}     DEPTH  {4}\nRIFT RANK  {5}     META XP  +{6}",

            ["upgrade.title"] = "CHOOSE AN UPGRADE",
            ["upgrade.subtitle"] = "{0}  -  LEVEL {1}  -  {2} CHOICE(S) AVAILABLE",
            ["upgrade.hint"] = "PRESS 1 / 2 / 3 OR CLICK  -  THE EXIT OPENS AFTER YOUR CHOICE",
            ["upgrade.ready"] = "READY",
            ["upgrade.power.warrior.title"] = "TEMPERED BLADE",
            ["upgrade.power.archer.title"] = "DEADLY DRAW",
            ["upgrade.power.mage.title"] = "ARCANE FORCE",
            ["upgrade.power.description"] = "+18% attack damage",
            ["upgrade.vitality.title"] = "RIFT VITALITY",
            ["upgrade.vitality.description"] = "+15 maximum HP  -  heal 15 HP",
            ["upgrade.swiftness.title"] = "RIFT BOOTS",
            ["upgrade.swiftness.description"] = "+8% move speed  -  faster dodge recovery",
            ["upgrade.haste.title"] = "BATTLE RHYTHM",
            ["upgrade.haste.description"] = "10% faster attack recovery",
            ["upgrade.rift_fury.title"] = "RIFT FURY",
            ["upgrade.rift_fury.description"] = "+12% basic and ability damage",
            ["upgrade.rift_alacrity.title"] = "RIFT ALACRITY",
            ["upgrade.rift_alacrity.description"] = "12% shorter active ability cooldown",
            ["upgrade.rift_siphon.title"] = "RIFT SIPHON",
            ["upgrade.rift_siphon.description"] = "Heal 3 HP per enemy kill",
            ["upgrade.ability_mastery.warrior.title"] = "CYCLONE MASTERY",
            ["upgrade.ability_mastery.archer.title"] = "VOLLEY MASTERY",
            ["upgrade.ability_mastery.mage.title"] = "NOVA MASTERY",
            ["upgrade.ability_mastery.warrior.description"] = "+0.35 m radius  -  0.5 s faster cooldown",
            ["upgrade.ability_mastery.archer.description"] = "+2 arrows  -  0.4 s faster cooldown",
            ["upgrade.ability_mastery.mage.description"] = "+25% nova damage  -  0.6 s faster cooldown",
            ["upgrade.class_special.warrior.title"] = "WIDE ARC",
            ["upgrade.class_special.archer.title"] = "SWIFT ARROWS",
            ["upgrade.class_special.mage.title"] = "EXPANDING VOID",
            ["upgrade.class_special.warrior.description"] = "+0.20 m sword strike radius",
            ["upgrade.class_special.archer.description"] = "+20% arrow speed  -  +2 m range",
            ["upgrade.class_special.mage.description"] = "+0.45 m arcane blast radius",

            ["relic.title"] = "CHOOSE A RELIC",
            ["relic.subtitle"] = "ONE RELIC. ITS EFFECT LASTS FOR THIS RUN.",
            ["relic.hint"] = "PRESS 1 / 2 / 3 OR CLICK A RELIC",
            ["relic.choose"] = "CHOOSE",
            ["relic.skip"] = "SKIP",
            ["relic.replacement"] = "THE CHOSEN RELIC REPLACES: {0}",
            ["relic.rift_amplifier.title"] = "RIFT AMPLIFIER",
            ["relic.rift_amplifier.description"] = "+20% RMB ability damage",
            ["relic.warden_heart.title"] = "WARDEN HEART",
            ["relic.warden_heart.description"] = "+12% base maximum HP  -  heal the HP gained",
            ["relic.windstep_prism.title"] = "WINDSTEP PRISM",
            ["relic.windstep_prism.description"] = "+10% movement speed",
            ["relic.rift_reach.title"] = "RIFT REACH",
            ["relic.rift_reach.description"] = "+0.35 m RMB ability radius",
            ["relic.rift_reach.archer.title"] = "SPLIT VOLLEY",
            ["relic.rift_reach.archer.description"] = "+2 FAN VOLLEY arrows",
            ["relic.bloodedge_cube.title"] = "BLOODEDGE CUBE",
            ["relic.bloodedge_cube.description"] = "+8% basic, RMB and E damage",

            ["route.title"] = "CHOOSE YOUR ROUTE",
            ["route.subtitle"] = "THE NEXT ROOM DEPENDS ON YOUR CHOICE.",
            ["route.hint"] = "PRESS 1 / 2 / 3 OR CLICK A ROUTE",
            ["route.battle.title"] = "RIFT PATH",
            ["route.battle.description"] = "A standard enemy squad in the next room.",
            ["route.battle.reward"] = "STANDARD XP  -  +15 HP ON ENTRY",
            ["route.elite.title"] = "ELITE HUNT",
            ["route.elite.description"] = "Two additional enemies. Every opponent is elite; a final-room boss gains 25% HP.",
            ["route.elite.reward"] = "+60% XP  -  HIGH RISK",
            ["route.recovery.title"] = "SANCTUARY",
            ["route.recovery.description"] = "One weakened enemy, or a 15% weaker boss. Restore 30% maximum HP now.",
            ["route.recovery.reward"] = "-40% XP  -  RECOVER",
            ["route.recovery.recharge"] = "SPENT  -  RECHARGES AFTER BOSS",
            ["route.recovery.used_glyph"] = "USED",

            ["hud.dodge_ready"] = "SPACE  DODGE READY",
            ["hud.dodge_cooldown"] = "DODGE  {0:0.0}s",
            ["hud.ability_ready"] = "{0}  {1} READY",
            ["hud.ability_cooldown"] = "{0}  {1}  {2:0.0}s",
            ["hud.hero"] = "{0}  -  LV {1}  -  R{2}",
            ["hud.xp"] = "XP  {0} / {1}",
            ["hud.room"] = "{0}  -  LOCATION {1}  -  ROOM {2}/{3}",
            ["hud.enemies"] = "ENEMIES  {0}",
            ["hud.objective_level_up"] = "LEVEL UP  -  CHOOSE ONE UPGRADE",
            ["hud.objective_rift_open"] = "RIFT OPEN  -  ENTER THE PORTAL",
            ["hud.objective_exit_open"] = "EXIT OPEN  -  REACH THE GATE",
            ["hud.objective_next_dimension"] = "ENTERING THE NEXT DIMENSION...",
            ["hud.objective_next_room"] = "ENTERING THE NEXT ROOM...",

            ["class.warrior.name"] = "WARRIOR",
            ["class.archer.name"] = "ARCHER",
            ["class.mage.name"] = "MAGE",
            ["class.warrior.description"] = "WARRIOR  -  120 HP  -  SWORD  -  CLOSE COMBAT\nDurable melee fighter with a fast dodge and wide strikes.\nRMB  WHIRLWIND  -  E  SHIELD CHARGE: damaging gap closer.",
            ["class.archer.description"] = "ARCHER  -  90 HP  -  FAST ARROWS  -  LONG RANGE\nKeep moving and pick off targets before they get close.\nRMB  FAN VOLLEY: spread  -  E  ARROW RAIN: targeted area burst.",
            ["class.mage.description"] = "MAGE  -  85 HP  -  ARCANE BLAST  -  AREA DAMAGE\nSlow, powerful projectiles damage clustered enemies.\nRMB  RIFT NOVA: area blast  -  E  RIFT CHAIN: four targets.",

            ["hud.objective_relic"] = "BOSS DEFEATED  -  CHOOSE ONE RELIC",
            ["hud.objective_route"] = "CHOOSE THE NEXT ROOM ROUTE",
            ["relic.active_count"] = "BOSS REWARD  -  {0}/{1} RELICS ACTIVE",
            ["relic.run_relic"] = "RUN RELIC",
            ["relic.max_active"] = "PRESS 1, 2 OR 3  -  MAXIMUM TWO ACTIVE RELICS",
            ["ability.warrior.primary"] = "WHIRLWIND",
            ["ability.warrior.secondary"] = "SHIELD CHARGE",
            ["ability.archer.primary"] = "FAN VOLLEY",
            ["ability.archer.secondary"] = "ARROW RAIN",
            ["ability.mage.primary"] = "RIFT NOVA",
            ["ability.mage.secondary"] = "RIFT CHAIN",
            ["meta.progress"] = "RIFT RANK {0}  -  {1} / {2} META XP",
            ["meta.max_progress"] = "RIFT RANK {0}  -  MAX RANK",
            ["meta.unlocked"] = "UNLOCKED  -  {0}",
            ["meta.next"] = "NEXT  -  {0}",
            ["meta.no_perks"] = "NO PERMANENT PERKS YET",
            ["meta.all_perks"] = "ALL 4 PERKS  -  {0}",
            ["meta.perk_summary"] = "{0}  -  {1}",
            ["meta.max_reached"] = "MAX RANK REACHED",
            ["meta.rank_next"] = "RANK {0}  -  {1}: {2}",
            ["meta.perk.2.warrior.name"] = "TEMPERED EDGE",
            ["meta.perk.2.archer.name"] = "KEEN ARROWS",
            ["meta.perk.2.mage.name"] = "RIFT ATTUNEMENT",
            ["meta.perk.2.description"] = "+8% BASIC AND ABILITY DAMAGE",
            ["meta.perk.3.warrior.name"] = "BULWARK",
            ["meta.perk.3.archer.name"] = "LONGSHOT",
            ["meta.perk.3.mage.name"] = "DEEP RESERVES",
            ["meta.perk.3.warrior.description"] = "+15 MAXIMUM HP",
            ["meta.perk.3.archer.description"] = "+2 M ATTACK RANGE",
            ["meta.perk.3.mage.description"] = "+12 MAXIMUM HP",
            ["meta.perk.4.warrior.name"] = "WHIRLWIND CORE",
            ["meta.perk.4.archer.name"] = "VOLLEY CORE",
            ["meta.perk.4.mage.name"] = "NOVA CORE",
            ["meta.perk.4.warrior.description"] = "-0.4 S ABILITY COOLDOWN",
            ["meta.perk.4.archer.description"] = "-0.35 S ABILITY COOLDOWN",
            ["meta.perk.4.mage.description"] = "-0.5 S ABILITY COOLDOWN",
            ["meta.perk.5.warrior.name"] = "WARPATH",
            ["meta.perk.5.archer.name"] = "WINDRUNNER",
            ["meta.perk.5.mage.name"] = "RIFTWALKER",
            ["meta.perk.5.description"] = "+5% MOVEMENT SPEED",

            ["boss.name"] = "RIFT WARDEN",
            ["boss.phase"] = "PHASE {0} / 3",
            ["relic.glyph.hp"] = "+HP",
            ["relic.glyph.speed"] = "SPEED",
            ["relic.glyph.damage"] = "DMG",
            ["relic.glyph.ability_plus"] = "RMB+",
            ["relic.glyph.ability"] = "RMB",
            ["dimension.overworld"] = "OVERWORLD",
            ["dimension.nether"] = "NETHER",
            ["dimension.end"] = "END"
        };

        private static readonly Dictionary<string, string> Ru = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["menu.eyebrow"] = "ВОКСЕЛЬНЫЙ РОГАЛИК",
            ["menu.tagline"] = "ЗАЧИЩАЙ КОМНАТЫ. ПЕРЕХОДИ СКВОЗЬ РАЗЛОМ.\nКАК ГЛУБОКО ТЫ СМОЖЕШЬ ЗАЙТИ?",
            ["menu.start"] = "НАЧАТЬ",
            ["menu.quit"] = "ВЫЙТИ",
            ["menu.settings"] = "НАСТРОЙКИ",
            ["menu.choose_hero"] = "ВЫБЕРИ ГЕРОЯ",
            ["menu.controls"] = "WASD — ДВИЖЕНИЕ     МЫШЬ — КАМЕРА     ЛКМ — АТАКА     ПКМ — СПОСОБНОСТЬ     E — ВТОРОЙ НАВЫК\nSPACE — РЫВОК     Q / СКМ — ЦЕЛЬ     ESC — ПАУЗА     F9 — FPS",
            ["menu.class_hint"] = "НАЖМИ 1 / 2 / 3 ИЛИ ВЫБЕРИ КЛАСС МЫШЬЮ  —  ВЫБОР СОХРАНЯЕТСЯ ПРИ ПЕРЕЗАПУСКЕ",

            ["pause.title"] = "ПАУЗА",
            ["pause.resume"] = "ПРОДОЛЖИТЬ",
            ["pause.restart"] = "ЗАНОВО",
            ["pause.menu"] = "МЕНЮ",
            ["pause.settings"] = "НАСТРОЙКИ",

            ["settings.title"] = "НАСТРОЙКИ",
            ["settings.music"] = "ГРОМКОСТЬ МУЗЫКИ",
            ["settings.sfx"] = "ГРОМКОСТЬ ЭФФЕКТОВ",
            ["settings.camera_sensitivity"] = "ЧУВСТВИТЕЛЬНОСТЬ КАМЕРЫ",
            ["settings.fps_limit"] = "ЛИМИТ FPS",
            ["settings.fps_limit_unlimited"] = "БЕЗ ОГРАНИЧЕНИЯ",
            ["settings.fullscreen"] = "ПОЛНОЭКРАННЫЙ РЕЖИМ",
            ["settings.reduced_flashes"] = "МЕНЬШЕ ВСПЫШЕК",
            ["settings.camera_shake"] = "ТРЯСКА КАМЕРЫ",
            ["settings.language"] = "ЯЗЫК",
            ["settings.language_toggle"] = "ЯЗЫК: RU",
            ["settings.back"] = "НАЗАД",
            ["settings.accessibility_hint"] = "РЕЖИМ МЕНЬШЕ ВСПЫШЕК ОГРАНИЧИВАЕТ ЯРКИЕ БОЕВЫЕ ИМПУЛЬСЫ И СВЕЧЕНИЕ.",

            ["results.victory"] = "РАЗЛОМ ОТКРЫТ",
            ["results.defeat"] = "ТЫ ПАЛ",
            ["results.retry"] = "СЫГРАТЬ СНОВА",
            ["results.menu"] = "МЕНЮ",
            ["results.time"] = "ВРЕМЯ",
            ["results.strikes"] = "УДАРЫ",
            ["results.depth"] = "ГЛУБИНА",
            ["results.rift_rank"] = "РАНГ РАЗЛОМА",
            ["results.meta_xp"] = "МЕТА-ОПЫТ",
            ["results.stats"] = "{0}  УР. {1}     ВРЕМЯ  {2:0.0} с\nУДАРЫ  {3}     ГЛУБИНА  {4}\nРАНГ РАЗЛОМА  {5}     МЕТА-ОПЫТ  +{6}",

            ["upgrade.title"] = "ВЫБЕРИ УЛУЧШЕНИЕ",
            ["upgrade.subtitle"] = "{0}  —  УРОВЕНЬ {1}  —  ДОСТУПНО ВЫБОРОВ: {2}",
            ["upgrade.hint"] = "НАЖМИ 1 / 2 / 3 ИЛИ ВЫБЕРИ МЫШЬЮ  —  ВЫХОД ОТКРОЕТСЯ ПОСЛЕ ВЫБОРА",
            ["upgrade.ready"] = "ГОТОВО",
            ["upgrade.power.warrior.title"] = "ЗАКАЛЁННЫЙ КЛИНОК",
            ["upgrade.power.archer.title"] = "СМЕРТОНОСНЫЙ НАТЯГ",
            ["upgrade.power.mage.title"] = "МАГИЧЕСКАЯ СИЛА",
            ["upgrade.power.description"] = "+18% к урону атаки",
            ["upgrade.vitality.title"] = "ЖИВОТВОРНЫЙ РАЗЛОМ",
            ["upgrade.vitality.description"] = "+15 к макс. HP  —  лечение на 15 HP",
            ["upgrade.swiftness.title"] = "САПОГИ РАЗЛОМА",
            ["upgrade.swiftness.description"] = "+8% к скорости  —  быстрее восстановление рывка",
            ["upgrade.haste.title"] = "БОЕВОЙ РИТМ",
            ["upgrade.haste.description"] = "Восстановление атаки на 10% быстрее",
            ["upgrade.rift_fury.title"] = "ЯРОСТЬ РАЗЛОМА",
            ["upgrade.rift_fury.description"] = "+12% к урону атак и способностей",
            ["upgrade.rift_alacrity.title"] = "СТРЕМИТЕЛЬНОСТЬ РАЗЛОМА",
            ["upgrade.rift_alacrity.description"] = "Перезарядка активной способности на 12% короче",
            ["upgrade.rift_siphon.title"] = "ПОГЛОЩЕНИЕ РАЗЛОМА",
            ["upgrade.rift_siphon.description"] = "Лечение на 3 HP за убийство врага",
            ["upgrade.ability_mastery.warrior.title"] = "МАСТЕРСТВО ЦИКЛОНА",
            ["upgrade.ability_mastery.archer.title"] = "МАСТЕРСТВО ЗАЛПА",
            ["upgrade.ability_mastery.mage.title"] = "МАСТЕРСТВО НОВЫ",
            ["upgrade.ability_mastery.warrior.description"] = "+0,35 м к радиусу  —  перезарядка на 0,5 с быстрее",
            ["upgrade.ability_mastery.archer.description"] = "+2 стрелы  —  перезарядка на 0,4 с быстрее",
            ["upgrade.ability_mastery.mage.description"] = "+25% к урону новы  —  перезарядка на 0,6 с быстрее",
            ["upgrade.class_special.warrior.title"] = "ШИРОКАЯ ДУГА",
            ["upgrade.class_special.archer.title"] = "БЫСТРЫЕ СТРЕЛЫ",
            ["upgrade.class_special.mage.title"] = "РАСШИРЯЮЩАЯСЯ ПУСТОТА",
            ["upgrade.class_special.warrior.description"] = "+0,20 м к радиусу удара мечом",
            ["upgrade.class_special.archer.description"] = "+20% к скорости стрел  —  +2 м к дальности",
            ["upgrade.class_special.mage.description"] = "+0,45 м к радиусу магического взрыва",

            ["relic.title"] = "ВЫБЕРИ РЕЛИКВИЮ",
            ["relic.subtitle"] = "ОДНА РЕЛИКВИЯ. ЕЁ ЭФФЕКТ ДЕЙСТВУЕТ ДО КОНЦА ЗАБЕГА.",
            ["relic.hint"] = "НАЖМИ 1 / 2 / 3 ИЛИ ВЫБЕРИ РЕЛИКВИЮ МЫШЬЮ",
            ["relic.choose"] = "ВЫБРАТЬ",
            ["relic.skip"] = "ПРОПУСТИТЬ",
            ["relic.replacement"] = "ВЫБРАННАЯ РЕЛИКВИЯ ЗАМЕНИТ: {0}",
            ["relic.rift_amplifier.title"] = "УСИЛИТЕЛЬ РАЗЛОМА",
            ["relic.rift_amplifier.description"] = "+20% к урону способности ПКМ",
            ["relic.warden_heart.title"] = "СЕРДЦЕ СТРАЖА",
            ["relic.warden_heart.description"] = "+12% к базовому максимуму HP  —  лечение на прибавку HP",
            ["relic.windstep_prism.title"] = "ПРИЗМА ВЕТРЕНОГО ШАГА",
            ["relic.windstep_prism.description"] = "+10% к скорости передвижения",
            ["relic.rift_reach.title"] = "ДАЛЬНОСТЬ РАЗЛОМА",
            ["relic.rift_reach.description"] = "+0,35 м к радиусу способности ПКМ",
            ["relic.rift_reach.archer.title"] = "РАЗДЕЛЁННЫЙ ЗАЛП",
            ["relic.rift_reach.archer.description"] = "+2 стрелы ВЕЕРНОГО ЗАЛПА",
            ["relic.bloodedge_cube.title"] = "КУБ КРОВАВОГО ЛЕЗВИЯ",
            ["relic.bloodedge_cube.description"] = "+8% к урону обычных атак, ПКМ и E",

            ["route.title"] = "ВЫБЕРИ МАРШРУТ",
            ["route.subtitle"] = "ОТ ТВОЕГО ВЫБОРА ЗАВИСИТ СЛЕДУЮЩАЯ КОМНАТА.",
            ["route.hint"] = "НАЖМИ 1 / 2 / 3 ИЛИ ВЫБЕРИ МАРШРУТ МЫШЬЮ",
            ["route.battle.title"] = "ПУТЬ РАЗЛОМА",
            ["route.battle.description"] = "Обычный отряд противников в следующей комнате.",
            ["route.battle.reward"] = "ОБЫЧНЫЙ ОПЫТ  —  +15 HP ПРИ ВХОДЕ",
            ["route.elite.title"] = "ОХОТА НА ЭЛИТУ",
            ["route.elite.description"] = "Два дополнительных врага. Все противники элитные; босс последней комнаты получает +25% HP.",
            ["route.elite.reward"] = "+60% ОПЫТА  —  ВЫСОКИЙ РИСК",
            ["route.recovery.title"] = "УБЕЖИЩЕ",
            ["route.recovery.description"] = "Один ослабленный враг или босс на 15% слабее. Сразу восстанавливает 30% макс. HP.",
            ["route.recovery.reward"] = "-40% ОПЫТА  —  ВОССТАНОВЛЕНИЕ",
            ["route.recovery.recharge"] = "ИСПОЛЬЗОВАНО  —  ЗАРЯД ПОСЛЕ БОССА",
            ["route.recovery.used_glyph"] = "ПУСТО",

            ["hud.dodge_ready"] = "SPACE  РЫВОК ГОТОВ",
            ["hud.dodge_cooldown"] = "РЫВОК  {0:0.0} с",
            ["hud.ability_ready"] = "{0}  {1} ГОТОВО",
            ["hud.ability_cooldown"] = "{0}  {1}  {2:0.0} с",
            ["hud.hero"] = "{0}  —  УР. {1}  —  R{2}",
            ["hud.xp"] = "ОПЫТ  {0} / {1}",
            ["hud.room"] = "{0}  —  ЛОКАЦИЯ {1}  —  КОМНАТА {2}/{3}",
            ["hud.enemies"] = "ВРАГИ  {0}",
            ["hud.objective_level_up"] = "НОВЫЙ УРОВЕНЬ  —  ВЫБЕРИ УЛУЧШЕНИЕ",
            ["hud.objective_rift_open"] = "РАЗЛОМ ОТКРЫТ  —  ВОЙДИ В ПОРТАЛ",
            ["hud.objective_exit_open"] = "ВЫХОД ОТКРЫТ  —  ДОБЕРИСЬ ДО ВРАТ",
            ["hud.objective_next_dimension"] = "ПЕРЕХОД В СЛЕДУЮЩЕЕ ИЗМЕРЕНИЕ...",
            ["hud.objective_next_room"] = "ПЕРЕХОД В СЛЕДУЮЩУЮ КОМНАТУ...",

            ["class.warrior.name"] = "ВОИН",
            ["class.archer.name"] = "ЛУЧНИК",
            ["class.mage.name"] = "МАГ",
            ["class.warrior.description"] = "ВОИН  —  120 HP  —  МЕЧ  —  БЛИЖНИЙ БОЙ\nВыносливый боец с быстрым рывком и широкими ударами.\nПКМ  ВИХРЬ  —  E  РЫВОК СО ЩИТОМ: сближение с уроном.",
            ["class.archer.description"] = "ЛУЧНИК  —  90 HP  —  БЫСТРЫЕ СТРЕЛЫ  —  ДАЛЬНИЙ БОЙ\nДвигайся и поражай цели до их сближения.\nПКМ  ВЕЕРНЫЙ ЗАЛП  —  E  СТРЕЛЬНЫЙ ДОЖДЬ: удар по области.",
            ["class.mage.description"] = "МАГ  —  85 HP  —  МАГИЧЕСКИЙ ВЗРЫВ  —  УРОН ПО ОБЛАСТИ\nМедленные мощные снаряды поражают группы врагов.\nПКМ  НОВА РАЗЛОМА  —  E  ЦЕПЬ РАЗЛОМА: четыре цели.",

            ["hud.objective_relic"] = "БОСС ПОВЕРЖЕН  —  ВЫБЕРИ РЕЛИКВИЮ",
            ["hud.objective_route"] = "ВЫБЕРИ МАРШРУТ СЛЕДУЮЩЕЙ КОМНАТЫ",
            ["relic.active_count"] = "НАГРАДА БОССА  —  АКТИВНО РЕЛИКВИЙ: {0}/{1}",
            ["relic.run_relic"] = "РЕЛИКВИЯ ЗАБЕГА",
            ["relic.max_active"] = "НАЖМИ 1, 2 ИЛИ 3  —  НЕ БОЛЬШЕ ДВУХ АКТИВНЫХ РЕЛИКВИЙ",
            ["ability.warrior.primary"] = "ВИХРЬ",
            ["ability.warrior.secondary"] = "РЫВОК СО ЩИТОМ",
            ["ability.archer.primary"] = "ВЕЕРНЫЙ ЗАЛП",
            ["ability.archer.secondary"] = "СТРЕЛЬНЫЙ ДОЖДЬ",
            ["ability.mage.primary"] = "НОВА РАЗЛОМА",
            ["ability.mage.secondary"] = "ЦЕПЬ РАЗЛОМА",
            ["meta.progress"] = "РАНГ РАЗЛОМА {0}  —  {1} / {2} МЕТА-ОПЫТА",
            ["meta.max_progress"] = "РАНГ РАЗЛОМА {0}  —  МАКС. РАНГ",
            ["meta.unlocked"] = "ОТКРЫТО  —  {0}",
            ["meta.next"] = "ДАЛЕЕ  —  {0}",
            ["meta.no_perks"] = "ПОСТОЯННЫХ БОНУСОВ ПОКА НЕТ",
            ["meta.all_perks"] = "ВСЕ 4 БОНУСА  —  {0}",
            ["meta.perk_summary"] = "{0}  —  {1}",
            ["meta.max_reached"] = "ДОСТИГНУТ МАКС. РАНГ",
            ["meta.rank_next"] = "РАНГ {0}  —  {1}: {2}",
            ["meta.perk.2.warrior.name"] = "ЗАКАЛЁННОЕ ЛЕЗВИЕ",
            ["meta.perk.2.archer.name"] = "ОСТРЫЕ СТРЕЛЫ",
            ["meta.perk.2.mage.name"] = "НАСТРОЙКА РАЗЛОМА",
            ["meta.perk.2.description"] = "+8% К УРОНУ АТАК И СПОСОБНОСТЕЙ",
            ["meta.perk.3.warrior.name"] = "БАСТИОН",
            ["meta.perk.3.archer.name"] = "ДАЛЬНИЙ ВЫСТРЕЛ",
            ["meta.perk.3.mage.name"] = "ГЛУБОКИЕ РЕЗЕРВЫ",
            ["meta.perk.3.warrior.description"] = "+15 К МАКС. HP",
            ["meta.perk.3.archer.description"] = "+2 М К ДАЛЬНОСТИ АТАКИ",
            ["meta.perk.3.mage.description"] = "+12 К МАКС. HP",
            ["meta.perk.4.warrior.name"] = "ЯДРО ВИХРЯ",
            ["meta.perk.4.archer.name"] = "ЯДРО ЗАЛПА",
            ["meta.perk.4.mage.name"] = "ЯДРО НОВЫ",
            ["meta.perk.4.warrior.description"] = "-0,4 С К ПЕРЕЗАРЯДКЕ СПОСОБНОСТИ",
            ["meta.perk.4.archer.description"] = "-0,35 С К ПЕРЕЗАРЯДКЕ СПОСОБНОСТИ",
            ["meta.perk.4.mage.description"] = "-0,5 С К ПЕРЕЗАРЯДКЕ СПОСОБНОСТИ",
            ["meta.perk.5.warrior.name"] = "БОЕВОЙ ПУТЬ",
            ["meta.perk.5.archer.name"] = "БЕГУЩИЙ ПО ВЕТРУ",
            ["meta.perk.5.mage.name"] = "СТРАННИК РАЗЛОМА",
            ["meta.perk.5.description"] = "+5% К СКОРОСТИ ПЕРЕДВИЖЕНИЯ",

            ["boss.name"] = "СТРАЖ РАЗЛОМА",
            ["boss.phase"] = "ФАЗА {0} / 3",
            ["relic.glyph.hp"] = "+HP",
            ["relic.glyph.speed"] = "СКОР",
            ["relic.glyph.damage"] = "УРОН",
            ["relic.glyph.ability_plus"] = "ПКМ+",
            ["relic.glyph.ability"] = "ПКМ",
            ["dimension.overworld"] = "ВЕРХНИЙ МИР",
            ["dimension.nether"] = "НИЖНИЙ МИР",
            ["dimension.end"] = "КРАЙ"
        };

        public static string CurrentLanguage { get; private set; } = English;
        public static event Action Changed;

        public static string NormalizeLanguage(string language) =>
            string.Equals(language, Russian, StringComparison.OrdinalIgnoreCase) ? Russian : English;

        public static void SetLanguage(string language) => GameSettings.SetLanguage(NormalizeLanguage(language));

        internal static void SetLanguageFromSettings(string language)
        {
            string normalized = NormalizeLanguage(language);
            if (CurrentLanguage == normalized) return;
            CurrentLanguage = normalized;
            Debug.Log($"LANGUAGE CHANGED: language={CurrentLanguage}");
            Changed?.Invoke();
        }

        public static string T(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            Dictionary<string, string> selected = CurrentLanguage == Russian ? Ru : En;
            if (selected.TryGetValue(key, out string value)) return value;
            if (En.TryGetValue(key, out string fallback)) return fallback;
            return key;
        }

        public static string T(string key, params object[] arguments)
        {
            string format = T(key);
            if (arguments == null || arguments.Length == 0) return format;
            try { return string.Format(CultureInfo.CurrentCulture, format, arguments); }
            catch (FormatException)
            {
                Debug.LogWarning($"LOCALIZATION FORMAT ERROR: key={key} language={CurrentLanguage}");
                return format;
            }
        }

        public static bool HasKey(string key) => En.ContainsKey(key);
    }
}
