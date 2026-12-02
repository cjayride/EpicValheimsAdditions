# Changelog

## 3.0.0

- **Major version:** first release where Mistlands boss altar summoning and Jotunn visuals are
  treated as fully working in playtesting. Earlier 2.2.x builds could fail altar spawn or show a
  pinched “fisheye” Jotunn body.
- Jotunn material pass (mesh UV tiling + 0.92× / 0.94× relax) with Valheim-safe creature shaders.
- Boss altar `m_bossPrefab` bindings and spawn safety for Svartalfar Queen, Hel Demon, and Jotunn.

## 2.2.23

- Jotunn UV relax toned down (0.92× / 0.94×) so the body stays closer to the authored EVA look.

## 2.2.22

- Jotunn body albedo uses the **mesh-authored UV tiling** (not Yagluth overrides) with a
  slight relax (0.75× / 0.85×) so the giant skin reads less pinched when viewed head-on.
- Flatten pass still clones the Yagluth creature template, then zeros rim/spec/bumps.

## 2.2.21

- **Jotunn** body skin is always rebuilt (not only when the EVA shader is broken), using
  Yagluth-scale albedo UVs and a fresh creature material with rim/spec/emission zeroed.

## 2.2.20

- Jotunn no longer copies Standard bump/cube maps onto the Valheim shader (that read as a
  fisheye bulge on the giant mesh). Albedo only, gloss/fresnel/normals flattened.

## 2.2.19

- EVA boss body materials clone a vanilla humanoid template (Goblin/Draugr) and copy texture
  tiling/offset. **Jotunn** uses a Troll/Yagluth template so the giant mesh is less squeezed.

## 2.2.18

- Queen / Hel Demon / Jotunn body meshes are visible again: skinned meshes use cloned Valheim
  creature materials (textures copied) instead of staying disabled. Particles and extra lights
  stay off so the spawn crash does not return.

## 2.2.17

- Stop swapping EVA boss shaders (that still crashed on `spawn SvartalfarQueen` in 2.2.14).
- Disable skinned meshes, particles, lights, and broken-shader renderers on Queen / Hel Demon /
  Jotunn **before** Awake so Unity never draws the old materials. The boss may look invisible
  or simplified; that is intentional until spawn is stable.

## 2.2.16

- Stricter EVA boss material fix: replace any unsupported or non-Valheim shader (not only
  `Standard`), strip Magica Cloth components, and mark boss flag before default gear loads.
- Re-sanitize Eva bosses on `Character.Awake` and `Humanoid.Start` so `spawn SvartalfarQueen`
  gets the same fixes as altar summons.
- Console-spawned altars without `ZNetView` no longer NRE on `InitiateSpawnBoss`; they spawn
  locally for testing.

## 2.2.15

- Console- or debug-spawned EVA boss altars re-bind `m_bossPrefab` and `m_bossItem` on each
  `OfferingBowl` instance (hover could show the effigy while hotbar Use did nothing).
- If the Queen altar uses item stands, a hint is shown when hotbar Use is wrong: place on stands,
  then press E.

## 2.2.14

- Svartalfar Queen (and other EVA bosses) no longer use broken `Standard` / missing shaders or
  legacy Unity Cloth, which could Unity-crash on summon or when walking into render range.
- Queen / Hel Demon / Jotunn altars re-bind `m_bossPrefab` at load and skip spawn if it is still
  missing. Altar solid-clearing overlap (null collider buffer) is disabled on those bowls.
- Nested attack assets (`SvarTentaRoot_attack`, `projectile_meteor_blazing`) are resolved from the
  parent boss prefab when they are not top-level bundle objects, so startup no longer warns.

## 2.2.13

- Altar hover offering line uses Unity rich text (`<color=yellow>…</color>`) so the text no longer
  shows leftover `[]` and `[/color]` markup.

## 2.2.12

- EVA boss altars (Svartalfar Queen, Hel Demon, Jotunn) show the required offering and count on hover.
- Golden miniboss altar hover uses the same `Offer: N× item` format.

## 2.2.11

- Golden miniboss aura is dimmed (`GoldenAuraIntensity`, default `0.35`; `1` is original brightness).
- Golden altar trophy costs are configurable. Defaults: Greydwarf **10**, Troll **6**, Wraith **8**
  (prefab value was 4). Existing worlds pick up the new counts on altar load.
- Golden miniboss altars show required trophy count on hover (e.g. `8× Wraith trophy`).

## 2.2.10

- Compatibility check against Valheim 1.0.21 (Steam build 26249040).
- Load-time and FPS-oriented cleanup: narrower Harmony patching, cached asset-name lookup,
  skip unused creature prefabs, coroutine RPC registration, cheaper golden-altar cooldown checks.

## 2.2.7

- `EVA_cleanup` and `EVA_upgrade` run on dedicated servers when an admin uses the in-game console while connected (RPC to server).

## 2.2.6

- Restored optional EVA biome creatures with config toggles (default **on**): `DeepNorthCreatures`, `AshlandsCreatures`, `OceanCreatures`.
- Spawns match original EVA rates (chance, caps, intervals). Draugr Mariner still requires the `Killed_Jotunn` world key.
- `EVA_cleanup confirm` removes creature instances when their toggle is off.

## 2.2.5

- Startup log uses the real plugin version.
- Missing nested attack prefabs are treated as optional (no crash).
- Black Forge summon recipes use the `blackforge` station prefab (`YmirsSoulEssence`, `FenrirsHeart`).
- Galdr table summon uses `piece_magetable` (`CursedEffigy`).

## 2.2.3 / 2.2.4

- Boss HP tuned for 3–4 player groups (Queen 24k, Hel Demon 45k, Jotunn 100k).
- Deep North is the hardest EVA boss; Ashlands sits between Mistlands and Deep North.

## 2.2.2

- Golden miniboss coin payouts raised for a ~120 minute altar cooldown (per player).

## 2.2.1

- Golden miniboss altar cooldown after a kill (`GoldenMinibossCooldownMinutes`, default 120).
- Auto-migrate boss JSON when Jotunn HP is inflated or biome difficulty order is wrong.

## 2.2.0

- Valheim 1.0 / Jotunn 2.30 rebuild.
- Keeps only the three EVA bosses, three golden minibosses, altars, and vegvisirs.
- Removes EVA weapons, ores, vegetation, extra creatures, and vanilla biome overwrites.
- Vanilla late-game summon recipes.
- `EVA_cleanup confirm` and `EVA_upgrade` (Upgrade World, if installed).
