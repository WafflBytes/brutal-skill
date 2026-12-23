# Assets: images, textures, glTF, meshes

Read this for loading images (Stb), compressed textures (KTX/Basis, DDS), glTF models, mesh optimisation, or embedding and copying asset files.

Paths (`BRUTAL/`, `Sandbox/`) are relative to the BRUTAL home folder named in `SKILL.md`. Trap (`T#`) and bug (`B#`) IDs are global; the index is `traps.md`.

## Packages

Column key: **H** = headless (no window or GPU needed); **Gen** = generated bindings (`*.gen.cs`), **Hand** = hand-written, **Manual** = hand-written ergonomics over generated code.

| Package | Namespace | Native (win-x64) | H | Gen | Notes |
|---|---|---|---|---|---|
| Stb | `Brutal.StbApi` | stb.dll | **yes** | Hand | `Load`/`LoadFromMemory` → `StbImage8` (dispose; T1). `WritePng/Bmp/Tga/Jpg/Hdr` |
| Ktx / Gli | `Brutal.KtxApi` / `Brutal.GliApi` | Ktx.dll / gli.dll | yes | Gen / Hand | KTX1/2 + Basis, with the encoder (7.38, T32, B10); DDS. Also `samples/Hello/HelloKtx.cs`, `HelloGli.cs` (DDS mip chain) [RUN: SampleCheck] |
| Texture (+Abstractions) | `Brutal.TextureApi*` | — | yes | Hand | `TextureLoader.LoadFromFile` picks the decoder by extension; `TextureFormat` = `VkFormat` values |
| Gltf | `Brutal.GltfApi` | — | **yes** | Hand+Gen | Pure .NET glTF 2.0/GLB; no Draco decoding. 7.25; also `samples/Hello/HelloGltf.cs` (parse, save) and `samples/Demo/DemoGltfViewer.cs` (node transforms, lit) [RUN: SampleCheck] |
| MeshOptimizer | `Brutal.MeshOptimizer` | meshoptimizer.dll | yes | Gen | Thin; native docs apply. No recipe; `samples/Hello/HelloMeshOptimizer.cs` (vertex-cache reorder) runs [RUN: SampleCheck] |
| Render.Common/Debug/Mesh | `Brutal.Render.Mesh` | — | yes | Hand | `Mesh<TKey>`, `ProcGenMeshLibrary` (`samples/Hello/HelloRenderMesh.cs`, a sphere [RUN: SampleCheck]). Common/Debug: tiny assemblies with no source in the repo |
| FreeType / ZLib | — | freetype+png18 / zlib | — | — | Native-only marker packages (no C# API) |

## Key source locations

| What | File:line |
|---|---|
| Stb load / write | `Brutal.Stb/Stb.cs:29,42,158` |

## Recipes

### 7.10 Image from an embedded resource [RUN]
```csharp
// csproj: <EmbeddedResource Include="Assets\logo.png" LogicalName="logo.png" />
using var stream = typeof(Program).Assembly.GetManifestResourceStream("logo.png")!;
var png = new byte[stream.Length]; stream.ReadExactly(png);
var image = Stb.LoadFromMemory(png, 4);        // 4 = RGBA
if (image.Data == null) throw new InvalidOperationException("decode failed"); // T1
// image.Width / Height / AsSpan()
image.Dispose();
```

### 7.25 glTF: load a .glb and draw it with OpenGL [RUN]
Namespace `Brutal.GltfApi` (pure .NET). Drawn with OpenGL 4.1 core (`opengl.md`).
```csharp
using var loader = new GltfLoader("model.glb");      // parses the JSON; the GLB BIN chunk or .bin files load lazily
var prim = loader.GltfJson.Meshes[0].Primitives[0];   // check prim.Mode == MeshPrimitive.ModeEnum.Triangles
var acc = loader.GltfJson.Accessors[prim.Attributes["POSITION"]]; // ComponentType == Accessor.ComponentTypeEnum.Float, Type == Accessor.TypeEnum.Vec3
// GetAccessorBufferSpan: tightly packed files only. For any other model use ReadAccessor (below).
var positions = MemoryMarshal.Cast<byte, float3>(loader.GetAccessorBufferSpan(prim.Attributes["POSITION"]));
var indices = MemoryMarshal.Cast<byte, ushort>(loader.GetAccessorBufferSpan(prim.Indices!.Value)); // or uint: check ComponentType
// Upload with glBufferData, set glVertexAttribPointer per attribute, then glDrawElements(GL_TRIANGLES, n, GL_UNSIGNED_SHORT, null).
```
- Enum names are PascalCase (`Triangles`, `Vec3`, `UnsignedShort`), not the spec's `TRIANGLES`/`VEC3`.
- **`GetAccessorBufferSpan` only works for tightly packed data** (B16): on interleaved buffer views it throws, or returns bytes of the other attributes too. For models you didn't export yourself, read accessors like this [RUN: 7.46]:
  ```csharp
  static T[] ReadAccessor<T>(GltfLoader loader, int index) where T : unmanaged // T must match ComponentType and Type
  {
      var acc = loader.GltfJson.Accessors[index];
      var viewIndex = acc.BufferView ?? throw new NotSupportedException("sparse accessor without a buffer view");
      var view = loader.GetBufferView(viewIndex)[acc.ByteOffset..];
      var stride = loader.GltfJson.BufferViews[viewIndex].ByteStride ?? Unsafe.SizeOf<T>();
      var result = new T[acc.Count];
      for (var i = 0; i < result.Length; i++) result[i] = MemoryMarshal.Read<T>(view[(i * stride)..]);
      return result;
  }
  ```
- Any array the file leaves out is null (T63).
- Node transforms, materials and images: `loader.GltfJson.Nodes`, `.Materials`, `loader.GetOrLoadImage(i)` [SRC]. Axis helpers: `loader.FlipHandedness()`, `SwapYZAxes()`, `Scale(f)` [SRC]; tightly packed models only (B16), and they need `Nodes` and `Meshes` (T63).
- Lower level: `GltfUtility.LoadModel("m.glb")` plus `model.LoadBinaryBuffer(0, "m.glb")` [DOC]; `LightData` is nullable. There's no Draco decoding.
- **Trimming and Native AOT** (Gltf 2026.10.3+): the JSON metadata is source-generated (`GltfJsonContext`), so loading and saving no longer need reflection. Your own extension classes still do: under trimming or AOT, read them with `obj.GetExtension<T>(name, MyJsonContext.Default.T)` (the overload that takes a `JsonTypeInfo<T>`) [SRC: `GltfUtility.cs`, `IExtensionGltfObject.cs`]. The template's single-file publish doesn't trim, so this only matters if you turn trimming on.

### 7.38 Compressed textures: Basis KTX2 and DDS [RUN]
Runnable copy: `RecipeCheck 7.38` (headless).
```csharp
using Brutal.KtxApi; using Brutal.TextureApi;
// Encode (optional; normally your asset pipeline does this):
var info = new KtxTextureCreateInfo { VkFormat = (uint)VkFormat.R8G8B8A8Unorm, BaseWidth = 64, BaseHeight = 64, BaseDepth = 1,
    NumDimensions = 2, NumLevels = 1, NumLayers = 1, NumFaces = 1 };
KtxTexture2.Create(in info, KtxTextureCreateStorageEnum.TextureCreateAllocStorage, out var k2);
k2.SetImageFromMemory(0, 0, 0, rgbaBytes); k2.CompressBasis(255);
k2.WriteToMemory(out var mem); using (mem) File.WriteAllBytes("tex.ktx2", mem.Span.ToArray()); k2.Destroy();
// Load: TextureLoader picks KTX (libktx), DDS/KMG (gli) or stb by extension
var tex = TextureLoader.LoadFromFile("tex.ktx2", new Brutal.TextureApi.Ktx.Loader.LoadSettings { SuperCompressionTranscodeFormat = KtxTranscodeFmt.Rgba32 });
// tex.Format (TextureFormat = VkFormat values), tex.Extent, tex.Data, tex.RowPitch(level)
TextureWriter.SaveToFile(tex, "tex.dds");                     // .ktx/.ktx2, gli's or an stb format, by extension
TextureLoader.Unload(tex);
```
- With no settings, Basis becomes `BC7_UNorm_Block` (T32); with `Rgba32`, `R8G8B8A8_UNorm`.
- `TextureLoader.LoadFromMemory` can't load Basis (B10). Do it yourself: `KtxTexture2.CreateFromMemory(bytes, KtxTextureCreateFlagBits.LoadImageDataBit, out var h)`, `h.TranscodeBasis(KtxTranscodeFmt.Rgba32, KtxTranscodeFlagBits.HighQuality)`, `new Brutal.TextureApi.Ktx.KtxTexture(h)`, and `Destroy()` it when done.
- `CompressBasis(0)` (ETC1S, default quality) can wreck whole blocks; use a high quality or UASTC (`CompressBasisEx` with `Uastc = true`) and check the output.
- DDS round-trips exactly. Not run: mipmaps, cube maps, arrays, KTX1, sRGB, GPU upload.

## Traps

| ID | Trap | Fix |
|---|---|---|
| T1 | `Stb.Load`/`LoadFromMemory` on a missing or bad file returns `Data == null`, 0×0, **no exception**. Fails later ("Texture dimensions can't be 0") | Check `image.Data == null` immediately |
| T20 | `<None Include="Assets\x.png" CopyToOutputDirectory=…>` lands in `bin\…\Assets\` | Add `Link="x.png"` or embed it (7.10) |
| T32 | KTX2/Basis transcodes to **BC7** by default: `Ktx.Loader.LoadSettings.SuperCompressionTranscodeFormat = KtxTranscodeFmt.Bc7Rgba` [RUN: 7.38] | Request `Rgba32` (or a format your target GPU samples) in `LoadSettings` |
| T63 | glTF arrays that the file leaves out (`Animations`, `Materials`, `Skins`, `Images`, even `Nodes`) are **null, not empty**, and the types aren't marked nullable, so the compiler doesn't warn [RUN: 7.46] | `foreach (var a in gltf.Animations ?? [])` |

## Framework bugs (confirmed in source)

| ID | Where (under `BRUTAL/`) | Bug | Workaround |
|---|---|---|---|
| B10 | `Brutal.Texture/Ktx/KtxTextureLoader.cs:40-49`, `Ktx/KtxTexture.cs:45-47` | `Ktx.Loader.LoadFromMemory` (and so `TextureLoader.LoadFromMemory`) never transcodes and ignores `LoadSettings`, so a Basis KTX2 from memory throws `TextureException: Texture is supercompressed.`, and the native handle it created is never destroyed [RUN: 7.38] | Load from a file, or create, transcode and wrap it yourself (7.38) |
| B16 | `Brutal.Gltf/GltfApi/GltfLoader.cs:303-313`, `GltfLoader.Transform.cs:15` | `GetAccessorBufferSpan` slices `count * stride` from the accessor's offset. In an interleaved view, an attribute that starts after the first runs past the end of the view: `ArgumentOutOfRangeException`. The transform helpers step by a fixed 12 or 16 bytes, so `Scale(10)` also scaled the interleaved normals, with no error [RUN: 7.46] | `ReadAccessor` in 7.25; apply scale and axis changes in your own matrix |
| B17 | `Brutal.Gltf` (`SerializeModelJson`, `SaveAsGltf`) | Saved files break the glTF spec. Every text enum is written with its C# name: `"Vec3"`, `"Mask"`, `"Translation"`, `"Cubicspline"`, `"Perspective"` instead of `"VEC3"`, `"MASK"`, `"translation"`, `"CUBICSPLINE"`, `"perspective"`. Every node gets a `matrix` as well as translation, rotation and scale; the spec allows one or the other. BRUTAL reads its own files back, other tools can reject them [RUN: 7.46] | Don't use it to export for other tools, or correct the names and drop `matrix` or the other three in the saved JSON |
