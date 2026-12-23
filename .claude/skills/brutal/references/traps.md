# Trap and bug index

One line per known trap (`T#`) and confirmed framework bug (`B#`). The full entry, with its fix, is in the reference file named in the last column. Traps that apply to every library (T8, T10, T12, T13, T14, T16, T17) are in full in `SKILL.md`.

Scan this before calling an API you haven't used yet. Debugging? Start from the symptom table. Adding an ID: `maintaining.md` (next free IDs: T65, B22).

## By symptom

| Symptom | Look at |
|---|---|
| `EntryPointNotFoundException` | Jolt older than 2026.10.4 (T6, T46); search `export-gaps-detail.txt` for the entry point |
| `NullReferenceException` from a RenderDoc call | T54 |
| "Unable to load DLL ... or one of its dependencies", often only on another PC | T41 (VC++ runtime), T5 (Vulkan loader), T9 (GLFW), T21 (FMOD) |
| BRUTALCORE0009/0010 build error, 0011 warning | T13, T14 |
| A type or member from a README or from memory doesn't exist | T7, T8, T11, T12, T27; then the lookup protocol in `SKILL.md` |
| A call "succeeds" (null, false, no exception) but nothing happens | T1, T10, T38, T42, T47, T48, T52 |
| `VkResultError`, or Vulkan structs that look ignored | T4, T2, T3 |
| Game or scripted test runs 2-3x too fast | T33 |
| About 6 FPS over Remote Desktop | T15 |
| Crash, `AccessViolationException` or corruption, often at shutdown | T17, T18, T16, B1 |
| Jolt shape creation throws `JoltException` | T36 (Jolt older than 2026.10.4) |
| A Jolt or Slang setting "doesn't stick", or Slang memory keeps growing | T56, T57 |
| A Jolt motor drives a body through its limits | T51 |
| No sound, or OpenAL throws when opening the device | T45, T40, T38 |
| An image or texture loads in one format but not another | T37, T32, B10 |
| `dotnet publish` fails with NETSDK1152 | T50 |
| Typed text from a pushed (synthetic) SDL event is garbled | T58 |
| The published exe writes no crash dumps | T52 |
| No crash-tail log after a crash on Linux | T53 |
| Slang reports success but the SPIR-V or diagnostics are empty | B11 (Slang older than 2026.10.3) |
| Slang: `failed to load dynamic library 'slang-glslang'` | B14 (Slang older than 2026.10.3) |
| The process dies (0xC0000005, 0xC0000374, SIGSEGV) inside a binding call | B12 (Slang 2026.10.1), T55, T17 |
| The program hangs at start-up with no CPU use | T55 |
| The process dies from an exception in a job | B5 |
| ImGui shortcuts or draw callbacks don't work | T49, T47 |
| ImGui game dies after minutes or hours: `ArgumentOutOfRangeException`, "Cannot grow beyond MaxCapacity" | T59 |
| Saving throws `JsonException` "object cycle", or loaded positions are zero | T60 |
| A glTF model throws `ArgumentOutOfRangeException` or `NullReferenceException`, or its normals are wrong | B16, T63 |
| A Vulkan limit reads as -1, or a size check against it always fails | T61 |
| Slang geometry is missing or distorted, but the same matrices work in GLSL | T62 |
| Numerics results differ from System.Numerics, or a quaternion is wrong | T19, T43 |
| Unexpected allocations in a hot loop | T31, B8, T64 |

## All IDs

