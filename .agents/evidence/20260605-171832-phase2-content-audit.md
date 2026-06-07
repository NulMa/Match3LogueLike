# Phase 2 Content Audit

Generated: 2026-06-05 17:18:32 +09:00

## Enemy Pools

| Pool | Combat | Elite | Boss | Total |
|---|---:|---:|---:|---:|
| Act 2 | 7 | 2 | 1 | 10 |
| Act 3 | 7 | 2 | 1 | 10 |
| Act 2+3 | 14 | 4 | 2 | 20 |

Target: 20+ Act 2/3 enemies including bosses.
Status: PASS

## Skills

SkillData assets under Assets/_Project/ScriptableObjects/Skills: 15
SaveCatalog skill references: 15
Target: 15+ skills.
Status: PASS

## Relics

Relic assets under Assets/Resources/Relics: 40
RelicLibrary assets found: 1
Target: 30+ relics and a wired RelicLibrary for rewards/events/shops.
Status: PASS

RelicLibrary paths:
- C:\Unity\Match3LogueLike\Assets\Resources\RelicLibrary.asset

## EventData Localization

| Event Asset | TitleKey | DescriptionKey | LabelKeys | Complete |
|---|---:|---:|---:|---:|
| Assets/Resources/Events/Event_HpChoice.asset | True | True | 3/3 | True |
| Assets/Resources/Events/Event_Merchant.asset | True | True | 3/3 | True |

Status: PASS

## Summary

- This audit is static and does not prove Unity import, scene wiring, or PlayMode behavior.
- Use it to make Phase 2 content gaps reproducible before single-owner asset work.
