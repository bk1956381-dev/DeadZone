# DeadZone Asset Credits

## Imported into the project

No third-party character, animation, vehicle, building or audio asset has been imported during Phase 7 so far. Existing town meshes and materials are project-generated Unity assets.

## Original project generated art (automation authored; Editor run pending)

- `Assets/Deadzone/Editor/DeadzoneRiggedCharacterBuilder.cs` creates original bone-weighted low-poly character meshes, a parent bone rig and Humanoid Avatar mappings, Animator Controllers and animation clips. No third-party art is used for these generated assets.
- Status: the builder compiles but has not been executed inside the Unity Editor. The generated mesh, material and animation assets do not exist yet.

## Selected free character and animation source (download pending)

- **Quaternius, Zombie Apocalypse Kit** — https://quaternius.com/packs/zombieapocalypsekit.html
- Page lists FBX, OBJ, Blend and glTF formats and CC0; it describes four playable characters, four enemies and 20 animations per character. Recommended Unity import format: FBX. Use the survivor and zombie models plus their included animations. No attribution is required under CC0, but retaining the downloaded license file is recommended.
- Status: not downloaded or imported. The free Download control requires a browser download. Import the extracted FBX files under `Assets/Deadzone/Art/Quaternius/ZombieApocalypseKit/` and include the license text. Configure character FBX files as Humanoid and animation FBX files to use the character Avatar.

## Selected free town-detail source (download pending)

- **Quaternius, Downtown City MegaKit** — https://quaternius.com/packs/downtowncitymegakit.html
- Page lists CC0 and FBX, Blend and glTF formats, modular buildings, street pieces and seven example buildings. Use FBX pieces for selected storefront/road replacement and detail only; do not replace gameplay colliders or marker locations wholesale.
- Status: not downloaded or imported. Import only selected FBX and texture files under `Assets/Deadzone/Art/Quaternius/DowntownCityMegaKit/`; retain its license text. The kit advertises an optional Unity URP source project, but no paid source purchase is needed for the listed free asset portion.

## Generated audio (local transfer pending)

- A 60-second instrumental ambient music draft was generated with OpenAI Sound for this project: quiet late-afternoon abandoned-town texture, low sustained pads, airy wind and restrained pulse; no vocals or weapon sounds.
- Status: the generation completed, but this workspace does not currently expose a local-file transfer tool for the generated WAV. It has not been imported or assigned to an AudioSource. No audio playback is claimed yet.

## Attribution and license notes

- The Quaternius pages show CC0 for the listed packs. Verify and preserve the license text included with each downloaded archive before redistribution.
- Do not add Mixamo content until its current terms are reviewed for this project's distribution needs. No Mixamo assets are used.