| ID | Summary | File |
|---|---|---|
| T1 | `Stb.Load` on a missing/bad file returns `Data == null`, no exception | assets |
| T2 | Vulkan `sType` is set only by `new T()`, not `default`/`stackalloc`/arrays | vulkan |
| T3 | Vulkan output spans typed `ReadOnlySpan` are still written | vulkan |
| T4 | Every failing `VkResult` throws `VkResultError`, including `ErrorOutOfDateKHR` | vulkan |
| T5 | Vulkan loader is System32 `vulkan-1.dll` only; touching `Vulkan.*` loads it | vulkan |
| T6 | Jolt 2026.10.2: 774 functions declared but not exported (e.g. `BoxShape.Create`) → `EntryPointNotFoundException`; none in 2026.10.4 | jolt |
| T7 | Jolt README uses `EMotionType`/`EActivation`, which don't exist | jolt |
| T9 | Stock `glfw3.dll` fails; use the packaged fork | glfw-imgui |
| T11 | Some functions exist only in the raw `Sdl.PInvoke` / `Glfw.PInvoke` layer | sdl |
| T15 | Vsync over Remote Desktop: `RenderPresent` blocks ~160 ms | sdl |
| T18 | Jolt teardown out of order is a use-after-free | jolt |
| T19 | Numerics ≠ System.Numerics (`Normalize(zero)` throws, masks, no `half`) | core-libs |
| T20 | `<None Include="Assets\x">` lands in `bin\…\Assets\` | assets |
| T21 | FMOD ships no native binaries | audio |
| T22 | ImGui's shipped platform backend is GLFW only (SDL glue: 7.35) | glfw-imgui |
| T23 | `Box2D.cs` loads `box2dd` under `#if DEBUG` | box2d |
| T24 | `Platform` throws outside Windows/Linux/macOS | core-libs |
| T25 | Jolt is "highly experimental"; API changes between versions | jolt |
| T26 | `LogCategory.Make` isn't thread-safe | core-libs |
| T27 | `NativeList<T>.Count` is an `ElementCount`; use `.Value` | core-libs |
| T28 | Slang: SPIR-V or source text only; no CPU/LLVM targets | vulkan |
| T29 | Monitor `Add*` throw on missing directories / second logger / bad name | core-libs |
| T30 | OpenAL Soft is under the GNU Library GPL v2 | audio |
| T31 | `foreach` over `NativeList<T>` allocates | core-libs |
| T32 | KTX2/Basis transcodes to BC7 by default | assets |
| T33 | With vsync the loop runs at the monitor's refresh rate (often 120–240 Hz), not 60 Hz | sdl |
| T34 | `RumbleGamepadTriggers` returns false on many connections | sdl |
| T35 | `Glad.Initialize` doesn't root the loader delegate; `glXxx` aliases are package-internal | opengl |
| T36 | Jolt 2026.10.2: mesh, convex-hull and height-field shapes can't be created (data dropped; issue #13). Fixed in 2026.10.4 | jolt |
| T37 | SDL_image has no WEBP/AVIF/JXL/TIFF; `IsWEBP` is false and loading throws | sdl |
| T38 | `SdlMixer.Generate` returns real-audio bytes, not bytes written | sdl |
| T39 | No font ships with Sdl.Ttf; bundle a redistributable one | sdl |
| T40 | `SdlMixer.PlayTrack` resets the loop count; set loops after it | sdl |
| T41 | Nearly every BRUTAL native DLL needs the VC++ runtime, which Windows doesn't include | shipping |
| T42 | Box2D contact, hit and sensor events are all off by default; sensors need the flag on both shapes | box2d |
| T43 | `floatQuat.CreateFromRotationMatrix` silently returns a non-unit quaternion for a mirrored (left-handed) basis | core-libs |
| T44 | RakNet only notices a vanished peer when a reliable message can't be delivered; set the same `SetTimeoutTime` on both ends | misc |
| T45 | `Alc.OpenDevice()` throws when there is no active default playback device; `ALSOFT_DRIVERS=null` must be set before the first OpenAL call | audio |
| T46 | Jolt 2026.10.2: the constraint casts, motor-settings getters, body locks, default filters and character contact listeners are unexported. All exported and the main ones run in 2026.10.4 | jolt |
| T47 | BRUTAL's ImGui `OpenGlBackend` and `VulkanBackend` silently never call `AddCallback` draw callbacks | glfw-imgui |
| T48 | SDL3 drops gamepad input while windows exist but none is focused (hidden test window, background game); set `HintJoystickAllowBackgroundEvents` | sdl |
| T49 | A hand-written ImGui platform glue must send `ImGuiKey.Mod_Ctrl/Shift/Alt/Super`; left/right modifier keys alone give no shortcuts | imgui-sdl |
| T50 | Two packages ship the same notice file name (ImGui + ImGui.Backends); a naive licence-copy target makes `dotnet publish` fail with NETSDK1152 | shipping |
| T51 | A hinge motor's torque is unlimited by default and drives an arm through its limits; cap it with `GetMotorSettings().SetTorqueLimit` | jolt |
| T52 | A single-file publish bundles `Brutal.Monitor.Subprocess.exe`, so Monitor silently writes no crash dumps; mark it `ExcludeFromSingleFile` | shipping |
| T53 | Linux: a worker-thread crash leaves no Monitor `abnormal-exit.log`; the next run recovers the ring as `previous-crash.log` | core-libs |
| T54 | Every RenderDoc call throws `NullReferenceException` when RenderDoc isn't loaded; check `IsAvailable` first | glfw-imgui |
| T55 | NotCurses `Init` blocks (Windows consoles, tmux) or crashes (no terminal) unless the terminal answers its queries | misc |
| T56 | Jolt `MotorSettings.GetSpringSettings()` returns a copy; write it back with `SetSpringSettings` | jolt |
| T58 | A pushed SDL `TextInput` event keeps the caller's text pointer: free it only after `PollEvent` | sdl |
| T57 | Slang proxies are never released by the GC (2026.10.3+): `Slang.Release` each one, children first | vulkan |
| T59 | ImGui `$"..."` and `string` text fill an 8 MB arena; call `ImString.SharedStorage.Reset()` every frame | glfw-imgui |
| T60 | Numerics types don't survive `System.Text.Json`: writing throws, reading gives zero, quaternions lose their values | core-libs |
| T61 | Vulkan `uint32_t` fields are `int`: an unlimited device limit reads as -1 | vulkan |
| T62 | Slang reads matrices the opposite way to GLSL by default: `mul(v, m)`, not `mul(m, v)` | vulkan |
| T63 | glTF arrays missing from the file are null, not empty | assets |
| T64 | Handle structs have no `==` or `IEquatable<T>` and box as dictionary keys; key by the raw handle | core-libs |
| B1 | `PtrOwner.Reset(new)` leaks the old memory | core-libs |
| B2 | `NativeList.Insert(ByteSize, byte)` never grows the size | core-libs |
| B3 | Explicit `INativeList.Capacity` gets/sets the size | core-libs |
| B4 | `RandomExtensions.Next*Unit3` clusters at the poles | core-libs |
| B5 | An exception in `IJob.Run` kills the process | core-libs |
| B6 | `LString.Format<TWriter>` copies the ref-struct writer | core-libs |
| B7 | ImGui Vulkan backend's out-of-date checks never run | glfw-imgui |
| B8 | `NativeList<T>.GetEnumerator` allocates | core-libs |
| B9 | `Mem` doesn't track memory, despite the conventions doc | core-libs |
| B10 | `TextureLoader.LoadFromMemory` never transcodes Basis KTX2 (throws, leaks the handle) | assets |
| B11 | Slang 2026.10.1, Windows: every `ISlangBlob` reads as 0 bytes. Fixed in 2026.10.3 | vulkan |
| B12 | Slang 2026.10.1: the `CreateCompositeComponentType` helper crashes the process. Fixed in 2026.10.3 | vulkan |
| B13 | NativeFileDialog ignores `ParentWindow`; open and save leak the path | misc |
| B14 | Slang 2026.10.1, Windows, no `RuntimeIdentifier`: can't load `slang-glslang`, so SPIR-V compiles fail. Fixed in 2026.10.3 | vulkan |
| B15 | `ByteSize.Of<T>(count)` overflows above 2 GB | core-libs |
| B16 | glTF `GetAccessorBufferSpan` and the transform helpers break on interleaved vertex data | assets |
| B17 | Saved glTF files break the spec (`"Vec3"` for `"VEC3"`, `matrix` beside translation/rotation/scale) | assets |
| B18 | ImGui `GetTexRef()` returns its two fields swapped | glfw-imgui |
| B19 | GLFW `OnChar`/`OnCharMods` truncate characters above U+FFFF | glfw-imgui |
| B20 | VMA `CreateBufferWithAlignment`/`CreateDedicatedBuffer` lose the created handles | vulkan |
| B21 | ImGui font atlas: the 512th reuse of a slot returns a bad id (leak, or an abort with asserts on) | glfw-imgui |
