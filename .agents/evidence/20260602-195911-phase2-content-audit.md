# Phase 2 Content Audit

Generated: 2026-06-02 19:59:11 +09:00

## Enemy Pools

| Pool | Combat | Elite | Boss | Total |
|---|---:|---:|---:|---:|
| Act 2 | 5 | 2 | 1 | 8 |
| Act 3 | 5 | 2 | 1 | 8 |
| Act 2+3 | 10 | 4 | 2 | 16 |

Target: 20+ Act 2/3 enemies including bosses.
Status: GAP - add or explicitly defer 4 Act 2/3 entries

## Skills

SkillData assets under Assets/_Project/ScriptableObjects/Skills: 6
SaveCatalog skill references: 6
Target: 15+ skills.
Status: GAP - expand skill assets and SaveCatalog wiring

## Relics

Relic assets under Assets/Resources/Relics: 40
RelicLibrary assets found: 0
Target: 30+ relics and a wired RelicLibrary for rewards/events/shops.
Status: GAP - relic count is sufficient, but RelicLibrary asset/wiring is missing

## EventData Localization

| Event Asset | TitleKey | DescriptionKey | LabelKeys | Complete |
|---|---:|---:|---:|---:|
| Assets/Resources/Events/Event_HpChoice.asset | False | False | 0/3 | False |
| Assets/Resources/Events/Event_Merchant.asset | False | False | 0/3 | False |

Status: GAP - authored EventData assets still need serialized TitleKey, DescriptionKey, and LabelKey values or explicit literal fallback acceptance

## Summary

- This audit is static and does not prove Unity import, scene wiring, or PlayMode behavior.
- Use it to make Phase 2 content gaps reproducible before single-owner asset work.
