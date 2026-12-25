# DeadZone Asset Credits

## Imported assets

No third-party character, animation, town-detail or audio asset is imported yet. The project currently has an original generated low-poly survivor and base zombie, with generated animation assets. Their appearance and animation are not verified in Play Mode.

## Character and animation import instructions

- **Quaternius, Zombie Apocalypse Kit** - [official pack page](https://quaternius.com/packs/zombieapocalypsekit.html)
- The official page lists FBX, OBJ, glTF and Blend, CC0, four playable characters, four enemies and 20 animations per character. Use the free download and retain its included license text. No attribution is required under CC0.
- Manual import: download and extract the archive; create `Assets/Deadzone/Art/Quaternius/ZombieApocalypseKit/`; copy the survivor and zombie FBX files, textures and license text there. Select each character FBX in Unity, set **Rig > Animation Type** to **Humanoid**, set **Avatar Definition** to **Create From This Model**, then click **Apply**. For animation FBX files, use **Humanoid**, choose **Copy From Other Avatar**, assign the matching character Avatar and click **Apply**.
- Add each imported visual model as a child of the existing Player/Zombie gameplay prefab root. Keep its controller, NavMeshAgent, collider and damage components on the root. Inspect the archive's FBX names before wiring exact prefab references.
- Status: not downloaded or imported. The generated low-poly rigs are temporary. Running the procedural builder again replaces those model children.

## Town-detail import instructions

- **Quaternius, Downtown City MegaKit** - [official pack page](https://quaternius.com/packs/downtowncitymegakit.html)
- The official page lists FBX, Blend and glTF and CC0. It says only a portion of the pack is free; use the free portion unless a separate purchase is authorized.
- Manual import: download the free portion, extract it, create `Assets/Deadzone/Art/Quaternius/DowntownCityMegaKit/`, then copy selected FBX files, required textures and included license text there. Select each environment FBX and use **Materials > Extract Textures** if Unity did not import textures beside it. Place only static props or facade details; keep the existing gameplay colliders, roads, NavMesh and marker locations. Review each mesh in Scene and Game views before replacing anything.
- Status: not downloaded or imported. Review the imported models and placement before counting this as a visual improvement.

## Generated audio

- A 60-second instrumental ambient music draft was generated with OpenAI Sound for this project.
- Status: this workspace does not expose a local-file transfer tool for its WAV. It has not been imported or assigned to an AudioSource. No audible playback is claimed. AudioManager's gameplay hooks remain silent until local clips are imported and assigned.

## License notes

- Preserve the license text from each downloaded archive. Quaternius' [FAQ](https://quaternius.com/faq) says license details are listed on each pack page and included as a text file in downloads.
- Do not add Mixamo content until its current terms are reviewed. No Mixamo assets are used.
