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

- OpenAI Sound generated a 20-second original abandoned-town ambience clip for the project.
- Status: the generated file could not be transferred into the project because the local environment could not resolve the signed download host. No audio clip is imported or assigned yet. AudioManager has playback hooks and saved-volume controls, but playback is not verified until clips are imported.

## Current Quaternius download steps

- Zombie Apocalypse Kit: open the [official Quaternius pack page](https://quaternius.com/packs/zombieapocalypsekit.html), choose **Download**, then download and extract the free FBX pack. Keep its included license file.
- Downtown City MegaKit: open the [official Quaternius pack page](https://quaternius.com/packs/downtowncitymegakit.html), choose **Download**, then use the free **Standard** download; the Source archive is optional and much larger. The official pack page identifies CC0 and says a portion is free.
- In Unity, create `Assets/Deadzone/Art/ThirdParty/Quaternius/ZombieApocalypseKit/` and `Assets/Deadzone/Art/ThirdParty/Quaternius/DowntownCityMegaKit/`, then copy the extracted FBX files, textures and license text into the matching folder. Keep imported originals separate from the project's reusable Player/Zombie prefabs.

## License notes

- Preserve the license text from each downloaded archive. Quaternius' [FAQ](https://quaternius.com/faq) says license details are listed on each pack page and included as a text file in downloads.
- Do not add Mixamo content until its current terms are reviewed. No Mixamo assets are used.
