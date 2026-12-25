# Development Progress

## Phase 1 - Project setup

**Status: partially complete; Unity Editor verification is blocked by Licensing Client startup and installation errors.**

### Project and package state

- Existing project: `C:\Users\Laptop Gala\Desktop\DeadZone`, product name `DeadZone`.
- Unity Editor: 6000.7.0f1. Existing scene: `Assets/Scenes/SampleScene.unity`.
- URP 17.7.0, Input System 6.7.0 and UGUI 2.7.0 are declared.
- Cinemachine 6.7.0 is resolved as a built-in package.
- The prior AI Navigation 2.0.9 package emitted CS0619 errors for obsolete `GetInstanceID` calls in `NavMeshLinkEditor.cs` (four unique call sites repeated during compilation). The manifest and lockfile now pin AI Navigation 2.0.17, which contains the API fix. Its download and compile have not yet been verified.
- UPM logs report missing built-in package fingerprint files (`.sha1`) across Unity modules and label the Editor installation malformed. This needs a Unity Hub repair/reinstall check.
- Landscape orientation is configured; portrait autorotation is disabled. Both legacy and new input backends are enabled.
- The Mobile quality level uses hard shadows, 25-unit shadow distance, one cascade, 2x MSAA and VSync off. Android defaults to Mobile quality level 0.
- Requested `Assets/Deadzone/` organization folders and planning documents exist.
- Lectures 7-12 were not supplied; the two functionality-summary documents are duplicates.

### Android modules and paths

Unity Android Build Support is installed under:

`C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Data\PlaybackEngines\AndroidPlayer`

- SDK: `...\AndroidPlayer\SDK`; command-line tools 21.0. Installed platforms: android-34, android-36 and android-37.0.
- NDK: `...\AndroidPlayer\NDK`; revision 27.2.12479018 (r27c).
- OpenJDK: `...\AndroidPlayer\OpenJDK`; Java 17.0.21.1.
- `sdkmanager --version` and bundled `java -version` succeeded after setting `JAVA_HOME` and Android SDK environment paths for the check.
- `adb.exe` exists, but `adb version` could not complete because it attempted to create `%USERPROFILE%\\.android`, outside the writable workspace.

### Automation and compilation

- Added `Assets/Deadzone/Editor/DeadzonePhase1Automation.cs` to check Android, verify registered package versions, enforce landscape and both input backends, set ARM64, tune Mobile quality and log a success marker.
- Batch-mode Editor invocation with `-buildTarget Android` returned exit code 1 before this automation ran. Its log reports `LicenseClient-Laptop Gala refused`.
- Unity Hub and its licensing client were not discoverable in the checked standard install locations. No `dotnet` command is available for an alternate generated-project compile.
- Android is not verified as the active Editor build target. The automation script and the AI Navigation 2.0.17 compilation remain unverified.

### Git checkpoint

- Initialized local `main` with a Unity `.gitignore`.
- Initial checkpoint: `928dd0e` (`Phase 1 project setup checkpoint`), covering the existing project baseline and Phase 1 setup. Caches, logs, IDE files and generated solution/project files are ignored.

### Phase boundary

No Phase 2 environment or gameplay work has started. Phase 1 is not fully complete until a healthy, licensed Unity Editor session runs the automation, confirms compilation and activates Android as the build target.
