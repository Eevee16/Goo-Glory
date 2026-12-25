# GooGlory Design System — Dark Fantasy Edition

Low-poly beast/boss monsters inspired by *No Rest for the Wild* aesthetic. Tokens derive from the approved red dragon palette: terracotta base, gold trim, emissive glow accents, adapted for dungeon-crawl horror.

## Palette

| Token | Hex | RGB | Use |
|-------|-----|-----|-----|
| `--gg-color-body` | `#E0521A` | 224, 82, 26 | Dragon body / torso base color — flesh wound red |
| `--gg-color-under` | `#F2944D` | 242, 148, 77 | Belly plates / underbelly — raw meat orange |
| `--gg-color-dark` | `#85290F` | 133, 41, 15 | Jaw, brow, nostrils, dark accents — dried blood brown |
| `--gg-color-gold` | `#ECB826` | 236, 184, 38 | Horns, crest, teeth, spikes, wing claw — bone gold |
| `--gg-color-wing` | `#943314` | 148, 51, 20 | Wing membrane — parchment brown |
| `--gg-color-eye-glow` | `#FFF233` | 255, 242, 51 | Eyes (emissive) — demonic yellow |
| `--gg-color-mouth-glow` | `#FF4D0D` | 255, 77, 13 | Throat interior / fire glow (emissive) — hellfire red |

## Boss/Combat accents (No Rest for the Wild style)

| Token | Hex | Use |
|-------|-----|-----|
| `--gg-color-weak-point` | `#FFE633` | Boss weak-point indicator — glowing weak spot |
| `--gg-color-volley` | `#FF8C26` | Boss projectile volley — arcane fire |
| `--gg-color-stagger` | `#7380BF` | Boss staggered state — arcane bind |
| `--gg-color-windup` | `#FFD933` | Boss attack windup — charging red |
| `--gg-color-strike` | `#FF4033` | Boss strike / chaser hit flash — instant kill |
| `--gg-color-projectile` | `#B340E6` | Spitter projectile — venom purple |

## Principles

- One monster = one builder under `Assets/_Project/Editor/`. Each reuses `GetMat`/`CreateBox` from `LowPolyDragonBuilder`.
- Colors stay in the dragon family; a new beast picks one base + one accent + one emissive.
- Emissive used only for eyes and mouth/throat — nothing else glows (No Rest rule: no accidental glows).
- Do not add monsters to the main iso sandbox; preview scenes stay isolated per user constraint.
- Dark fantasy: muted metals, organic textures, blood-accented palette. No neon, no pastel.

## Files

- `design-tokens.json` — machine-readable token set (RGB + hex).
- `design-preview.html` — self-contained HTML swatch preview (open in browser, no deps).
