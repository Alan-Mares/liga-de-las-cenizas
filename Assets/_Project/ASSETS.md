# Assets - Liga de las Cenizas

Los PNG de este proyecto NO se pueden subir con el conector de GitHub
de Muse, que solo acepta archivos de texto UTF-8. Los PNG están
organizados localmente en estas carpetas y en el zip
`liga-de-las-cenizas-assets.zip`. Para subirlos al repo, clona el repo
en tu PC y copia estas carpetas, o súbelos desde github.com con
Add file > Upload files.

## Inventario

### Sprites de luchadores (10 por personaje + generador .py)
- `Assets/_Project/Sprites/Kael/` - kael_idle, walk, light_attack, heavy_attack,
  special, super, block, hit, ko, victory + kael_gen.py
- `Assets/_Project/Sprites/Mira/` - mira_idle, walk, light_attack, heavy_attack,
  special, super, block, hit, ko, victory + mira_gen.py
- `Assets/_Project/Sprites/Ren/` - ren_idle, walk, light_attack, heavy_attack,
  special, super, block, hit, ko, victory + ren_gen.py

### Retratos (13)
- `Assets/_Project/Portraits/` - kael_neutral, alegre, enfadado, herido, oscuro;
  mira_neutral, alegre, enfadada, herida; ren_neutral, alegre, enfadado, herido;
  + retratos_gen.py

### Fondos (9)
- `Assets/_Project/Backgrounds/` - bg_arena_dia, bg_arena_noche,
  bg_dialogue_campamento, bg_dialogue_ciudad, bg_dialogue_ruinas,
  bg_mainmenu, bg_results, bg_teamselect, bg_worldmap

### UI (19)
- `Assets/_Project/UI/` - ui_healthbar_bg/fill, ui_powerbar_bg/fill,
  ui_ashbar_bg/fill, ui_button_normal/hover/pressed, ui_dialogue_panel,
  ui_node_battle/dialogue/locked, ui_perk_damage/defense/super,
  ui_assist_normal/pressed, ui_portrait_frame

### VFX (8 spritesheets)
- `Assets/_Project/VFX/` - vfx_impact_light/heavy/special,
  vfx_ash_aura, vfx_landing_dust, vfx_mira_projectile,
  vfx_ren_shield, vfx_team_super_aura

### Iconos (4)
- `Assets/_Project/Icons/` - icon_app, logo_game, icon_save, icon_lock
- Fuentes en `icons/fonts/` en el zip original: Press Start 2P, Bebas Neue

## Cómo subir los PNG a GitHub desde tu PC
```bash
git clone https://github.com/Alan-Mares/liga-de-las-cenizas.git
cd liga-de-las-cenizas
# copia las carpetas Sprites, Portraits, Backgrounds, UI, VFX, Icons
# dentro de Assets/_Project/
git add Assets/_Project/Sprites Assets/_Project/Portraits Assets/_Project/Backgrounds Assets/_Project/UI Assets/_Project/VFX Assets/_Project/Icons
git commit -m "Add sprites, portraits, backgrounds, UI, VFX and icons"
git push origin main
```

## Archivos de texto que SÍ están en GitHub
- Los .py generadores: kael_gen.py, mira_gen.py, ren_gen.py, retratos_gen.py
- Los scripts .cs de UI: DialogueUI, BattleHUD, MainMenuUI, MapUI
- Este inventario y `Assets/_Project/Story/CG_Scenes.md`
